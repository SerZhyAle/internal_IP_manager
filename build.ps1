<#
.SYNOPSIS
    Build / run / clean helper for internal_IP_manager (.NET 8 WinForms, VB.NET).
.DESCRIPTION
    Thin wrapper over the dotnet CLI so the common actions are one command and the
    configuration is consistent. No logic lives here that the .sln/.vbproj does not already
    define — this only sequences the standard dotnet calls.
.PARAMETER Task
    build (default) | run | clean | rebuild | restore | publish | package | check
.PARAMETER Configuration
    Debug (default) | Release
.PARAMETER Tag
    Pinned PACKAGE-VERSIONING 0.10 release tag (vYY.MMDD.HHmm), required for -Task package.
.EXAMPLE
    .\build.ps1
.EXAMPLE
    .\build.ps1 check
.EXAMPLE
    .\build.ps1 run
.EXAMPLE
    .\build.ps1 publish -Configuration Release
.EXAMPLE
    .\build.ps1 package -Tag v26.1125.1500
#>
[CmdletBinding()]
param(
    [ValidateSet('build', 'run', 'clean', 'rebuild', 'restore', 'publish', 'package', 'check')]
    [string]$Task = 'build',

    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',

    [string]$Tag = ''
)

$ErrorActionPreference = 'Stop'
$ScriptRoot = $PSScriptRoot
$Solution   = Join-Path $ScriptRoot 'internal_IP_manager.sln'
$Project    = Join-Path $ScriptRoot 'src\internal_IP_manager.vbproj'
$PublishDir = Join-Path $ScriptRoot 'tmp\publish'   # tmp/ is git-ignored
$DeployDir  = 'C:\GD\tc\SZA\_APP'                   # shared drop folder alongside the other local projects

function Invoke-Dotnet {
    param([string[]]$DotnetArgs)
    Write-Host "> dotnet $($DotnetArgs -join ' ')" -ForegroundColor Cyan
    & dotnet @DotnetArgs
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet exited with code $LASTEXITCODE"
    }
}

function Get-SzaPluginRoot {
    if (-not [string]::IsNullOrWhiteSpace($env:CLAUDE_PLUGIN_ROOT) -and (Test-Path -LiteralPath $env:CLAUDE_PLUGIN_ROOT -PathType Container)) {
        return $env:CLAUDE_PLUGIN_ROOT
    }
    $installedPath = Join-Path $HOME '.claude\plugins\installed_plugins.json'
    if (Test-Path -LiteralPath $installedPath -PathType Leaf) {
        try {
            $json = Get-Content -LiteralPath $installedPath -Raw -Encoding utf8 | ConvertFrom-Json
            $entries = $json.plugins.'sza@sza-unified-rules'
            if ($entries) {
                $latest = $entries | Sort-Object lastUpdated -Descending | Select-Object -First 1
                if ($latest -and $latest.installPath -and (Test-Path -LiteralPath $latest.installPath -PathType Container)) {
                    return [string]$latest.installPath
                }
            }
        } catch { }
    }
    return $null
}

function Get-AppBuildVersion {
    param([string]$ArtifactPath)
    if ($ArtifactPath -and (Test-Path -LiteralPath $ArtifactPath -PathType Leaf)) {
        try {
            $pv = [string](Get-Item -LiteralPath $ArtifactPath).VersionInfo.ProductVersion
            if (-not [string]::IsNullOrWhiteSpace($pv)) {
                return ($pv -split '\+', 2)[0].Trim()
            }
        } catch { }
    }
    if (Test-Path -LiteralPath $Project -PathType Leaf) {
        try {
            [xml]$projXml = Get-Content -LiteralPath $Project -Raw -Encoding utf8
            $v = [string]($projXml.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ } | Select-Object -First 1)
            if (-not [string]::IsNullOrWhiteSpace($v)) { return $v.Trim() }
        } catch { }
    }
    return '1.0.0'
}

function Invoke-ReleaseLedgerBuild {
    param(
        [ValidateSet('release', 'test', 'debug')]
        [string]$Kind,
        [string]$ArtifactPath
    )
    try {
        $szaRoot = Get-SzaPluginRoot
        if (-not $szaRoot) {
            Write-Warning 'release-ledger: sza plugin not found; build not recorded.'
            return
        }
        $rl = Join-Path $szaRoot 'tools\harness\releases\release-ledger.ps1'
        if (-not (Test-Path -LiteralPath $rl -PathType Leaf)) {
            Write-Warning "release-ledger: script not found at '$rl'; build not recorded."
            return
        }
        $ver = Get-AppBuildVersion -ArtifactPath $ArtifactPath
        $rlArgs = @('-NoProfile', '-File', $rl, 'build', '-RepoRoot', $ScriptRoot, '-Package', 'app', '-Kind', $Kind, '-Version', $ver)
        if ($ArtifactPath -and (Test-Path -LiteralPath $ArtifactPath -PathType Leaf)) {
            $rlArgs += @('-Artifact', $ArtifactPath)
        }
        $out = & pwsh @rlArgs 2>&1
        $exitCode = $LASTEXITCODE
        foreach ($line in @($out)) { Write-Host $line }
        if ($exitCode -ne 0) {
            Write-Warning "release-ledger: build hook exited $exitCode; continuing without failing build."
        }
    } catch {
        Write-Warning "release-ledger: $($_.Exception.Message); continuing without failing build."
    }
}

