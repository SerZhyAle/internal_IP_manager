<#
.SYNOPSIS
    Build / run / clean helper for internal_IP_manager (.NET 8 WinForms, VB.NET).
.DESCRIPTION
    Thin wrapper over the dotnet CLI so the common actions are one command and the
    configuration is consistent. No logic lives here that the .sln/.vbproj does not already
    define — this only sequences the standard dotnet calls.
.PARAMETER Task
    build (default) | run | clean | rebuild | restore | publish
.PARAMETER Configuration
    Debug (default) | Release
.EXAMPLE
    .\build.ps1
.EXAMPLE
    .\build.ps1 run
.EXAMPLE
    .\build.ps1 publish -Configuration Release
#>
[CmdletBinding()]
param(
    [ValidateSet('build', 'run', 'clean', 'rebuild', 'restore', 'publish')]
    [string]$Task = 'build',

    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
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

switch ($Task) {
    'restore' {
        Invoke-Dotnet @('restore', $Solution)
    }
    'build' {
        Invoke-Dotnet @('build', $Solution, '-c', $Configuration)
    }
    'rebuild' {
        Invoke-Dotnet @('clean', $Solution, '-c', $Configuration)
        Invoke-Dotnet @('build', $Solution, '-c', $Configuration)
    }
    'clean' {
        Invoke-Dotnet @('clean', $Solution, '-c', $Configuration)
    }
    'run' {
        Invoke-Dotnet @('run', '--project', $Project, '-c', $Configuration)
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
    }
}

Write-Host "$Task ($Configuration) OK" -ForegroundColor Green
