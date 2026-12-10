<#
.SYNOPSIS
    PACKAGE-VERSIONING 0.10 (section 10) version stamp resolver and validator for IP Manager.
.DESCRIPTION
    Implements the registered IP Manager Windows desktop dotted rendering:
      - GitHub tag:                             vYY.MMDD.HHmm          (e.g. v26.0926.2322)
      - WinGet PackageVersion / ProductVersion: YY.MMDD.HHmm           (e.g. 26.0926.2322)
      - Numeric PE FileVersion / AssemblyVer:   YY.int(MMDD).int(HHmm).0 (e.g. 26.926.2322.0)

    Validates real calendar dates/times (years 2000..2099 only), 16-bit PE component bounds,
    and strict monotonic ordering (P2) against previous versions, git tags, and release ledger history.

    Exit codes:
      0 = valid stamp resolved, or -SelfTest passed
      1 = validation error, ordering violation, or -SelfTest failure
      2 = invalid invocation
.EXAMPLE
    pwsh -NoProfile -File .\scripts\version-stamp.ps1 -Tag v26.0926.2322
.EXAMPLE
    pwsh -NoProfile -File .\scripts\version-stamp.ps1 -SelfTest
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Tag,
    [string]$Stamp,
    [switch]$Now,
    [string]$PreviousVersion,
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot),
    [switch]$SkipGitTags,
    [switch]$Json,
    [switch]$SelfTest
)

$ErrorActionPreference = 'Stop'

function Convert-StampToRecord {
    param(
        [Parameter(Mandatory)][string]$RawValue,
        [Parameter(Mandatory)][bool]$RequireVPrefix
    )

    if ([string]::IsNullOrWhiteSpace($RawValue)) {
        throw 'Version stamp must not be empty.'
    }

    $trimmed = $RawValue.Trim()
    $pattern = if ($RequireVPrefix) {
        '^v(\d{2})\.(\d{2})(\d{2})\.(\d{2})(\d{2})$'
    } else {
        '^(\d{2})\.(\d{2})(\d{2})\.(\d{2})(\d{2})$'
    }

    if ($trimmed -notmatch $pattern) {
        $shape = if ($RequireVPrefix) { 'vYY.MMDD.HHmm' } else { 'YY.MMDD.HHmm' }
        throw "Value '$trimmed' does not match required format '$shape'."
    }

    $yyStr   = $Matches[1]
    $mmStr   = $Matches[2]
    $ddStr   = $Matches[3]
    $hhStr   = $Matches[4]
    $minStr  = $Matches[5]

    $fullYear = 2000 + [int]$yyStr
    if ($fullYear -lt 2000 -or $fullYear -gt 2099) {
        throw "Year $fullYear is outside the supported 2000..2099 window (requires a contract amendment across 2099-2100)."
    }

    $isoCompact = "{0:D4}{1}{2}{3}{4}" -f $fullYear, $mmStr, $ddStr, $hhStr, $minStr
    $parsed = [datetime]::MinValue
    $ok = [datetime]::TryParseExact(
        $isoCompact,
        'yyyyMMddHHmm',
        [System.Globalization.CultureInfo]::InvariantCulture,
        [System.Globalization.DateTimeStyles]::None,
        [ref]$parsed
    )
    if (-not $ok) {
        throw "Value '$trimmed' is not a valid calendar date and time ($fullYear-$mmStr-$ddStr ${hhStr}:${minStr})."
    }

    $peMajor = [int]$yyStr
    $peMinor = [int]("$mmStr$ddStr")
    $peBuild = [int]("$hhStr$minStr")
    $peRev   = 0

    foreach ($part in @($peMajor, $peMinor, $peBuild, $peRev)) {
        if ($part -lt 0 -or $part -gt 65535) {
            throw "PE numeric version component '$part' exceeds 16-bit limit (0..65535)."
        }
    }

    $packageVersion = "$yyStr.$mmStr$ddStr.$hhStr$minStr"
    $tagValue       = "v$packageVersion"
    $fileVersion    = "$peMajor.$peMinor.$peBuild.$peRev"

    return [pscustomobject]@{
        Tag             = $tagValue
        PackageVersion  = $packageVersion
        ProductVersion  = $packageVersion
        FileVersion     = $fileVersion
        AssemblyVersion = $fileVersion
        NumericVersion  = [version]$fileVersion
        UtcSortable     = $isoCompact
        Timestamp       = $parsed.ToString('yyyy-MM-dd HH:mm', [System.Globalization.CultureInfo]::InvariantCulture)
    }
}

