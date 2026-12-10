<#
.SYNOPSIS
    Fast static gate for public release surfaces: GitHub Pages site/, WinGet manifests, canon/ledger JSONs,
    third-party notices, and clean tracked ipnew.txt.
.DESCRIPTION
    Runs in under 1 second as part of `build.ps1 check` and in the GitHub Pages workflow (`-SiteOnly`).
    Exit codes:
      0 = PASS
      1 = FAIL (findings printed above the verdict line)
      2 = COULD NOT VERIFY (missing required input)
.EXAMPLE
    pwsh -NoProfile -File .\scripts\check-release-surfaces.ps1
.EXAMPLE
    pwsh -NoProfile -File .\scripts\check-release-surfaces.ps1 -SiteOnly
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Root = (Split-Path -Parent $PSScriptRoot),
    [switch]$SiteOnly
)

$ErrorActionPreference = 'Stop'

try {
    $findings = [System.Collections.Generic.List[string]]::new()
    $checks = 0

    function Add-Finding([string]$Message) {
        $findings.Add($Message)
    }

    # --- 1. Static Pages site allowlist and integrity ---
    $siteDir = Join-Path $Root 'site'
    if (-not (Test-Path -LiteralPath $siteDir -PathType Container)) {
        Write-Output "Missing site directory: $siteDir"
        Write-Output 'release-surfaces: COULD NOT VERIFY (site/ missing)'
        exit 2
    }

    $allowedSiteFiles = @(
        '.nojekyll',
        'PROVENANCE.txt',
        'favicon.ico',
        'index.html',
        'privacy.html',
        'robots.txt',
        'sitemap.xml',
        'assets/mark.svg',
        'assets/site.css',
        'assets/sza-kit.css'
    ) | Sort-Object

    $actualSiteFiles = @(
        Get-ChildItem -LiteralPath $siteDir -Recurse -File |
        ForEach-Object { $_.FullName.Substring($siteDir.Length + 1).Replace('\', '/') } |
        Sort-Object
    )
    $checks++
    if (($actualSiteFiles -join '|') -cne ($allowedSiteFiles -join '|')) {
        Add-Finding "site/ allowlist mismatch. Expected: [$($allowedSiteFiles -join ', ')]; Actual: [$($actualSiteFiles -join ', ')]"
    }

    # Verify site/PROVENANCE.txt hashes
    $provPath = Join-Path $siteDir 'PROVENANCE.txt'
    if (Test-Path -LiteralPath $provPath -PathType Leaf) {
        $provLines = Get-Content -LiteralPath $provPath
        $currentRel = $null
        foreach ($line in $provLines) {
            $trim = $line.Trim()
            if ($trim -match '^site/(.+)$') {
                $currentRel = $Matches[1]
            } elseif ($currentRel -and $trim -match '^sha256:\s*([0-9A-Fa-f]{64})$') {
                $wantHash = $Matches[1].ToUpperInvariant()
                $targetFile = Join-Path $siteDir ($currentRel -replace '/', '\')
                $checks++
                if (-not (Test-Path -LiteralPath $targetFile -PathType Leaf)) {
                    Add-Finding "PROVENANCE.txt references missing file: site/$currentRel"
                } else {
                    $gotHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $targetFile).Hash.ToUpperInvariant()
                    if ($gotHash -cne $wantHash) {
                        Add-Finding "site/$currentRel SHA-256 mismatch: expected $wantHash, got $gotHash"
                    }
                }
                $currentRel = $null
            }
        }
    } else {
        Add-Finding 'site/PROVENANCE.txt is missing'
    }

    # Verify HTML pages: single h1, canonical, og:url, local links exist, listed in sitemap, no placeholders
    $sitemapText = if (Test-Path -LiteralPath (Join-Path $siteDir 'sitemap.xml')) {
        Get-Content -LiteralPath (Join-Path $siteDir 'sitemap.xml') -Raw
    } else { '' }
    $htmlFiles = @(Get-ChildItem -LiteralPath $siteDir -Filter '*.html' -File)
    foreach ($html in $htmlFiles) {
        $text = Get-Content -LiteralPath $html.FullName -Raw
        $checks++
        $h1Matches = [regex]::Matches($text, '<h1\b[^>]*>.*?</h1>', [System.Text.RegularExpressions.RegexOptions]::Singleline)
        if ($h1Matches.Count -ne 1) {
            Add-Finding "site/$($html.Name): expected exactly 1 <h1>, found $($h1Matches.Count)"
        }
        $expectedUrl = if ($html.Name -eq 'index.html') {
            'https://serzhyale.github.io/internal_IP_manager/'
        } else {
            "https://serzhyale.github.io/internal_IP_manager/$($html.Name)"
        }
        $checks++
        if (-not $text.Contains("<link rel=`"canonical`" href=`"$expectedUrl`">")) {
            Add-Finding "site/$($html.Name): missing canonical link '$expectedUrl'"
        }
        $checks++
        if (-not $text.Contains("<meta property=`"og:url`" content=`"$expectedUrl`">")) {
            Add-Finding "site/$($html.Name): missing og:url '$expectedUrl'"
        }
        $checks++
        if (-not $sitemapText.Contains("<loc>$expectedUrl</loc>")) {
            Add-Finding "site/sitemap.xml: missing <loc>$expectedUrl</loc>"
        }
        $checks++
        if ($text -match '\b(?:TODO|TBD|FIXME)\b|\.\.\.') {
            Add-Finding "site/$($html.Name): contains placeholder text (TODO/TBD/FIXME/...)"
        }
        foreach ($m in [regex]::Matches($text, '(?:href|src)="([^"]+)"')) {
            $ref = $m.Groups[1].Value
            if ($ref -match '^(?:https?:|mailto:|#)') { continue }
            $cleanRef = ($ref -split '#', 2)[0]
            if ([string]::IsNullOrWhiteSpace($cleanRef) -or $cleanRef -eq './') { continue }
            $resolved = Join-Path $siteDir ($cleanRef -replace '/', '\')
            $checks++
            if (-not (Test-Path -LiteralPath $resolved -PathType Leaf)) {
                Add-Finding "site/$($html.Name): relative reference '$ref' does not exist in site/"
            }
        }
    }

    if (-not $SiteOnly) {
        # --- 2. Canon stamp and release ledger channels ---
        $canonPath = Join-Path $Root '.sza-canon.json'
        $channelsPath = Join-Path $Root 'docs\releases\channels.json'
        $checks++
        $canon = Get-Content -LiteralPath $canonPath -Raw | ConvertFrom-Json
        $canonChannels = @($canon.channels | Sort-Object) -join ','
        if ($canon.role -ceq 'product') {
            if ($canonChannels -cne 'github,winget') { Add-Finding ".sza-canon.json: role 'product' requires channels [github,winget], got [$canonChannels]" }
        } elseif ($canon.role -ceq 'internal') {
            if ($canonChannels -cne '') { Add-Finding ".sza-canon.json: role 'internal' (pre-release hold) expects empty channels [], got [$canonChannels]" }
        } else {
            Add-Finding ".sza-canon.json: role must be 'product' or 'internal', got '$($canon.role)'"
        }
        if ($canon.versionShape.tagRegex -cne '^v\d{2}\.\d{4}\.\d{4}$') {
            Add-Finding ".sza-canon.json: versionShape.tagRegex mismatch: '$($canon.versionShape.tagRegex)'"
        }
        if ($canon.site.root -cne 'site') { Add-Finding ".sza-canon.json: site.root must be 'site'" }
        if ($canon.privacy.page -cne 'site/privacy.html') { Add-Finding ".sza-canon.json: privacy.page must be 'site/privacy.html'" }

        $checks++
        $channels = Get-Content -LiteralPath $channelsPath -Raw | ConvertFrom-Json
        $ghChan = @($channels.channels | Where-Object { $_.key -eq 'github' })
        $wgChan = @($channels.channels | Where-Object { $_.key -eq 'winget' })
        if ($ghChan.Count -ne 1 -or $ghChan[0].repo -cne 'SerZhyAle/internal_IP_manager') {
            Add-Finding 'docs/releases/channels.json: missing or mismatched github channel (SerZhyAle/internal_IP_manager)'
        }
        if ($wgChan.Count -ne 1 -or $wgChan[0].id -cne 'SerZhyAle.InternalIPManager') {
            Add-Finding 'docs/releases/channels.json: missing or mismatched winget channel (SerZhyAle.InternalIPManager)'
        }

        # --- 3. WinGet manifests (flat dir, CRLF, frozen anchors, single-pin parity) ---
        $wgDir = Join-Path $Root 'publishing\winget'
        if (-not (Test-Path -LiteralPath $wgDir -PathType Container)) {
            Add-Finding 'publishing/winget/ directory is missing'
        } else {
            $wgFiles = @(Get-ChildItem -LiteralPath $wgDir -Force)
            $wgNames = @($wgFiles | ForEach-Object { $_.Name } | Sort-Object)
            $wantWgNames = @(
                'SerZhyAle.InternalIPManager.installer.yaml',
                'SerZhyAle.InternalIPManager.locale.en-US.yaml',
                'SerZhyAle.InternalIPManager.yaml'
            )
            $checks++
            if (($wgNames -join '|') -cne ($wantWgNames -join '|')) {
                Add-Finding "publishing/winget/ must stay flat with exactly 3 manifests. Found: [$($wgNames -join ', ')]"
            }

            $versionsSeen = [System.Collections.Generic.HashSet[string]]::new()
            foreach ($wf in ($wgFiles | Where-Object { -not $_.PSIsContainer -and $_.Extension -eq '.yaml' })) {
                $raw = [System.IO.File]::ReadAllText($wf.FullName)
                $checks++
                if ($raw -match '(?<!`r)`n') {
                    Add-Finding "publishing/winget/$($wf.Name): contains bare LF (must be CRLF for winget-pkgs)"
                }
                if ($raw -notmatch '(?m)^PackageIdentifier:\s*SerZhyAle\.InternalIPManager\r?$') {
                    Add-Finding "publishing/winget/$($wf.Name): missing PackageIdentifier SerZhyAle.InternalIPManager"
                }
                if ($raw -match '(?m)^PackageVersion:\s*(.+?)\r?$') {
                    [void]$versionsSeen.Add($Matches[1].Trim())
                } else {
                    Add-Finding "publishing/winget/$($wf.Name): missing PackageVersion"
                }
            }
            $checks++
            if ($versionsSeen.Count -ne 1) {
                Add-Finding "publishing/winget/ manifests disagree on PackageVersion: [$($versionsSeen -join ', ')]"
            }

            $instFile = Join-Path $wgDir 'SerZhyAle.InternalIPManager.installer.yaml'
            if (Test-Path -LiteralPath $instFile -PathType Leaf) {
                $instRaw = [System.IO.File]::ReadAllText($instFile)
                $checks++
                if ($instRaw -notmatch '(?m)^\s*InstallerType:\s*zip\r?$') { Add-Finding 'installer manifest: InstallerType must be zip' }
                if ($instRaw -notmatch '(?m)^\s*NestedInstallerType:\s*portable\r?$') { Add-Finding 'installer manifest: NestedInstallerType must be portable' }
                if ($instRaw -notmatch '(?m)^\s*-\s*RelativeFilePath:\s*internal_IP_manager\.exe\r?$') { Add-Finding 'installer manifest: RelativeFilePath must be internal_IP_manager.exe' }
                if ($instRaw -match '(?m)^\s*Scope:') { Add-Finding 'installer manifest: must not declare Scope (CHANNEL_MATRIX winget rule)' }
                if ($instRaw -match '(?m)^\s*Dependencies:') { Add-Finding 'installer manifest: must not declare Dependencies (CHANNEL_MATRIX winget rule)' }
            }

            $locFile = Join-Path $wgDir 'SerZhyAle.InternalIPManager.locale.en-US.yaml'
            if (Test-Path -LiteralPath $locFile -PathType Leaf) {
                $locRaw = [System.IO.File]::ReadAllText($locFile)
                $checks++
                if (-not $locRaw.Contains('PackageUrl: https://serzhyale.github.io/internal_IP_manager/')) {
                    Add-Finding 'locale manifest: PackageUrl mismatch'
                }
                if (-not $locRaw.Contains('PrivacyUrl: https://serzhyale.github.io/internal_IP_manager/privacy.html')) {
                    Add-Finding 'locale manifest: PrivacyUrl mismatch'
                }
                if (-not $locRaw.Contains('LicenseUrl: https://github.com/SerZhyAle/internal_IP_manager/blob/main/LICENSE')) {
                    Add-Finding 'locale manifest: LicenseUrl mismatch'
                }
            }

            # Exercise single-pin stamping self-test on temporary copy
            $checks++
            $stampScript = Join-Path $Root 'scripts\stamp-winget.ps1'
            $stampOut = & pwsh -NoProfile -File $stampScript -SelfTest 2>&1
            if ($LASTEXITCODE -ne 0) {
                Add-Finding "scripts/stamp-winget.ps1 -SelfTest failed: $($stampOut -join '; ')"
            }
        }

        # --- 4. Notices match every vendored glyph + .NET runtime ---
        $noticesPath = Join-Path $Root 'THIRD-PARTY-NOTICES.txt'
        $checks++
        if (-not (Test-Path -LiteralPath $noticesPath -PathType Leaf)) {
            Add-Finding 'THIRD-PARTY-NOTICES.txt is missing at repo root'
        } else {
            $noticesRaw = Get-Content -LiteralPath $noticesPath -Raw
            if (-not $noticesRaw.Contains('.NET 8 Runtime')) {
                Add-Finding 'THIRD-PARTY-NOTICES.txt: missing .NET 8 Runtime notice'
            }
            foreach ($glyph in @(Get-ChildItem -LiteralPath (Join-Path $Root 'src\glyphs') -Filter '*.svg' -File)) {
                $id = [System.IO.Path]::GetFileNameWithoutExtension($glyph.Name)
                if (-not $noticesRaw.Contains("``$id``")) {
                    Add-Finding "THIRD-PARTY-NOTICES.txt: missing vendored glyph id '$id'"
                }
            }
        }

        # --- 5. Privacy guard: tracked ipnew.txt has zero device rows ---
        $ipnewPath = Join-Path $Root 'ipnew.txt'
        $checks++
        if (Test-Path -LiteralPath $ipnewPath -PathType Leaf) {
            $nonEmpty = @(Get-Content -LiteralPath $ipnewPath | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
            if ($nonEmpty.Count -gt 1) {
                Add-Finding "ipnew.txt contains $($nonEmpty.Count - 1) data row(s); tracked file must remain header-only"
            }
        }
    }

    if ($findings.Count -gt 0) {
        foreach ($f in $findings) { Write-Output "  - $f" }
        Write-Output "release-surfaces: FAIL ($($findings.Count) finding(s))"
        exit 1
    }

    $scope = if ($SiteOnly) { 'site-only' } else { 'full' }
    Write-Output "release-surfaces: PASS ($checks checks, $scope)"
    exit 0
} catch {
    Write-Output "Could not run release-surfaces check: $($_.Exception.Message)"
    Write-Output 'release-surfaces: COULD NOT VERIFY'
    exit 2
}