$BuildKind = if ($Configuration -eq 'Release') { 'release' } else { 'debug' }
$BuildExe  = Join-Path $ScriptRoot "src\bin\$Configuration\net8.0-windows\internal_IP_manager.exe"

switch ($Task) {
    'restore' {
        Invoke-Dotnet @('restore', $Solution)
    }
    'build' {
        Invoke-Dotnet @('build', $Solution, '-c', $Configuration)
        Invoke-ReleaseLedgerBuild -Kind $BuildKind -ArtifactPath $BuildExe
    }
    'rebuild' {
        Invoke-Dotnet @('clean', $Solution, '-c', $Configuration)
        Invoke-Dotnet @('build', $Solution, '-c', $Configuration)
        Invoke-ReleaseLedgerBuild -Kind $BuildKind -ArtifactPath $BuildExe
    }
    'clean' {
        Invoke-Dotnet @('clean', $Solution, '-c', $Configuration)
    }
    'run' {
        Invoke-Dotnet @('run', '--project', $Project, '-c', $Configuration)
        Invoke-ReleaseLedgerBuild -Kind $BuildKind -ArtifactPath $BuildExe
    }
    'publish' {
        # Self-contained single-file for win-x64; output under tmp/ so it stays out of git.
        Invoke-Dotnet @(
            'publish', $Project,
            '-c', $Configuration,
            '-r', 'win-x64',
            '--self-contained', 'true',
            '-p:PublishSingleFile=true',
            '-o', $PublishDir
        )
        Write-Host "Published to $PublishDir" -ForegroundColor Green

        $exe = Get-Item (Join-Path $PublishDir 'internal_IP_manager.exe') -ErrorAction SilentlyContinue
        if (-not $exe) {
            throw "Publish reported success but internal_IP_manager.exe was not found in $PublishDir"
        }
        if (-not (Test-Path $DeployDir)) {
            New-Item -ItemType Directory -Path $DeployDir | Out-Null
        }
        Copy-Item $exe.FullName -Destination $DeployDir -Force
        Write-Host "Copied $($exe.Name) -> $DeployDir" -ForegroundColor Green
        Invoke-ReleaseLedgerBuild -Kind $BuildKind -ArtifactPath $exe.FullName
    }
    'package' {
        # Public GitHub Release and WinGet portable win-x64 ZIP + SHA-256 sidecar.
        # Pinned strictly to one validated PACKAGE-VERSIONING 0.10 tag (vYY.MMDD.HHmm).
        if ([string]::IsNullOrWhiteSpace($Tag)) {
            throw "Task 'package' requires a pinned release tag: .\build.ps1 package -Tag vYY.MMDD.HHmm"
        }

        $versionScript = Join-Path $ScriptRoot 'scripts\version-stamp.ps1'
        $stampRaw = & pwsh -NoProfile -File $versionScript -Tag $Tag -RepoRoot $ScriptRoot -Json 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "Version stamp validation failed for '$Tag': $($stampRaw -join ' ')"
        }
        $stamp = ($stampRaw | Select-Object -Last 1) | ConvertFrom-Json

        $releaseRoot = Join-Path $ScriptRoot "tmp\release\$($stamp.PackageVersion)"
        $pkgPublish  = Join-Path $releaseRoot 'publish'
        $stageDir    = Join-Path $releaseRoot 'stage'
        $probeDir    = Join-Path $releaseRoot 'zip-probe'
        $zipName     = "internal_IP_manager-$($stamp.PackageVersion)-win-x64.zip"
        $zipPath     = Join-Path $releaseRoot $zipName
        $shaPath     = "$zipPath.sha256"

        if (Test-Path -LiteralPath $releaseRoot) {
            Remove-Item -LiteralPath $releaseRoot -Recurse -Force
        }
        New-Item -ItemType Directory -Path $pkgPublish, $stageDir -Force | Out-Null

        Invoke-Dotnet @(
            'publish', $Project,
            '-c', 'Release',
            '-r', 'win-x64',
            '--self-contained', 'true',
            '-p:PublishSingleFile=true',
            '-p:IncludeNativeLibrariesForSelfExtract=true',
            '-p:PublicPortablePackage=true',
            '-p:DebugType=None',
            '-p:DebugSymbols=false',
            "-p:Version=$($stamp.PackageVersion)",
            "-p:InformationalVersion=$($stamp.ProductVersion)",
            "-p:FileVersion=$($stamp.FileVersion)",
            "-p:AssemblyVersion=$($stamp.AssemblyVersion)",
            '-o', $pkgPublish
        )

        $exe = Get-Item -LiteralPath (Join-Path $pkgPublish 'internal_IP_manager.exe') -ErrorAction SilentlyContinue
        if (-not $exe) {
            throw "Publish succeeded but internal_IP_manager.exe was not found in $pkgPublish"
        }

        $vi = $exe.VersionInfo
        $actualProduct = ($vi.ProductVersion -split '\+', 2)[0].Trim()
        if ($actualProduct -cne $stamp.ProductVersion) {
            throw "PE ProductVersion mismatch: expected '$($stamp.ProductVersion)', got '$($vi.ProductVersion)'."
        }
        if ([version]$vi.FileVersion -ne [version]$stamp.FileVersion) {
            throw "PE FileVersion mismatch: expected '$($stamp.FileVersion)', got '$($vi.FileVersion)'."
        }

        # Strict allowlist: never include ipnew.txt, settings.json, .pdb, or developer artifacts.
        $allowlist = @(
            @{ Name = 'internal_IP_manager.exe'; Source = $exe.FullName },
            @{ Name = 'LICENSE';                 Source = (Join-Path $ScriptRoot 'LICENSE') },
            @{ Name = 'THIRD-PARTY-NOTICES.txt'; Source = (Join-Path $ScriptRoot 'THIRD-PARTY-NOTICES.txt') }
        )
        foreach ($entry in $allowlist) {
            if (-not (Test-Path -LiteralPath $entry.Source -PathType Leaf)) {
                throw "Required release allowlist file missing: $($entry.Source)"
            }
            Copy-Item -LiteralPath $entry.Source -Destination (Join-Path $stageDir $entry.Name) -Force
        }

        Compress-Archive -Path (Join-Path $stageDir '*') -DestinationPath $zipPath -Force

        # Verify ZIP contents against strict allowlist and re-read PE version from the packaged exe.
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zipEntries = [System.Collections.Generic.List[string]]::new()
        $archive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
        try {
            foreach ($e in $archive.Entries) {
                $zipEntries.Add($e.FullName)
            }
        } finally {
            $archive.Dispose()
        }
        $expectedNames = @($allowlist | ForEach-Object { $_.Name } | Sort-Object)
        $actualNames   = @($zipEntries | Sort-Object)
        if (($actualNames -join '|') -cne ($expectedNames -join '|')) {
            throw "ZIP allowlist mismatch: expected [$($expectedNames -join ', ')], got [$($actualNames -join ', ')]."
        }

        New-Item -ItemType Directory -Path $probeDir -Force | Out-Null
        try {
            Expand-Archive -LiteralPath $zipPath -DestinationPath $probeDir -Force
            $zippedVi = (Get-Item -LiteralPath (Join-Path $probeDir 'internal_IP_manager.exe')).VersionInfo
            $zippedProduct = ($zippedVi.ProductVersion -split '\+', 2)[0].Trim()
            if ($zippedProduct -cne $stamp.ProductVersion -or [version]$zippedVi.FileVersion -ne [version]$stamp.FileVersion) {
                throw "Packaged exe version mismatch: ProductVersion='$($zippedVi.ProductVersion)' FileVersion='$($zippedVi.FileVersion)'."
            }
        } finally {
            if (Test-Path -LiteralPath $probeDir) { Remove-Item -LiteralPath $probeDir -Recurse -Force -ErrorAction SilentlyContinue }
        }

        $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToUpperInvariant()
        [System.IO.File]::WriteAllText($shaPath, "$hash  $zipName`n", [System.Text.ASCIIEncoding]::new())
        Write-Host "Packaged $zipPath" -ForegroundColor Green
        Write-Host "SHA256:  $hash" -ForegroundColor Green
        Invoke-ReleaseLedgerBuild -Kind 'release' -ArtifactPath $zipPath
    }
    'check' {
        # Fast static checks between releases (<= 5 s).
        # Enforces rules from CLAUDE.md:
        # 1. No permanent log lines embedding ticket IDs (TASK-N: / INTIPM-N: only in BlockNeedUserTest).
        # 2. No verification tags outside BlockNeedUserTest.
        # 3. Column names referenced through Col.* constants, not hardcoded strings for known column names.
        # 4. Every window has a row in the help map, and every help element still names a real control.
        # 5. No colour literal outside Palette.vb.
        # 6. PACKAGE-VERSIONING 0.10 self-test and public release surface checks (manifests, site, notices, clean ipnew.txt).
        $srcFiles = Get-ChildItem -Path (Join-Path $ScriptRoot 'src') -Filter '*.vb'
        $errors = [System.Collections.Generic.List[string]]::new()

        # Check 1 & 2: Verification tags / ticket IDs in code
        foreach ($file in $srcFiles) {
            $content = Get-Content -LiteralPath $file.FullName
            for ($i = 0; $i -lt $content.Count; $i++) {
                $line = $content[$i]
                $lineNum = $i + 1
                $trimmed = $line.Trim()
                if ($trimmed.StartsWith("'") -or $trimmed.StartsWith("REM ", [System.StringComparison]::OrdinalIgnoreCase)) {
                    continue
                }
                if ($line -match '(?:TASK|INTIPM)-\d+:') {
                    $errors.Add("$($file.Name):$lineNum has temporary verification probe outside BlockNeedUserTest: $trimmed")
                }
            }
        }

        # Check 3: Raw column names check (Columns.vb defines them, so skip it)
        foreach ($file in ($srcFiles | Where-Object { $_.Name -ne 'Columns.vb' })) {
            $content = Get-Content -LiteralPath $file.FullName
            for ($i = 0; $i -lt $content.Count; $i++) {
                $line = $content[$i]
                $lineNum = $i + 1
                $trimmed = $line.Trim()
                if ($trimmed.StartsWith("'") -or $trimmed.StartsWith("REM ", [System.StringComparison]::OrdinalIgnoreCase)) {
                    continue
                }
                if ($line -match '(?i)(row|item|Columns|Cells)\s*\(\s*"(#|IP4|MAC Address|Updated At)"\s*\)') {
                    $errors.Add("$($file.Name):$lineNum uses raw column string literal instead of Col.*: $trimmed")
                }
            }
        }

        # Check 5: colours come from Palette.vb only (APP-STYLE rule 3). Outside it a named colour, an RGB literal or a
        # hex literal fails; Color.FromArgb(<alpha>, Palette.<role>) stays allowed, it only sets the opacity of a role.
        foreach ($file in ($srcFiles | Where-Object { $_.Name -ne 'Palette.vb' })) {
            $content = Get-Content -LiteralPath $file.FullName
            for ($i = 0; $i -lt $content.Count; $i++) {
                $line = $content[$i]
                $trimmed = $line.Trim()
                if ($trimmed.StartsWith("'")) { continue }
                $code = ($line -split "'", 2)[0]
                if ($code -match '\bColor\.(?!FromArgb\(\s*\d+\s*,\s*Palette\.)[A-Za-z]+' -or $code -match '"#[0-9A-Fa-f]{6}"') {
                    $errors.Add("$($file.Name):$($i + 1) uses a colour literal outside Palette.vb: $trimmed")
                }
            }
        }

        # Check 4: in-app help (CONTEXT-HELP rule 19): windows against src/help-map.json. The gate prints its own
        # findings and verdict line, and exits 1 (findings) or 2 (could not verify).
        & (Join-Path $ScriptRoot 'scripts\check-help.ps1') | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) {
            $errors.Add("scripts/check-help.ps1 exited $LASTEXITCODE (its findings and verdict line are printed above)")
        }

        # Check 6: PACKAGE-VERSIONING 0.10 self-test and public release surface checks.
        & (Join-Path $ScriptRoot 'scripts\version-stamp.ps1') -SelfTest | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) {
            $errors.Add("scripts/version-stamp.ps1 -SelfTest exited $LASTEXITCODE")
        }
        & (Join-Path $ScriptRoot 'scripts\check-release-surfaces.ps1') -Root $ScriptRoot | ForEach-Object { Write-Host $_ }
        if ($LASTEXITCODE -ne 0) {
            $errors.Add("scripts/check-release-surfaces.ps1 exited $LASTEXITCODE")
        }

        if ($errors.Count -gt 0) {
            Write-Host "Check failed ($($errors.Count) finding(s)):" -ForegroundColor Red
            foreach ($err in $errors) {
                Write-Host "  - $err" -ForegroundColor Yellow
            }
            throw "Fast checks failed."
        }

        Write-Host "Fast checks passed (0 findings across $($srcFiles.Count) files)." -ForegroundColor Green
    }
}

Write-Host "$Task ($Configuration) OK" -ForegroundColor Green
