<#
.SYNOPSIS
    In-app help gate (CONTEXT-HELP rule 19, rung 1): the windows of the app against src/help-map.json.
.DESCRIPTION
    Fails on: a window class (a class that inherits Form) with no map row; a map row that names a class that is
    not a window; a row whose form is not layer or none; a none row without a reason; a message-box count that
    differs from the grouped row; a help element of HelpContent.vb that has no layer row, or whose control
    name no longer exists in the sources; a layer row with no elements or no help-button element; a command glyph
    without an embedded SVG or help entry. This app provides native layers.
    Exit codes: 0 PASS, 1 FAIL (findings printed above the verdict), 2 COULD NOT VERIFY (an input is missing or
    unreadable). The last line written to stdout is the verdict line (CHECK-VERDICT).
.PARAMETER Root
    Repository root; defaults to the parent of this script's folder.
.EXAMPLE
    pwsh -File .\scripts\check-help.ps1
#>
[CmdletBinding()]
param(
    [string]$Root = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

try {
    $src = Join-Path $Root 'src'
    $mapPath = Join-Path $src 'help-map.json'
    $contentPath = Join-Path $src 'HelpContent.vb'
    $askPath = Join-Path $src 'HelpAsk.vb'
    $glyphPath = Join-Path $src 'CommandGlyphs.vb'
    foreach ($required in @($mapPath, $contentPath, $askPath, $glyphPath)) {
        if (-not (Test-Path -LiteralPath $required)) {
            Write-Output "Missing input: $required"
            Write-Output 'help: COULD NOT VERIFY (an input file is missing)'
            exit 2
        }
    }

    $files = @(Get-ChildItem -LiteralPath $src -Filter '*.vb' -File)
    $findings = [System.Collections.Generic.List[string]]::new()
    $map = Get-Content -LiteralPath $mapPath -Raw | ConvertFrom-Json
    if ($map.schemaVersion -ne 1) {
        $findings.Add("help-map.json: schemaVersion is '$($map.schemaVersion)', this gate reads 1")
    }

    # Window classes: the source of truth for the surface list.
    $windowClasses = [System.Collections.Generic.List[string]]::new()
    foreach ($file in $files) {
        $current = $null
        foreach ($line in (Get-Content -LiteralPath $file.FullName)) {
            if ($line -match '^\s*(?:Public\s+|Friend\s+|Private\s+)?(?:Partial\s+)?(?:NotInheritable\s+|MustInherit\s+)?Class\s+(\w+)') {
                $current = $Matches[1]
                continue
            }
            if ($current -and $line -match '^\s*Inherits\s+(?:System\.Windows\.Forms\.)?Form\s*$' -and -not $windowClasses.Contains($current)) {
                $windowClasses.Add($current)
            }
        }
    }

    # Rows: form, reason, class.
    $ids = @{}
    foreach ($row in $map.surfaces) {
        if ($ids.ContainsKey($row.id)) { $findings.Add("help-map.json: duplicate row id '$($row.id)'") }
        $ids[$row.id] = $true
        if ($row.form -notin @('layer', 'none')) {
            $findings.Add("row '$($row.id)': form '$($row.form)' is not built (layer or none)")
        }
        if ($row.form -eq 'none' -and [string]::IsNullOrWhiteSpace($row.reason)) {
            $findings.Add("row '$($row.id)': a none row needs a reason")
        }
        if ($row.class -and -not $windowClasses.Contains($row.class)) {
            $findings.Add("row '$($row.id)': class '$($row.class)' is not a window class in src/ (row with no surface)")
        }
    }
    foreach ($cls in $windowClasses) {
        if (-not ($map.surfaces | Where-Object { $_.class -eq $cls })) {
            $findings.Add("window class '$cls' has no row in help-map.json (surface with no row)")
        }
    }

    # Message boxes: one grouped none row counts the call sites, so a new message is a conscious map edit.
    $siteCount = 0
    foreach ($file in ($files | Where-Object { $_.Name -ne 'UserMessages.vb' })) {
        foreach ($line in (Get-Content -LiteralPath $file.FullName)) {
            if ($line.TrimStart().StartsWith("'")) { continue }
            $siteCount += [regex]::Matches($line, 'MessageBox\.Show\(|UserMessages\.ShowError\(').Count
        }
    }
    $messageRows = @($map.surfaces | Where-Object { $_.PSObject.Properties['sites'] })
    if ($messageRows.Count -ne 1) {
        $findings.Add("help-map.json: exactly one row must count the message sites, found $($messageRows.Count)")
    } elseif ([int]$messageRows[0].sites -ne $siteCount) {
        $findings.Add("message sites: the map counts $($messageRows[0].sites), the sources have $siteCount; update the row after deciding each new message is its own explanation")
    }

    # Elements of HelpContent.vb: surface row, control name still present, help button.
    $buttonKey = [regex]::Match((Get-Content -LiteralPath $askPath -Raw), 'Const\s+ButtonKey\s+As\s+String\s*=\s*"(\w+)"').Groups[1].Value
    if (-not $buttonKey) {
        $findings.Add('HelpAsk.vb: the ButtonKey constant was not found')
    }
    $elementPattern = 'New HelpElement\("(?<s>[^"]+)",\s*(?:"(?<k>[^"]+)"|HelpAsk\.ButtonKey),\s*"(?<n>[^"]+)"'
    $elements = @()
    foreach ($m in [regex]::Matches((Get-Content -LiteralPath $contentPath -Raw), $elementPattern)) {
        $key = if ($m.Groups['k'].Success) { $m.Groups['k'].Value } else { $buttonKey }
        $elements += [pscustomobject]@{ Surface = $m.Groups['s'].Value; Key = $key; Name = $m.Groups['n'].Value }
    }
    $otherSources = ($files | Where-Object { $_.Name -notin @('HelpContent.vb', 'CommandGlyphs.vb') } |
        ForEach-Object { Get-Content -LiteralPath $_.FullName -Raw }) -join "`n"
    foreach ($el in $elements) {
        $row = $map.surfaces | Where-Object { $_.id -eq $el.Surface }
        if (-not $row -or $row.form -ne 'layer') {
            $findings.Add("element '$($el.Name)': surface '$($el.Surface)' has no layer row in help-map.json")
        }
        if ($el.Key -and -not $otherSources.Contains('"' + $el.Key + '"')) {
            $findings.Add("element '$($el.Name)' of '$($el.Surface)': control name '$($el.Key)' is no longer in the sources")
        }
    }
    $layerRows = @($map.surfaces | Where-Object { $_.form -eq 'layer' })
    foreach ($row in $layerRows) {
        $own = @($elements | Where-Object { $_.Surface -eq $row.id })
        if ($own.Count -eq 0) { $findings.Add("layer row '$($row.id)': HelpContent.vb has no elements for it") }
        elseif (-not ($own | Where-Object { $_.Key -eq $buttonKey })) {
            $findings.Add("layer row '$($row.id)': no element documents the help button '$buttonKey'")
        }
    }

    $glyphPattern = '(?m)^\s*\{(?:"(?<key>\w+)"|HelpAsk\.ButtonKey),\s*"(?<id>[a-z][a-z0-9.-]+)"\},?\s*$'
    $glyphs = [regex]::Matches((Get-Content -LiteralPath $glyphPath -Raw), $glyphPattern)
    $glyphEntries = 0
    if ($glyphs.Count -eq 0) { $findings.Add('CommandGlyphs.vb: no glyph definitions found') }
    foreach ($glyph in $glyphs) {
        $key = if ($glyph.Groups['key'].Success) { $glyph.Groups['key'].Value } else { $buttonKey }
        $id = $glyph.Groups['id'].Value
        $entries = @($elements | Where-Object Key -ceq $key)
        if ($entries.Count -eq 0) { $findings.Add("command '$key' has glyph '$id' and no help entry") }
        if (-not (Test-Path -LiteralPath (Join-Path $src "glyphs/$id.svg") -PathType Leaf)) {
            $findings.Add("command '$key': glyph resource '$id.svg' is missing")
        }
        $glyphEntries += $entries.Count
    }

    if ($findings.Count -gt 0) {
        foreach ($f in $findings) { Write-Output "  - $f" }
        Write-Output "help: FAIL ($($findings.Count) finding(s))"
        exit 1
    }
    Write-Output "help: PASS ($($layerRows.Count) window(s) with help, $(@($map.surfaces).Count) map row(s), $($elements.Count) element(s), $glyphEntries glyph entries, $siteCount message site(s))"
    exit 0
} catch {
    Write-Output "Could not run the help gate: $($_.Exception.Message)"
    Write-Output 'help: COULD NOT VERIFY (the gate could not read its inputs)'
    exit 2
}
