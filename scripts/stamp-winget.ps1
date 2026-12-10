<#
.SYNOPSIS
    Stamps all three WinGet manifests in publishing/winget/ from one pinned release tag and SHA-256.
.DESCRIPTION
    Guarantees that one validated PACKAGE-VERSIONING 0.10 tag pin populates:
      - SerZhyAle.InternalIPManager.yaml
      - SerZhyAle.InternalIPManager.installer.yaml
      - SerZhyAle.InternalIPManager.locale.en-US.yaml
    Preserves strict CRLF line endings required by microsoft/winget-pkgs (Validation-Line-Endings-Error).

    Exit codes:
      0 = manifests stamped or -SelfTest passed
      1 = validation or self-test failure
      2 = invalid invocation
.EXAMPLE
    pwsh -NoProfile -File .\scripts\stamp-winget.ps1 -Tag v26.0926.2322 -Sha256 <64-hex>
.EXAMPLE
    pwsh -NoProfile -File .\scripts\stamp-winget.ps1 -SelfTest
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Tag,
    [string]$Sha256,
    [string]$ManifestDir = (Join-Path (Split-Path -Parent $PSScriptRoot) 'publishing\winget'),
    [string]$RepoSlug = 'SerZhyAle/internal_IP_manager',
    [switch]$SelfTest
)

$ErrorActionPreference = 'Stop'
$VersionScript = Join-Path $PSScriptRoot 'version-stamp.ps1'

function Write-CrlfUtf8NoBom {
    param(
        [Parameter(Mandatory)][string]$Path,
        [Parameter(Mandatory)][string]$Content
    )
    $normalized = ($Content -replace "`r`n", "`n" -replace "`r", "`n") -replace "`n", "`r`n"
    [System.IO.File]::WriteAllText($Path, $normalized, [System.Text.UTF8Encoding]::new($false))
}

function Invoke-StampManifests {
    param(
        [Parameter(Mandatory)][string]$PinTag,
        [Parameter(Mandatory)][string]$PinSha256,
        [Parameter(Mandatory)][string]$TargetDir,
        [Parameter(Mandatory)][string]$Slug,
        [switch]$NoGitTags
    )

    if (-not (Test-Path -LiteralPath $VersionScript -PathType Leaf)) {
        throw "Missing version stamp script: $VersionScript"
    }

    $vsArgs = @('-NoProfile', '-File', $VersionScript, '-Tag', $PinTag, '-Json')
    if ($NoGitTags) { $vsArgs += '-SkipGitTags' }
    $raw = & pwsh @vsArgs 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "Version stamp validation failed: $($raw -join ' ')"
    }
    $stamp = ($raw | Select-Object -Last 1) | ConvertFrom-Json

    $cleanSha = $PinSha256.Trim().ToUpperInvariant()
    if ($cleanSha -notmatch '^[0-9A-F]{64}$') {
        throw "Invalid SHA-256 '$PinSha256' (must be 64 hexadecimal characters)."
    }

    $versionFile   = Join-Path $TargetDir 'SerZhyAle.InternalIPManager.yaml'
    $installerFile = Join-Path $TargetDir 'SerZhyAle.InternalIPManager.installer.yaml'
    $localeFile    = Join-Path $TargetDir 'SerZhyAle.InternalIPManager.locale.en-US.yaml'

    foreach ($f in @($versionFile, $installerFile, $localeFile)) {
        if (-not (Test-Path -LiteralPath $f -PathType Leaf)) {
            throw "Expected manifest not found: $f"
        }
    }

    $assetName = "internal_IP_manager-$($stamp.PackageVersion)-win-x64.zip"
    $assetUrl  = "https://github.com/$Slug/releases/download/$($stamp.Tag)/$assetName"
    $notesUrl  = "https://github.com/$Slug/releases/tag/$($stamp.Tag)"

    $verText = [System.IO.File]::ReadAllText($versionFile)
    $verText = [regex]::Replace($verText, '(?m)^PackageVersion:\s*.*$', "PackageVersion: $($stamp.PackageVersion)")
    Write-CrlfUtf8NoBom -Path $versionFile -Content $verText

    $instText = [System.IO.File]::ReadAllText($installerFile)
    $instText = [regex]::Replace($instText, '(?m)^PackageVersion:\s*.*$', "PackageVersion: $($stamp.PackageVersion)")
    $instText = [regex]::Replace($instText, '(?m)^(\s*InstallerUrl:\s*).*$', "`${1}$assetUrl")
    $instText = [regex]::Replace($instText, '(?m)^(\s*InstallerSha256:\s*).*$', "`${1}$cleanSha")
    Write-CrlfUtf8NoBom -Path $installerFile -Content $instText

    $locText = [System.IO.File]::ReadAllText($localeFile)
    $locText = [regex]::Replace($locText, '(?m)^PackageVersion:\s*.*$', "PackageVersion: $($stamp.PackageVersion)")
    $locText = [regex]::Replace($locText, '(?m)^ReleaseNotesUrl:\s*.*$', "ReleaseNotesUrl: $notesUrl")
    Write-CrlfUtf8NoBom -Path $localeFile -Content $locText

    return [pscustomobject]@{
        Tag            = $stamp.Tag
        PackageVersion = $stamp.PackageVersion
        FileVersion    = $stamp.FileVersion
        InstallerUrl   = $assetUrl
        InstallerSha256 = $cleanSha
        ReleaseNotesUrl = $notesUrl
    }
}

