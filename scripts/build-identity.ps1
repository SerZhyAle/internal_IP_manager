<#
.SYNOPSIS
    Generate the Windows and documentation artwork from assets/identity/mark.svg.
.DESCRIPTION
    The master uses solid paths with a common SVG and WPF geometry syntax. Use PowerShell 7 on Windows.
    Exit 0: current or written. Exit 1: stale output in check mode or generation error.
.PARAMETER Check
    Compare the generated contents to the files on disk without changing them.
.EXAMPLE
    pwsh -NoProfile -Sta -File scripts/build-identity.ps1
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase

function Get-Sha256([byte[]]$Bytes) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes)).ToLowerInvariant()
}

function New-MarkPng([int]$Size) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $context = $visual.RenderOpen()
    try {
        $scale = $Size / $masterSize
        $context.PushTransform([Windows.Media.ScaleTransform]::new($scale, $scale))
        foreach ($path in $paths) {
            $context.DrawGeometry($path.Brush, $null, $path.Geometry)
        }
        $context.Pop()
    } finally {
        $context.Close()
    }

    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($Size, $Size, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $memory = [IO.MemoryStream]::new()
    try {
        $encoder.Save($memory)
        return ,($memory.ToArray())
    } finally {
        $memory.Dispose()
    }
}

function New-MarkIco($Frames) {
    $memory = [IO.MemoryStream]::new()
    $writer = [IO.BinaryWriter]::new($memory)
    try {
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]$Frames.Count)
        $offset = 6 + 16 * $Frames.Count
        foreach ($frame in $Frames) {
            $dimension = [byte]($frame.Size % 256)
            $writer.Write($dimension)
            $writer.Write($dimension)
            $writer.Write([uint16]0)
            $writer.Write([uint16]1)
            $writer.Write([uint16]32)
            $writer.Write([uint32]$frame.Bytes.Length)
            $writer.Write([uint32]$offset)
            $offset += $frame.Bytes.Length
        }
        foreach ($frame in $Frames) {
            $writer.Write([byte[]]$frame.Bytes)
        }
        return ,($memory.ToArray())
    } finally {
        $writer.Dispose()
    }
}

$root = Split-Path -Parent $PSScriptRoot
$identity = 'assets/identity'
$masterPath = "$identity/mark.svg"
$masterBytes = [IO.File]::ReadAllBytes((Join-Path $root $masterPath))
[xml]$master = [Text.Encoding]::UTF8.GetString($masterBytes)
$svg = $master.DocumentElement
$viewBox = $svg.GetAttribute('viewBox') -split '\s+'
$masterSize = [int]$viewBox[2]
$elements = @($svg.ChildNodes | Where-Object NodeType -eq Element)
if ($svg.LocalName -ne 'svg' -or $svg.Attributes.Count -ne 2 -or $viewBox.Count -ne 4 -or
    $viewBox[0] -ne '0' -or $viewBox[1] -ne '0' -or $masterSize -le 0 -or
    [int]$viewBox[3] -ne $masterSize -or $elements.Count -eq 0) {
    throw 'The identity master must have a square, zero-origin viewBox and solid paths.'
}
$paths = foreach ($element in $elements) {
    if ($element.LocalName -ne 'path' -or $element.Attributes.Count -ne 2 -or
        $element.GetAttribute('fill') -notmatch '^#[0-9a-fA-F]{6}$' -or !$element.HasAttribute('d')) {
        throw 'Every path must have only a solid hex fill and path data.'
    }
    [pscustomobject]@{
        Brush = [Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString($element.GetAttribute('fill')))
        Geometry = [Windows.Media.Geometry]::Parse('F1 ' + $element.GetAttribute('d'))
    }
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$frames = foreach ($size in $sizes) {
    [pscustomobject]@{ Size = $size; Bytes = (New-MarkPng $size) }
}
$iconPath = "$identity/out/ip-manager.ico"
$nativePath = "$identity/out/header.png"
$readmePath = "$identity/out/readme.svg"
$headerSize = 128
$output = [ordered]@{}
$output[$iconPath] = New-MarkIco $frames
$output[$nativePath] = ($frames | Where-Object Size -eq $headerSize).Bytes
$output[$readmePath] = $masterBytes

$rows = @(
    [ordered]@{ surface = 'app.exe-ico'; path = $iconPath; format = 'ico'; width = 256; height = 256 }
    [ordered]@{ surface = 'app.titlebar'; path = $iconPath; format = 'ico'; width = 256; height = 256 }
    [ordered]@{ surface = 'app.about'; path = $nativePath; format = 'png'; width = $headerSize; height = $headerSize }
    [ordered]@{ surface = 'help.head'; path = $nativePath; format = 'png'; width = $headerSize; height = $headerSize }
    [ordered]@{ surface = 'readme.head'; path = $readmePath; format = 'svg' }
)
foreach ($row in $rows) {
    $row.sha256 = Get-Sha256 $output[$row.path]
}
$manifest = [ordered]@{
    schemaVersion = 1
    product = 'IP Manager'
    family = $null
    master = [ordered]@{
        svg = $masterPath
        background = $elements[0].GetAttribute('fill')
        sha256 = Get-Sha256 $masterBytes
    }
    generator = 'pwsh -NoProfile -Sta -File scripts/build-identity.ps1'
    renditions = $rows
}
$json = ($manifest | ConvertTo-Json -Depth 6).Replace("`r`n", "`n")
$output["$identity/identity-manifest.json"] = [Text.Encoding]::UTF8.GetBytes($json + "`n")

$stale = 0
foreach ($entry in $output.GetEnumerator()) {
    $path = Join-Path $root $entry.Key
    if ([IO.File]::Exists($path) -and (Get-Sha256 ([IO.File]::ReadAllBytes($path))) -eq (Get-Sha256 $entry.Value)) {
        continue
    }
    if ($Check) {
        Write-Output "Stale or missing: $($entry.Key)"
        $stale++
    } else {
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $path))
        [IO.File]::WriteAllBytes($path, $entry.Value)
    }
}
if ($stale -gt 0) {
    Write-Output "identity generator: FAIL ($stale stale or missing files)"
    exit 1
}
Write-Output "identity generator: PASS ($($output.Count) outputs, $($rows.Count) surfaces, $($frames.Count) ICO frames)"