function Compare-PackageVersion {
    param(
        [Parameter(Mandatory)]$Left,
        [Parameter(Mandatory)]$Right
    )

    $leftParts  = @([int]($Left.PackageVersion.Split('.')[0]),  [int]($Left.PackageVersion.Split('.')[1]),  [int]($Left.PackageVersion.Split('.')[2]))
    $rightParts = @([int]($Right.PackageVersion.Split('.')[0]), [int]($Right.PackageVersion.Split('.')[1]), [int]($Right.PackageVersion.Split('.')[2]))

    for ($i = 0; $i -lt 3; $i++) {
        if ($leftParts[$i] -lt $rightParts[$i]) { return -1 }
        if ($leftParts[$i] -gt $rightParts[$i]) { return 1 }
    }
    return 0
}

function Assert-StrictlyGreater {
    param(
        [Parameter(Mandatory)]$Candidate,
        [Parameter(Mandatory)]$Baseline,
        [Parameter(Mandatory)][string]$BaselineLabel
    )

    $pkgCmp = Compare-PackageVersion -Left $Candidate -Right $Baseline
    $peCmp  = $Candidate.NumericVersion.CompareTo($Baseline.NumericVersion)
    if ($pkgCmp -le 0 -or $peCmp -le 0) {
        throw "Candidate version '$($Candidate.PackageVersion)' (PE $($Candidate.FileVersion)) does not strictly exceed $BaselineLabel '$($Baseline.PackageVersion)' (PE $($Baseline.FileVersion))."
    }
}

function Get-MaltaNowStamp {
    $tz = $null
    foreach ($tzId in @('Europe/Malta', 'Central European Standard Time')) {
        try {
            $tz = [System.TimeZoneInfo]::FindSystemTimeZoneById($tzId)
            if ($tz) { break }
        } catch { }
    }
    if (-not $tz) {
        throw 'Could not resolve Europe/Malta time zone.'
    }
    $local = [System.TimeZoneInfo]::ConvertTimeFromUtc([datetime]::UtcNow, $tz)
    return $local.ToString('yy.MMdd.HHmm', [System.Globalization.CultureInfo]::InvariantCulture)
}

function Get-ExistingPublishedVersions {
    param([string]$Root)

    $found = [System.Collections.Generic.List[object]]::new()
    if (-not $Root -or -not (Test-Path -LiteralPath $Root -PathType Container)) {
        return $found
    }

    if (Test-Path -LiteralPath (Join-Path $Root '.git')) {
        $gitOut = & git -C $Root tag --list 'v*' 2>$null
        if ($LASTEXITCODE -eq 0) {
            foreach ($line in @($gitOut)) {
                $t = [string]$line
                if ($t -match '^v\d{2}\.\d{4}\.\d{4}$') {
                    try {
                        $rec = Convert-StampToRecord -RawValue $t -RequireVPrefix $true
                        $found.Add([pscustomobject]@{ Label = "git tag $t"; Record = $rec })
                    } catch { }
                }
            }
        }
    }

    $historyPath = Join-Path $Root 'docs\releases\history.jsonl'
    if (Test-Path -LiteralPath $historyPath -PathType Leaf) {
        foreach ($line in (Get-Content -LiteralPath $historyPath -Encoding utf8)) {
            if ([string]::IsNullOrWhiteSpace($line)) { continue }
            try {
                $ev = $line | ConvertFrom-Json
                if ($ev.version -and ([string]$ev.version) -match '^\d{2}\.\d{4}\.\d{4}$') {
                    $rec = Convert-StampToRecord -RawValue ([string]$ev.version) -RequireVPrefix $false
                    $found.Add([pscustomobject]@{ Label = "release ledger $($ev.channel)"; Record = $rec })
                }
            } catch { }
        }
    }

    return $found
}

