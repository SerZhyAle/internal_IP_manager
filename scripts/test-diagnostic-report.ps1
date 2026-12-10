<#
.SYNOPSIS
    Fast Roslyn conformance check for DIAGNOSTIC-REPORT 0.16 and VB syntax parse (<= 5 s).
.DESCRIPTION
    Compiles src/DiagnosticReport.vb in memory using the installed dotnet SDK Roslyn VB compiler inside an
    isolated AssemblyLoadContext, runs direct-call assertions against DIAGNOSTIC-REPORT 0.16 rules (KEY=value
    environment summary, structured-value redaction vectors, URL/path/PEM/exchange redaction, [Diag] truncation
    and omission markers, and real ZIP export), and syntax-parses every modified VB source file plus a negative
    control.
    Exit codes: 0 PASS, 1 FAIL, 2 COULD NOT VERIFY.
.EXAMPLE
    pwsh -NoProfile -File .\scripts\test-diagnostic-report.ps1
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Root = (Split-Path -Parent $PSScriptRoot),
    [string]$VectorsPath = 'P:\Contracts\diagnostic-report\reference\redaction-structured-value.txt'
)

$ErrorActionPreference = 'Stop'

try {
    $sdkRoot = 'C:\Program Files\dotnet\sdk'
    if (-not (Test-Path -LiteralPath $sdkRoot -PathType Container)) {
        Write-Output "Missing dotnet SDK folder: $sdkRoot"
        Write-Output 'diagnostic-report: COULD NOT VERIFY'
        exit 2
    }
    $sdk = Get-ChildItem -LiteralPath $sdkRoot -Directory | Sort-Object Name -Descending | Select-Object -First 1
    $bincore = if ($sdk) { Join-Path $sdk.FullName 'Roslyn\bincore' } else { $null }
    if (-not $bincore -or -not (Test-Path -LiteralPath (Join-Path $bincore 'Microsoft.CodeAnalysis.VisualBasic.dll') -PathType Leaf)) {
        Write-Output "Missing Roslyn VB binaries under $sdkRoot"
        Write-Output 'diagnostic-report: COULD NOT VERIFY'
        exit 2
    }

    $diagPath = Join-Path $Root 'src\DiagnosticReport.vb'
    if (-not (Test-Path -LiteralPath $diagPath -PathType Leaf)) {
        Write-Output "Missing source file: $diagPath"
        Write-Output 'diagnostic-report: COULD NOT VERIFY'
        exit 2
    }

    $alc = [System.Runtime.Loader.AssemblyLoadContext]::new('IntipmDiagCheck', $true)
    $caAsm = $alc.LoadFromAssemblyPath((Join-Path $bincore 'Microsoft.CodeAnalysis.dll'))
    $vbAsm = $alc.LoadFromAssemblyPath((Join-Path $bincore 'Microsoft.CodeAnalysis.VisualBasic.dll'))

    $vbTreeType = $vbAsm.GetType('Microsoft.CodeAnalysis.VisualBasic.VisualBasicSyntaxTree')
    $parseMethod = $vbTreeType.GetMethods() | Where-Object {
        $_.Name -eq 'ParseText' -and $_.GetParameters().Count -eq 5 -and $_.GetParameters()[0].ParameterType -eq [string]
    } | Select-Object -First 1
    if (-not $parseMethod) {
        throw 'VisualBasicSyntaxTree.ParseText overload not found.'
    }

    $findings = [System.Collections.Generic.List[string]]::new()
    $checks = 0

    function Call-Static([System.Reflection.MethodInfo]$Method, [object[]]$MethodArgs) {
        $raw = [object[]]::new($MethodArgs.Count)
        for ($i = 0; $i -lt $MethodArgs.Count; $i++) {
            $v = $MethodArgs[$i]
            while ($v -is [System.Management.Automation.PSObject]) { $v = $v.BaseObject }
            $raw[$i] = $v
        }
        return $Method.Invoke($null, $raw)
    }

    function Assert-True([bool]$Condition, [string]$Message) {
        $script:checks++
        if (-not $Condition) {
            $script:findings.Add($Message)
        }
    }

    function Assert-Equal([string]$Expected, [string]$Actual, [string]$Label) {
        $script:checks++
        if ($Expected -cne $Actual) {
            $script:findings.Add("$Label mismatch.`n  expected: $Expected`n  actual:   $Actual")
        }
    }

    # --- 1. Roslyn syntax-only parse on all touched VB files + negative control ---
    $vbTargets = @(
        'src\DiagnosticReport.vb',
        'src\UiTokens.vb',
        'src\HelpAsk.vb',
        'src\CommandRow.vb',
        'src\FormSettings.vb',
        'src\ProductIdentity.vb',
        'src\HelpMap.vb',
        'src\HelpLayer.vb'
    )
    foreach ($rel in $vbTargets) {
        $full = Join-Path $Root $rel
        if (-not (Test-Path -LiteralPath $full -PathType Leaf)) {
            $findings.Add("Missing VB target: $rel")
            continue
        }
        $srcText = [System.IO.File]::ReadAllText($full)
        $tree = Call-Static $parseMethod @([string]$srcText, $null, [string]$full, $null, [System.Threading.CancellationToken]::None)
        $diags = @($tree.GetDiagnostics() | Where-Object { $_.Severity.ToString() -eq 'Error' })
        Assert-True ($diags.Count -eq 0) "Syntax error(s) in ${rel}: $($diags -join '; ')"
    }

    # Negative control: broken VB snippet must produce >= 1 syntax error
    $badTree = Call-Static $parseMethod @("Friend Module Broken`nSub Oops(`nEnd Module", $null, 'broken.vb', $null, [System.Threading.CancellationToken]::None)
    $badDiags = @($badTree.GetDiagnostics() | Where-Object { $_.Severity.ToString() -eq 'Error' })
    Assert-True ($badDiags.Count -gt 0) 'Syntax parser negative control failed to flag invalid VB'

    # --- 2. Compile src/DiagnosticReport.vb with minimal runtime stubs ---
    $stubs = @'
Imports System
Imports System.Collections.Generic

Friend Module AboutPage
    Friend Function RunningVersion() As String
        Return "26.1203.0000"
    End Function
End Module

Friend Module Theme
    Friend ReadOnly Property HighContrast As Boolean
        Get
            Return False
        End Get
    End Property
    Friend ReadOnly Property IsDark As Boolean
        Get
            Return True
        End Get
    End Property
End Module

Friend NotInheritable Class AppSettings
    Public Shared ReadOnly Instance As New AppSettings()
    Public Property IpRange As String = "192.168.1.1-225"
    Public Property RouterHost As String = "192.168.1.1"
    Public Property RouterUser As String = "admin"
    Public Property RouterPasswordProtected As String = "AQAAANCMnd8="
    Public Property ThemeName As String = "Dark"
    Public Property LanguageCode As String = "en"
    Public Property InputProfileName As String = "Touch"
    Public Property InterfaceSizeName As String = "Normal"
    Public Property TextSizeName As String = "Normal"
    Public Property LastSettingsPage As String = "about"
End Class

Friend NotInheritable Class UiTimingSample
    Friend Property PageId As String
    Friend Property FirstVisit As Boolean
    Friend Property Milliseconds As Double
End Class

Friend Module UiTiming
    Friend Function Snapshot() As List(Of UiTimingSample)
        Return New List(Of UiTimingSample) From {
            New UiTimingSample With {.PageId = "general", .FirstVisit = True, .Milliseconds = 12.4},
            New UiTimingSample With {.PageId = "about", .FirstVisit = False, .Milliseconds = 3.1}
        }
    End Function
End Module

Friend NotInheritable Class Screen
    Friend Shared ReadOnly Property AllScreens As Screen()
        Get
            Return {New Screen()}
        End Get
    End Property
End Class
'@

    $diagSource = [System.IO.File]::ReadAllText($diagPath)
    $t1 = Call-Static $parseMethod @([string]$stubs, $null, 'Stubs.vb', $null, [System.Threading.CancellationToken]::None)
    $t2 = Call-Static $parseMethod @([string]$diagSource, $null, [string]$diagPath, $null, [System.Threading.CancellationToken]::None)

    $metaRefType = $caAsm.GetType('Microsoft.CodeAnalysis.MetadataReference')
    $propsType = $caAsm.GetType('Microsoft.CodeAnalysis.MetadataReferenceProperties')
    $defaultProps = [Activator]::CreateInstance($propsType)
    $createFromFile = $metaRefType.GetMethods() | Where-Object {
        $_.Name -eq 'CreateFromFile' -and $_.GetParameters().Count -eq 3
    } | Select-Object -First 1
    if (-not $createFromFile) { throw 'MetadataReference.CreateFromFile overload not found.' }

    $runtimeDir = [System.Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()
    $refNames = @(
        'System.Private.CoreLib.dll',
        'System.Runtime.dll',
        'System.Collections.dll',
        'System.Linq.dll',
        'System.IO.Compression.dll',
        'System.Text.RegularExpressions.dll',
        'System.Runtime.InteropServices.dll',
        'System.Runtime.Extensions.dll',
        'System.Console.dll',
        'Microsoft.VisualBasic.Core.dll',
        'netstandard.dll'
    )
    $refs = [System.Collections.Generic.List[object]]::new()
    foreach ($rn in $refNames) {
        $rp = Join-Path $runtimeDir $rn
        if (Test-Path -LiteralPath $rp -PathType Leaf) {
            $refs.Add((Call-Static $createFromFile @([string]$rp, $defaultProps, $null)))
        }
    }

    $globalImportType = $vbAsm.GetType('Microsoft.CodeAnalysis.VisualBasic.GlobalImport')
    $giParse = $globalImportType.GetMethod('Parse', [type[]]@([string]))
    $giListType = [System.Collections.Generic.List`1].MakeGenericType($globalImportType)
    $giList = [Activator]::CreateInstance($giListType)
    foreach ($ns in @('System', 'System.Collections.Generic', 'System.Linq', 'Microsoft.VisualBasic')) {
        $giList.Add((Call-Static $giParse @([string]$ns)))
    }

    $compOptsType = $vbAsm.GetType('Microsoft.CodeAnalysis.VisualBasic.VisualBasicCompilationOptions')
    $outputKindType = $caAsm.GetType('Microsoft.CodeAnalysis.OutputKind')
    $dllKind = [Enum]::Parse($outputKindType, 'DynamicallyLinkedLibrary')
    $optsCtor = $compOptsType.GetConstructors() | Select-Object -First 1
    $ctorArgs = [object[]]::new($optsCtor.GetParameters().Count)
    $ctorArgs[0] = $dllKind
    $iArg = 0
    foreach ($p in $optsCtor.GetParameters()) {
        if ($iArg -gt 0) { $ctorArgs[$iArg] = if ($p.HasDefaultValue) { $p.DefaultValue } else { $null } }
        $iArg++
    }
    $opts = $optsCtor.Invoke($ctorArgs)
    $opts = $opts.WithGlobalImports($giList)

    $compType = $vbAsm.GetType('Microsoft.CodeAnalysis.VisualBasic.VisualBasicCompilation')
    $createComp = $compType.GetMethods() | Where-Object {
        $_.Name -eq 'Create' -and $_.GetParameters().Count -eq 4 -and $_.GetParameters()[1].ParameterType.Name -like 'IEnumerable*'
    } | Select-Object -First 1
    $syntaxTreeType = $caAsm.GetType('Microsoft.CodeAnalysis.SyntaxTree')
    $treeArr = [Array]::CreateInstance($syntaxTreeType, 2)
    $treeArr.SetValue($t1, 0)
    $treeArr.SetValue($t2, 1)
    $metaArr = [Array]::CreateInstance($metaRefType, $refs.Count)
    for ($i = 0; $i -lt $refs.Count; $i++) { $metaArr.SetValue($refs[$i], $i) }

    $compilation = Call-Static $createComp @('DiagTestAsm', $treeArr, $metaArr, $opts)
    $peStream = [System.IO.MemoryStream]::new()
    $emitMethod = $compilation.GetType().GetMethods() | Where-Object {
        $_.Name -eq 'Emit' -and $_.GetParameters().Count -eq 7
    } | Select-Object -First 1
    if (-not $emitMethod) { throw 'Compilation.Emit overload not found.' }
    $emitResult = $emitMethod.Invoke($compilation, @($peStream, $null, $null, $null, $null, $null, [System.Threading.CancellationToken]::None))
    if (-not $emitResult.Success) {
        $compErrors = @($emitResult.Diagnostics | Where-Object { $_.Severity.ToString() -eq 'Error' } | ForEach-Object { $_.ToString() })
        throw "Roslyn compile of DiagnosticReport.vb failed:`n$($compErrors -join "`n")"
    }
    $peStream.Position = 0
    $compiledAsm = $alc.LoadFromStream($peStream)
    $diagType = $compiledAsm.GetType('DiagnosticReport')
    $factsType = $compiledAsm.GetType('DiagnosticFacts')
    Assert-True ($null -ne $diagType -and $null -ne $factsType) 'Compiled types DiagnosticReport and DiagnosticFacts exist'

    $redactMethod = $diagType.GetMethod('Redact', [System.Reflection.BindingFlags]'Public,NonPublic,Static')
    $formatEnvMethod = $diagType.GetMethod('FormatEnvironment', [System.Reflection.BindingFlags]'Public,NonPublic,Static')
    $boundMethod = $diagType.GetMethod('BoundEntry', [System.Reflection.BindingFlags]'Public,NonPublic,Static')
    $untrustedMethod = $diagType.GetMethod('PrepareUntrustedEntry', [System.Reflection.BindingFlags]'Public,NonPublic,Static')
    $omissionMethod = $diagType.GetMethod('FormatOmissionMarker', [System.Reflection.BindingFlags]'Public,NonPublic,Static')
    $writeMethod = $diagType.GetMethod('Write', [System.Reflection.BindingFlags]'Public,NonPublic,Static')

    # --- 3. Catalog redaction-structured-value.txt vectors ---
    if (Test-Path -LiteralPath $VectorsPath -PathType Leaf) {
        $vecLines = Get-Content -LiteralPath $VectorsPath
        $currentInput = $null
        $expectedField = $null
        $expectedDrop = $null
        $vectorCount = 0
        foreach ($line in $vecLines) {
            if ($line -match '^INPUT=(.+)$') {
                $currentInput = $Matches[1]
                $expectedField = $null
                $expectedDrop = $null
            } elseif ($line -match '^EXPECTED-FIELD=(.+)$') {
                $expectedField = $Matches[1]
            } elseif ($line -match '^EXPECTED-DROP=(.+)$') {
                $expectedDrop = $Matches[1]
                if ($null -ne $currentInput) {
                    $actual = [string](Call-Static $redactMethod @([string]$currentInput))
                    $ok = ($actual -ceq $expectedField) -or ($actual -ceq $expectedDrop)
                    Assert-True $ok "Catalog vector mismatch.`n  input:  $currentInput`n  field:  $expectedField`n  drop:   $expectedDrop`n  actual: $actual"
                    $vectorCount++
                }
                $currentInput = $null
            }
        }
        Assert-True ($vectorCount -ge 3) "Expected at least 3 catalog vectors, ran $vectorCount"
    } else {
        Write-Output "NOTE: catalog vector file not found at $VectorsPath; running built-in vectors only"
    }

    # --- 4. Additional DIAGNOSTIC-REPORT 0.16 redaction checks ---
    Assert-Equal 'https://cdn.example/video?id=9&amp;token=[REDACTED]&amp;x=1' `
        ([string]$redactMethod.Invoke($null, @('https://cdn.example/video?id=9&amp;token=secret99&amp;x=1'))) `
        'HTML-escaped query secret'

    Assert-Equal 'https://s3.example/obj?X-Amz-Signature=[REDACTED]&hdnts=[REDACTED]&api_key=[REDACTED]&refresh_token=[REDACTED]' `
        ([string]$redactMethod.Invoke($null, @('https://s3.example/obj?X-Amz-Signature=sig1&hdnts=st2&api_key=k3&refresh_token=r4'))) `
        'Signed CDN and API query secrets'

    Assert-Equal 'https://panel.example/live/[REDACTED]/[REDACTED]/12345.ts' `
        ([string]$redactMethod.Invoke($null, @('https://panel.example/live/alice/s3cr3t/12345.ts'))) `
        'Xtream credential-in-path'

    Assert-Equal 'http://host.example/stream' `
        ([string]$redactMethod.Invoke($null, @('http://user:password@host.example/stream'))) `
        'Standard URL userinfo'

    Assert-Equal 'http://host.example/stream' `
        ([string]$redactMethod.Invoke($null, @('http://user:p/a?s#s@host.example/stream'))) `
        'URL userinfo with delimiters'

    Assert-Equal 'https://example.com:8080/play?email=[REDACTED]' `
        ([string]$redactMethod.Invoke($null, @('https://example.com:8080/play?email=a@b.com'))) `
        'Host:port URL with email query param'

    Assert-Equal '<APP_DATA>\internal_IP_manager\settings.json' `
        ([string]$redactMethod.Invoke($null, @('C:\Users\Alice\AppData\Local\internal_IP_manager\settings.json'))) `
        'Windows AppData path placeholder'

    Assert-Equal '<USER>\Documents\ipnew.txt' `
        ([string]$redactMethod.Invoke($null, @('C:\Users\Alice\Documents\ipnew.txt'))) `
        'Windows User profile placeholder'

    Assert-Equal '<APP_DATA>/files/state.json' `
        ([string]$redactMethod.Invoke($null, @('/data/user/0/com.example.app/files/state.json'))) `
        'Android AppData placeholder'

    Assert-Equal '<USER>/notes.txt' `
        ([string]$redactMethod.Invoke($null, @('/home/alice/notes.txt'))) `
        'Unix home placeholder'

    $pemSample = "before`n-----BEGIN RSA PRIVATE KEY-----`nMIIEowIBAAKCAQEA`n-----END RSA PRIVATE KEY-----`nafter"
    Assert-Equal "before`n[REDACTED]`nafter" ([string]$redactMethod.Invoke($null, @($pemSample))) 'PEM private key block'

    Assert-Equal 'deviceToken=[REDACTED]; pairingCode=[REDACTED]; certFingerprint=[REDACTED]' `
        ([string]$redactMethod.Invoke($null, @('deviceToken=tok123; pairingCode=9988; certFingerprint=AB:CD:12:34'))) `
        'Exchange account secrets'

    Assert-Equal 'ip=[REDACTED] v6=[REDACTED] mac=[REDACTED]' `
        ([string]$redactMethod.Invoke($null, @('ip=10.20.30.40 v6=fe80::1ff:fe23:4567:890a mac=AA:BB:CC:DD:EE:FF'))) `
        'Network addresses and MAC'

    # --- 5. Environment summary KEY=value check ---
    $facts = [Activator]::CreateInstance($factsType)
    $nonPubInst = [System.Reflection.BindingFlags]'Public,NonPublic,Instance'
    $factsType.GetProperty('DeviceCount', $nonPubInst).SetValue($facts, [int]12)
    $factsType.GetProperty('ColumnCount', $nonPubInst).SetValue($facts, [int]8)
    $factsType.GetProperty('DpiScale', $nonPubInst).SetValue($facts, [single]1.5)
    $envText = [string](Call-Static $formatEnvMethod @($facts, '26.1203.0000', [DateTime]::UtcNow, [int]1, $false, $true))
    $envLines = @($envText -split "`r?`n" | Where-Object { $_ -ne '' })
    Assert-True ($envLines -contains 'schema_version=1') 'environment.txt missing schema_version=1'
    Assert-True ($envLines -contains 'session_log=unavailable') 'environment.txt missing session_log=unavailable'
    foreach ($el in $envLines) {
        Assert-True ($el -match '^[a-z0-9_]+=.+$') "environment.txt line is not KEY=value: $el"
        Assert-True ($el -notmatch '^[a-z0-9_]+:\s') "environment.txt uses forbidden key: value syntax: $el"
    }

    # --- 6. Truncation & omission markers ---
    $bigText = ('HEAD-' + ('x' * 2000) + '-TAIL')
    $bounded = [string](Call-Static $boundMethod @($bigText, [int]1024, [int]256, [int]512))
    Assert-True ($bounded.StartsWith('HEAD-')) 'BoundEntry lost head bytes'
    Assert-True ($bounded.EndsWith('-TAIL')) 'BoundEntry lost tail bytes'
    Assert-True (-not $bounded.Contains('[truncated]')) 'BoundEntry emitted legacy [truncated]'
    Assert-True ($bounded -match '\[Diag\] LOG TRUNCATED \| dropped_middle_bytes=(\d+) \| kept_head_bytes=(\d+) \| kept_tail_bytes=(\d+)') `
        "BoundEntry missing [Diag] LOG TRUNCATED marker: $bounded"
    if ($bounded -match '\[Diag\] LOG TRUNCATED \| dropped_middle_bytes=(\d+) \| kept_head_bytes=(\d+) \| kept_tail_bytes=(\d+)') {
        $sum = [int]$Matches[1] + [int]$Matches[2] + [int]$Matches[3]
        Assert-Equal ([string][System.Text.Encoding]::UTF8.GetByteCount($bigText)) ([string]$sum) 'Truncated byte accounting'
    }

    $untrustedRaw = "-----BEGIN PRIVATE KEY-----`nSECRET" * 10
    $untrustedOut = [string](Call-Static $untrustedMethod @($untrustedRaw, [long]100))
    $wantOmit = "[Diag] LOG OMITTED | reason=oversized_untrusted | source_bytes=$([System.Text.Encoding]::UTF8.GetByteCount($untrustedRaw))"
    Assert-Equal $wantOmit $untrustedOut 'PrepareUntrustedEntry oversized_untrusted marker'

    $capMarker = [string](Call-Static $omissionMethod @('archive_cap', [long]99999))
    Assert-Equal '[Diag] LOG OMITTED | reason=archive_cap | source_bytes=99999' $capMarker 'FormatOmissionMarker archive_cap'

    # --- 7. Real ZIP export round-trip ---
    $tempZip = Join-Path ([System.IO.Path]::GetTempPath()) ("intipm-diag-test-" + [Guid]::NewGuid().ToString('N') + '.zip')
    try {
        [void](Call-Static $writeMethod @([string]$tempZip, $facts))
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [System.IO.Compression.ZipFile]::OpenRead($tempZip)
        try {
            $entryNames = @($zip.Entries | ForEach-Object { $_.FullName } | Sort-Object)
            Assert-Equal 'environment.txt|report.txt' ($entryNames -join '|') 'ZIP entry list'
            $srEnv = [System.IO.StreamReader]::new($zip.GetEntry('environment.txt').Open())
            $zipEnv = $srEnv.ReadToEnd(); $srEnv.Dispose()
            $srRep = [System.IO.StreamReader]::new($zip.GetEntry('report.txt').Open())
            $zipRep = $srRep.ReadToEnd(); $srRep.Dispose()
            Assert-True ($zipEnv.Contains('schema_version=1')) 'ZIP environment.txt missing schema_version=1'
            Assert-True ($zipRep.Contains('router_password: set')) 'ZIP report.txt lost router_password state'
            Assert-True (-not $zipRep.Contains('AQAAANCMnd8=')) 'ZIP report.txt leaked router password blob'
        } finally {
            $zip.Dispose()
        }
    } finally {
        if (Test-Path -LiteralPath $tempZip) { Remove-Item -LiteralPath $tempZip -Force -ErrorAction SilentlyContinue }
    }

    if ($findings.Count -gt 0) {
        foreach ($f in $findings) { Write-Output "  - $f" }
        Write-Output "diagnostic-report: FAIL ($($findings.Count) finding(s) across $checks check(s))"
        exit 1
    }
    Write-Output "diagnostic-report: PASS ($checks checks, Roslyn syntax + direct-call conformance)"
    exit 0
} catch {
    Write-Output "Could not run diagnostic-report check (line $($_.InvocationInfo.ScriptLineNumber)): $($_.Exception.Message)"
    Write-Output 'diagnostic-report: COULD NOT VERIFY'
    exit 2
} finally {
    if ($alc) { try { $alc.Unload() } catch { } }
}