if ($SelfTest) {
    $repoRoot = Split-Path -Parent $PSScriptRoot
    $scratch = Join-Path $repoRoot 'temp\INTIPM-0023\winget-selftest'
    try {
        if (Test-Path -LiteralPath $scratch) { Remove-Item -LiteralPath $scratch -Recurse -Force }
        New-Item -ItemType Directory -Path $scratch -Force | Out-Null
        Copy-Item -Path (Join-Path $ManifestDir '*.yaml') -Destination $scratch -Force

        $testSha = 'A' * 64
        $res = Invoke-StampManifests -PinTag 'v26.0926.2322' -PinSha256 $testSha -TargetDir $scratch -Slug $RepoSlug -NoGitTags

        $findings = [System.Collections.Generic.List[string]]::new()
        $files = @(Get-ChildItem -LiteralPath $scratch -Filter '*.yaml' -File)
        if ($files.Count -ne 3) { $findings.Add("Expected 3 manifests, got $($files.Count)") }

        foreach ($f in $files) {
            $raw = [System.IO.File]::ReadAllText($f.FullName)
            if ($raw -match '(?<!`r)`n') { $findings.Add("$($f.Name): contains bare LF line endings") }
            if ($raw -notmatch '(?m)^PackageVersion:\s*26\.0926\.2322\r?$') {
                $findings.Add("$($f.Name): PackageVersion did not match pinned 26.0926.2322")
            }
            if ($raw -match '__VERSION__|__URL__|__SHA256__|__TAG__') {
                $findings.Add("$($f.Name): placeholder remained after stamping")
            }
        }

        $instRaw = [System.IO.File]::ReadAllText((Join-Path $scratch 'SerZhyAle.InternalIPManager.installer.yaml'))
        $wantUrl = "https://github.com/$RepoSlug/releases/download/v26.0926.2322/internal_IP_manager-26.0926.2322-win-x64.zip"
        if (-not $instRaw.Contains("InstallerUrl: $wantUrl")) { $findings.Add('InstallerUrl mismatch') }
        if (-not $instRaw.Contains("InstallerSha256: $testSha")) { $findings.Add('InstallerSha256 mismatch') }

        $locRaw = [System.IO.File]::ReadAllText((Join-Path $scratch 'SerZhyAle.InternalIPManager.locale.en-US.yaml'))
        if (-not $locRaw.Contains("ReleaseNotesUrl: https://github.com/$RepoSlug/releases/tag/v26.0926.2322")) {
            $findings.Add('ReleaseNotesUrl mismatch')
        }

        if ($findings.Count -gt 0) {
            foreach ($item in $findings) { Write-Output "  - $item" }
            Write-Output "stamp-winget: FAIL ($($findings.Count) finding(s))"
            exit 1
        }
        Write-Output "stamp-winget: PASS (3 manifests stamped from one tag pin, CRLF preserved)"
        exit 0
    } catch {
        Write-Error $_.Exception.Message -ErrorAction Continue
        Write-Output 'stamp-winget: FAIL (exception)'
        exit 1
    } finally {
        if (Test-Path -LiteralPath $scratch) { Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue }
    }
}

if ([string]::IsNullOrWhiteSpace($Tag) -or [string]::IsNullOrWhiteSpace($Sha256)) {
    Write-Error 'stamp-winget.ps1 requires -Tag <vYY.MMDD.HHmm> and -Sha256 <64-hex>, or -SelfTest.' -ErrorAction Continue
    exit 2
}

try {
    $res = Invoke-StampManifests -PinTag $Tag -PinSha256 $Sha256 -TargetDir $ManifestDir -Slug $RepoSlug
    Write-Output ("Stamped publishing/winget for {0} ({1})" -f $res.Tag, $res.InstallerUrl)
    exit 0
} catch {
    Write-Error $_.Exception.Message -ErrorAction Continue
    exit 1
}