function Invoke-SelfTest {
    $checks = 0
    $failures = [System.Collections.Generic.List[string]]::new()

    function Assert-True([bool]$Condition, [string]$Message) {
        $script:testChecks++
        if (-not $Condition) { $failures.Add($Message) }
    }

    $script:testChecks = 0

    # 1. Fixed-instant vector from PACKAGE-VERSIONING 0.10 section 10 (2026-09-26 23:22)
    $fixed = Convert-StampToRecord -RawValue 'v26.0926.2322' -RequireVPrefix $true
    Assert-True ($fixed.Tag -ceq 'v26.0926.2322') "Fixed tag mismatch: $($fixed.Tag)"
    Assert-True ($fixed.PackageVersion -ceq '26.0926.2322') "Fixed PackageVersion mismatch: $($fixed.PackageVersion)"
    Assert-True ($fixed.ProductVersion -ceq '26.0926.2322') "Fixed ProductVersion mismatch: $($fixed.ProductVersion)"
    Assert-True ($fixed.FileVersion -ceq '26.926.2322.0') "Fixed FileVersion mismatch: $($fixed.FileVersion)"

    $fixedFromStamp = Convert-StampToRecord -RawValue '26.0926.2322' -RequireVPrefix $false
    Assert-True ($fixedFromStamp.Tag -ceq $fixed.Tag -and $fixedFromStamp.FileVersion -ceq $fixed.FileVersion) 'Stamp and Tag forms disagreed.'

    # 2. Invalid calendar dates, times, and shapes rejected
    $invalidTags = @(
        '',
        '26.0926.2322',
        'v26.0230.1200',
        'v26.0926.2400',
        'v26.0926.2360',
        'v26.1301.0000',
        'v26.0001.0000',
        'v26.0100.0000',
        'v26.926.2322',
        'v26.0926.2322.0',
        'v100.0101.0000',
        'v26.0229.1200'
    )
    foreach ($bad in $invalidTags) {
        $rejected = $false
        try {
            $null = Convert-StampToRecord -RawValue $bad -RequireVPrefix $true
        } catch {
            $rejected = $true
        }
        Assert-True $rejected "Invalid tag '$bad' was accepted."
    }

    # Leap day in a valid leap year (2028-02-29) accepted
    $leap = Convert-StampToRecord -RawValue 'v28.0229.0000' -RequireVPrefix $true
    Assert-True ($leap.FileVersion -ceq '28.229.0.0') "Leap-day FileVersion mismatch: $($leap.FileVersion)"

    # 3. Monotonic ordering across minute, day, and year boundaries
    $pairs = @(
        @('v26.0926.2322', 'v26.0926.2323', 'minute'),
        @('v26.0926.2359', 'v26.0927.0000', 'day'),
        @('v26.1231.2359', 'v27.0101.0000', 'year'),
        @('v26.0930.2359', 'v26.1001.0000', 'month')
    )
    foreach ($pair in $pairs) {
        $a = Convert-StampToRecord -RawValue $pair[0] -RequireVPrefix $true
        $b = Convert-StampToRecord -RawValue $pair[1] -RequireVPrefix $true
        $ordered = $true
        try {
            Assert-StrictlyGreater -Candidate $b -Baseline $a -BaselineLabel $pair[2]
        } catch {
            $ordered = $false
        }
        Assert-True $ordered "Ordering failed across $($pair[2]): $($pair[0]) -> $($pair[1])."
    }

    # 4. Repeated and backward pins rejected (including autumn DST fallback)
    $nonMonotonic = @(
        @('v26.0926.2322', 'v26.0926.2322', 'duplicate'),
        @('v26.1025.0245', 'v26.1025.0215', 'backward DST'),
        @('v27.0101.0000', 'v26.1231.2359', 'backward year')
    )
    foreach ($pair in $nonMonotonic) {
        $prev = Convert-StampToRecord -RawValue $pair[0] -RequireVPrefix $true
        $cand = Convert-StampToRecord -RawValue $pair[1] -RequireVPrefix $true
        $refused = $false
        try {
            Assert-StrictlyGreater -Candidate $cand -Baseline $prev -BaselineLabel $pair[2]
        } catch {
            $refused = $true
        }
        Assert-True $refused "Non-monotonic pair ($($pair[2])) was accepted: $($pair[0]) -> $($pair[1])."
    }

    # 5. Upper 2099 bound fits 16-bit PE fields
    $max2099 = Convert-StampToRecord -RawValue 'v99.1231.2359' -RequireVPrefix $true
    Assert-True ($max2099.FileVersion -ceq '99.1231.2359.0') "Upper bound mismatch: $($max2099.FileVersion)"

    $checks = $script:testChecks
    if ($failures.Count -gt 0) {
        foreach ($f in $failures) {
            Write-Output "  - $f"
        }
        Write-Output "version-stamp: FAIL ($($failures.Count) failure(s) in $checks checks)"
        exit 1
    }

    Write-Output "version-stamp: PASS ($checks checks)"
    exit 0
}

if ($SelfTest) {
    Invoke-SelfTest
}

$inputCount = @($Tag, $Stamp, $Now | Where-Object { $_ }).Count
if ($inputCount -ne 1) {
    Write-Error 'Specify exactly one of -Tag <vYY.MMDD.HHmm>, -Stamp <YY.MMDD.HHmm>, -Now, or -SelfTest.' -ErrorAction Continue
    exit 2
}

try {
    $record = if ($Tag) {
        Convert-StampToRecord -RawValue $Tag -RequireVPrefix $true
    } elseif ($Stamp) {
        Convert-StampToRecord -RawValue $Stamp -RequireVPrefix $false
    } else {
        Convert-StampToRecord -RawValue (Get-MaltaNowStamp) -RequireVPrefix $false
    }

    if (-not [string]::IsNullOrWhiteSpace($PreviousVersion)) {
        $prevIsTag = $PreviousVersion.Trim().StartsWith('v')
        $prevRec = Convert-StampToRecord -RawValue $PreviousVersion -RequireVPrefix $prevIsTag
        Assert-StrictlyGreater -Candidate $record -Baseline $prevRec -BaselineLabel 'previous version'
    }

    if (-not $SkipGitTags) {
        foreach ($existing in (Get-ExistingPublishedVersions -Root $RepoRoot)) {
            if ($existing.Record.Tag -ceq $record.Tag) { continue }
            Assert-StrictlyGreater -Candidate $record -Baseline $existing.Record -BaselineLabel $existing.Label
        }
    }

    $output = [pscustomobject]@{
        Tag             = $record.Tag
        PackageVersion  = $record.PackageVersion
        ProductVersion  = $record.ProductVersion
        FileVersion     = $record.FileVersion
        AssemblyVersion = $record.AssemblyVersion
        Timestamp       = $record.Timestamp
    }

    if ($Json) {
        Write-Output ($output | ConvertTo-Json -Compress)
    } else {
        Write-Output ("Tag={0} PackageVersion={1} FileVersion={2}" -f $output.Tag, $output.PackageVersion, $output.FileVersion)
    }
    exit 0
} catch {
    Write-Error $_.Exception.Message -ErrorAction Continue
    exit 1
}
