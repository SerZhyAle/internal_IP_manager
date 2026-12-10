Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Text.RegularExpressions

''' <summary>The counts and display facts the report needs from the window that asked for it.</summary>
Friend NotInheritable Class DiagnosticFacts
    Friend Property DeviceCount As Integer
    Friend Property ColumnCount As Integer
    Friend Property DpiScale As Single = 1.0F
End Class

''' <summary>
''' The user-initiated diagnostic export (DIAGNOSTIC-REPORT 0.16, Consumer): one local zip holding a count-only
''' environment summary (`environment.txt`, KEY=value) and a human-readable report (`report.txt`) of the program's
''' own settings state. Values the user typed (range, router address, login, password) appear only as set or unset;
''' the device list itself is never read, only counted. Every line is redacted by content - personal paths, URL
''' credentials, structured secret fields, addresses, MAC addresses, the Windows user and machine names - before it
''' is bounded with [Diag] markers and written. The program keeps no session log, so that family is stated as
''' unavailable. Nothing is sent anywhere: the user picks the file and the zip stays there.
''' </summary>
Friend Module DiagnosticReport

    Private Const SchemaVersion As Integer = 1
    Friend Const MaxEntryBytes As Integer = 64 * 1024
    Friend Const HeadEntryBytes As Integer = 16 * 1024
    Friend Const TailEntryBytes As Integer = 44 * 1024
    Friend Const MaxArchiveBytes As Integer = 256 * 1024
    Friend Const Redacted As String = "[REDACTED]"

    Private ReadOnly Utf8NoBom As New UTF8Encoding(False)
    Private ReadOnly RegexTimeout As TimeSpan = TimeSpan.FromMilliseconds(250)

    Private ReadOnly PemClosedPattern As New Regex(
        "-----BEGIN [A-Z0-9 ]*PRIVATE KEY-----[\s\S]*?-----END [A-Z0-9 ]*PRIVATE KEY-----",
        RegexOptions.Compiled Or RegexOptions.IgnoreCase, RegexTimeout)
    Private ReadOnly PemUnclosedPattern As New Regex(
        "-----BEGIN [A-Z0-9 ]*PRIVATE KEY-----[\s\S]*$",
        RegexOptions.Compiled Or RegexOptions.IgnoreCase, RegexTimeout)

    Private ReadOnly WinAppDataPattern As New Regex(
        "(?i)[A-Za-z]:(?:\\|/)Users(?:\\|/)[^\\/\r\n\s""'<>|]+(?:\\|/)AppData(?:\\|/)(?:Local|Roaming|LocalLow)(?=[\\/\s""'<>|;,)\]}]|$)",
        RegexOptions.Compiled, RegexTimeout)
    Private ReadOnly AndroidAppDataPattern As New Regex(
        "(?:/data/user/\d+/|/data/data/)[^/\r\n\s""'<>|]+(?=[/\s""'<>|;,)\]}]|$)",
        RegexOptions.Compiled, RegexTimeout)
    Private ReadOnly WinUserPathPattern As New Regex(
        "(?i)[A-Za-z]:(?:\\|/)Users(?:\\|/)[^\\/\r\n\s""'<>|]+(?=[\\/\s""'<>|;,)\]}]|$)",
        RegexOptions.Compiled, RegexTimeout)
    Private ReadOnly UnixHomePattern As New Regex(
        "(?:/home|/Users)/[^/\r\n\s""'<>|]+(?=[/\s""'<>|;,)\]}]|$)",
        RegexOptions.Compiled, RegexTimeout)

    Private ReadOnly UrlUserInfoSimplePattern As New Regex(
        "([a-z][a-z0-9+\-.]*://)([^/\s""'<>?#]+)@",
        RegexOptions.Compiled Or RegexOptions.IgnoreCase, RegexTimeout)
    Private ReadOnly UrlUserInfoComplexPattern As New Regex(
        "([a-z][a-z0-9+\-.]*://)([^/\s""'<>?#:]+:[^\s""'<>]*?)@",
        RegexOptions.Compiled Or RegexOptions.IgnoreCase, RegexTimeout)
    Private ReadOnly HostPortQueryLookahead As New Regex(
        "^[^:]+:\d+[/\?#].*=",
        RegexOptions.Compiled, RegexTimeout)
    Private ReadOnly CredentialPathPattern As New Regex(
        "(?i)(/(?:live|movie|series)/)([^/\s""'<>?#]+)/([^/\s""'<>?#]+)(/[^/\s""'<>?#]+)",
        RegexOptions.Compiled, RegexTimeout)
    Private ReadOnly JsonFieldPattern As New Regex(
        """([^""\\]+)""(\s*:\s*)(?:""(?:[^""\\]|\\.)*""|-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?|true|false)",
        RegexOptions.Compiled, RegexTimeout)
    Private ReadOnly SecretQueryPattern As New Regex(
        "(?i)([?&]|&amp;)(X-Amz-Signature|X-Amz-Credential|X-Amz-Security-Token|wmsAuthSign|hdnts|hdnea|Policy|Key-Pair-Id|api_?key|client_?secret|refresh_?token|access_?token|device_?token|pairing_?code|cert_?fingerprint|access_?pin|token|password|passwd|pass|pwd|auth|pin|secret|salt)(=)([^&#\s""'<>]+)",
        RegexOptions.Compiled, RegexTimeout)
    Private ReadOnly KeyValueSecretPattern As New Regex(
        "(?i)((?:^|(?<!&amp);|[\s,])(?:password|passwd|pwd|pass|pin|access_?pin|token|device_?token|refresh_?token|access_?token|pairing_?code|cert_?fingerprint|secret|client_?secret|api_?key|auth|salt|private_?key|exchange_?login|exchange_?server)\s*=\s*)([^;\r\n""'<>]+)",
        RegexOptions.Compiled, RegexTimeout)
    Private ReadOnly AuthHeaderPattern As New Regex(
        "(?i)(\bAuthorization\s*:\s*)(?:Bearer|Basic|Digest|Token)?\s*[^\r\n;,]+",
        RegexOptions.Compiled, RegexTimeout)
    Private ReadOnly BearerBasicPattern As New Regex(
        "(?i)\b(Bearer|Basic)\s+[A-Za-z0-9._\-+/=]{8,}",
        RegexOptions.Compiled, RegexTimeout)

    Private ReadOnly Ipv4Pattern As New Regex("\b\d{1,3}(?:\.\d{1,3}){3}\b", RegexOptions.Compiled, RegexTimeout)
    ' Three or more colon groups, so a clock time (two colons) is never mistaken for an address.
    Private ReadOnly Ipv6Pattern As New Regex("\b(?:[0-9a-f]{0,4}:){3,7}[0-9a-f]{0,4}\b|\b[0-9a-f]{1,4}::[0-9a-f:]*",
                                              RegexOptions.Compiled Or RegexOptions.IgnoreCase, RegexTimeout)
    Private ReadOnly MacPattern As New Regex("\b[0-9a-f]{2}([-:])[0-9a-f]{2}(?:\1[0-9a-f]{2}){4}\b",
                                             RegexOptions.Compiled Or RegexOptions.IgnoreCase, RegexTimeout)
    Private ReadOnly EmailPattern As New Regex("[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled, RegexTimeout)

    Private ReadOnly SecretKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        "password", "passwd", "pwd", "pass", "pin", "accesspin",
        "token", "devicetoken", "refreshtoken", "accesstoken",
        "pairingcode", "certfingerprint", "secret", "clientsecret",
        "apikey", "auth", "authorization", "salt", "privatekey",
        "exchangelogin", "exchangeserver",
        "xamzsignature", "xamzcredential", "xamzsecuritytoken",
        "wmsauthsign", "hdnts", "hdnea", "keypairid", "policy"
    }

    ''' <summary>The suggested file name: product, then the local creation time.</summary>
    Friend Function DefaultFileName(now As DateTime) As String
        Return $"internal_IP_manager-logs-{now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.zip"
    End Function

    ''' <summary>Writes the zip to the path the user chose. IO failures reach the caller, which tells the user.</summary>
    Friend Sub Write(path As String, facts As DiagnosticFacts)
        Dim environmentText = Redact(EnvironmentSummary(facts))
        Dim reportText = Redact(SettingsReport())
        Dim remainingBudget = MaxArchiveBytes
        Using stream = File.Create(path), zip As New ZipArchive(stream, ZipArchiveMode.Create)
            AddEntry(zip, "environment.txt", environmentText, remainingBudget)
            AddEntry(zip, "report.txt", reportText, remainingBudget)
        End Using
    End Sub

    Private Function EnvironmentSummary(facts As DiagnosticFacts) As String
        Return FormatEnvironment(facts, AboutPage.RunningVersion(), DateTime.UtcNow,
                                 Screen.AllScreens.Length, Theme.HighContrast, Theme.IsDark)
    End Function

    Friend Function FormatEnvironment(facts As DiagnosticFacts, version As String, generatedUtc As DateTime,
                                      screens As Integer, highContrast As Boolean, darkTheme As Boolean) As String
        Dim sb As New StringBuilder()
        EnvLine(sb, "schema_version", SchemaVersion.ToString(CultureInfo.InvariantCulture))
        EnvLine(sb, "app", "internal_IP_manager")
        EnvLine(sb, "version", version)
        EnvLine(sb, "generated_utc", generatedUtc.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture))
        EnvLine(sb, "os", RuntimeInformation.OSDescription)
        EnvLine(sb, "arch", RuntimeInformation.ProcessArchitecture.ToString())
        EnvLine(sb, "runtime", Environment.Version.ToString())
        EnvLine(sb, "locale", CultureInfo.CurrentUICulture.Name)
        EnvLine(sb, "dpi_scale", facts.DpiScale.ToString("0.00", CultureInfo.InvariantCulture))
        EnvLine(sb, "screens", screens.ToString(CultureInfo.InvariantCulture))
        EnvLine(sb, "high_contrast", If(highContrast, "yes", "no"))
        EnvLine(sb, "dark_theme_active", If(darkTheme, "yes", "no"))
        EnvLine(sb, "device_count", facts.DeviceCount.ToString(CultureInfo.InvariantCulture))
        EnvLine(sb, "column_count", facts.ColumnCount.ToString(CultureInfo.InvariantCulture))
        EnvLine(sb, "session_log", "unavailable")
        Return sb.ToString()
    End Function

    Private Function SettingsReport() As String
        Dim s = AppSettings.Instance
        Dim sb As New StringBuilder()
        sb.AppendLine("# Settings (typed values are shown only as set or unset)")
        Line(sb, "ip_range", SetState(s.IpRange))
        Line(sb, "router_address", SetState(s.RouterHost))
        Line(sb, "router_login", SetState(s.RouterUser))
        Line(sb, "router_password", SetState(s.RouterPasswordProtected))
        Line(sb, "theme", s.ThemeName)
        Line(sb, "language", s.LanguageCode)
        Line(sb, "input_profile", s.InputProfileName)
        Line(sb, "interface_size", s.InterfaceSizeName)
        Line(sb, "text_size", s.TextSizeName)
        Line(sb, "last_settings_page", s.LastSettingsPage)
        sb.AppendLine()
        sb.AppendLine("# Settings page switches (milliseconds, activation to the first idle after paint)")
        Dim samples = UiTiming.Snapshot()
        AppendTimingSummary(sb, "first_visit", samples.Where(Function(x) x.FirstVisit).Select(Function(x) x.Milliseconds).ToList())
        AppendTimingSummary(sb, "warm", samples.Where(Function(x) Not x.FirstVisit).Select(Function(x) x.Milliseconds).ToList())
        For Each sample In samples
            sb.AppendLine($"switch: {sample.PageId} {If(sample.FirstVisit, "first", "warm")} {sample.Milliseconds.ToString("0.0", CultureInfo.InvariantCulture)}")
        Next
        Return sb.ToString()
    End Function

    Private Sub AppendTimingSummary(sb As StringBuilder, kind As String, values As List(Of Double))
        If values.Count = 0 Then
            Line(sb, kind, "no samples")
            Return
        End If
        values.Sort()
        Dim p95 = values(Math.Min(values.Count - 1, CInt(Math.Ceiling(values.Count * 0.95)) - 1))
        Line(sb, kind, $"samples {values.Count}, p95 {p95.ToString("0.0", CultureInfo.InvariantCulture)}, max {values(values.Count - 1).ToString("0.0", CultureInfo.InvariantCulture)}")
    End Sub

    Private Function SetState(value As String) As String
        Return If(String.IsNullOrEmpty(value), "unset", "set")
    End Function

    Private Sub EnvLine(sb As StringBuilder, key As String, value As String)
        sb.Append(key).Append("="c).AppendLine(value)
    End Sub

    Private Sub Line(sb As StringBuilder, key As String, value As String)
        sb.Append(key).Append(": ").AppendLine(value)
    End Sub

    ''' <summary>Redaction by content, applied to every text before truncation.</summary>
    Friend Function Redact(text As String) As String
        If String.IsNullOrEmpty(text) Then Return ""
        Dim prepared As String
        Try
            prepared = PemClosedPattern.Replace(text, Redacted)
            prepared = PemUnclosedPattern.Replace(prepared, Redacted)
        Catch ex As RegexMatchTimeoutException
            Dim bytes = Utf8NoBom.GetByteCount(text)
            Return $"[Diag] PATH REDACTION TIMEOUT | dropped_line_bytes={bytes.ToString(CultureInfo.InvariantCulture)}"
        End Try

        Dim sb As New StringBuilder(prepared.Length)
        Dim pos = 0
        While pos < prepared.Length
            Dim lf = prepared.IndexOf(ControlChars.Lf, pos)
            If lf < 0 Then
                sb.Append(RedactLineSafe(prepared.Substring(pos)))
                Exit While
            End If
            Dim hasCr = (lf > pos AndAlso prepared(lf - 1) = ControlChars.Cr)
            Dim lineEnd = If(hasCr, lf - 1, lf)
            Dim rawLine = prepared.Substring(pos, lineEnd - pos)
            sb.Append(RedactLineSafe(rawLine))
            If hasCr Then sb.Append(ControlChars.Cr)
            sb.Append(ControlChars.Lf)
            pos = lf + 1
        End While
        Return sb.ToString()
    End Function

    Private Function RedactLineSafe(line As String) As String
        If String.IsNullOrEmpty(line) Then Return line
        Try
            Return RedactLine(line)
        Catch ex As RegexMatchTimeoutException
            Dim bytes = Utf8NoBom.GetByteCount(line)
            Return $"[Diag] PATH REDACTION TIMEOUT | dropped_line_bytes={bytes.ToString(CultureInfo.InvariantCulture)}"
        End Try
    End Function

    Private Function RedactLine(line As String) As String
        Dim result = ReplaceRuntimePersonalPaths(line)
        result = WinAppDataPattern.Replace(result, "<APP_DATA>")
        result = AndroidAppDataPattern.Replace(result, "<APP_DATA>")
        result = WinUserPathPattern.Replace(result, "<USER>")
        result = UnixHomePattern.Replace(result, "<USER>")

        result = UrlUserInfoSimplePattern.Replace(result, "$1")
        result = UrlUserInfoComplexPattern.Replace(result, AddressOf ReplaceComplexUserInfo)
        result = CredentialPathPattern.Replace(result, "$1[REDACTED]/[REDACTED]$4")

        result = JsonFieldPattern.Replace(result, AddressOf ReplaceJsonField)
        result = SecretQueryPattern.Replace(result, "$1$2$3[REDACTED]")
        result = KeyValueSecretPattern.Replace(result, "$1[REDACTED]")
        result = AuthHeaderPattern.Replace(result, "$1[REDACTED]")
        result = BearerBasicPattern.Replace(result, "$1 [REDACTED]")

        result = MacPattern.Replace(result, Redacted)
        result = Ipv6Pattern.Replace(result, Redacted)
        result = Ipv4Pattern.Replace(result, Redacted)
        result = EmailPattern.Replace(result, Redacted)
        For Each identity In {Environment.UserName, Environment.MachineName}
            If Not String.IsNullOrEmpty(identity) AndAlso identity.Length >= 2 Then
                result = Regex.Replace(result, Regex.Escape(identity), Redacted, RegexOptions.IgnoreCase, RegexTimeout)
            End If
        Next
        Return result
    End Function

    Private Function ReplaceRuntimePersonalPaths(line As String) As String
        Dim candidates = New List(Of (Path As String, Token As String)) From {
            (Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "<APP_DATA>"),
            (Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "<APP_DATA>"),
            (Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "<USER>")
        }
        Dim result = line
        For Each item In candidates.Where(Function(c) Not String.IsNullOrEmpty(c.Path) AndAlso c.Path.Length >= 4).
                                    OrderByDescending(Function(c) c.Path.Length)
            result = Regex.Replace(result, Regex.Escape(item.Path), item.Token, RegexOptions.IgnoreCase, RegexTimeout)
            Dim slashForm = item.Path.Replace("\"c, "/"c)
            If slashForm <> item.Path Then
                result = Regex.Replace(result, Regex.Escape(slashForm), item.Token, RegexOptions.IgnoreCase, RegexTimeout)
            End If
        Next
        Return result
    End Function

    Private Function ReplaceComplexUserInfo(m As Match) As String
        If HostPortQueryLookahead.IsMatch(m.Groups(2).Value) Then Return m.Value
        Return m.Groups(1).Value
    End Function

    Private Function ReplaceJsonField(m As Match) As String
        Dim key = m.Groups(1).Value
        If Not IsSecretKey(key) Then Return m.Value
        Return $"""{key}""{m.Groups(2).Value}""{Redacted}"""
    End Function

    Private Function IsSecretKey(key As String) As Boolean
        Dim normalized = key.Replace("_", "").Replace("-", "")
        Return SecretKeys.Contains(normalized)
    End Function

    Friend Function FormatOmissionMarker(reason As String, sourceBytes As Long) As String
        Dim safeReason = If(String.IsNullOrWhiteSpace(reason), "unknown", reason.Trim())
        Return $"[Diag] LOG OMITTED | reason={safeReason} | source_bytes={sourceBytes.ToString(CultureInfo.InvariantCulture)}"
    End Function

    Friend Function BoundEntry(text As String,
                               Optional maxBytes As Integer = MaxEntryBytes,
                               Optional headBytes As Integer = HeadEntryBytes,
                               Optional tailBytes As Integer = TailEntryBytes) As String
        If String.IsNullOrEmpty(text) Then Return ""
        Dim raw = Utf8NoBom.GetBytes(text)
        If raw.Length <= maxBytes Then Return text

        Dim headLen = Math.Min(Math.Max(headBytes, 0), raw.Length)
        While headLen > 0 AndAlso headLen < raw.Length AndAlso (raw(headLen) And &HC0) = &H80
            headLen -= 1
        End While

        Dim maxTail = raw.Length - headLen
        Dim tailLen = Math.Min(Math.Max(tailBytes, 0), maxTail)
        Dim tailStart = raw.Length - tailLen
        While tailStart < raw.Length AndAlso (raw(tailStart) And &HC0) = &H80
            tailStart += 1
        End While
        tailLen = raw.Length - tailStart

        Dim dropped = raw.Length - headLen - tailLen
        Dim marker = $"[Diag] LOG TRUNCATED | dropped_middle_bytes={dropped.ToString(CultureInfo.InvariantCulture)} | kept_head_bytes={headLen.ToString(CultureInfo.InvariantCulture)} | kept_tail_bytes={tailLen.ToString(CultureInfo.InvariantCulture)}"
        Dim tailText = If(tailLen > 0, Utf8NoBom.GetString(raw, tailStart, tailLen), "")
        If headLen = 0 Then
            Return If(tailText.Length > 0, marker & Environment.NewLine & tailText, marker)
        End If
        Dim headText = Utf8NoBom.GetString(raw, 0, headLen)
        Return headText & Environment.NewLine & marker & Environment.NewLine & tailText
    End Function

    Friend Function PrepareUntrustedEntry(rawText As String, maxUntrustedBytes As Long) As String
        If rawText Is Nothing Then Return ""
        Dim byteCount = Utf8NoBom.GetByteCount(rawText)
        If byteCount > maxUntrustedBytes Then
            Return FormatOmissionMarker("oversized_untrusted", byteCount)
        End If
        Return BoundEntry(Redact(rawText))
    End Function

    Private Sub AddEntry(zip As ZipArchive, name As String, text As String, ByRef remainingBudget As Integer)
        Dim sourceBytes = Utf8NoBom.GetByteCount(If(text, ""))
        Dim body = BoundEntry(text)
        Dim bodyBytes = Utf8NoBom.GetByteCount(body)
        If bodyBytes > remainingBudget Then
            body = FormatOmissionMarker("archive_cap", sourceBytes)
            bodyBytes = Utf8NoBom.GetByteCount(body)
        End If
        remainingBudget = Math.Max(0, remainingBudget - bodyBytes)
        Using writer As New StreamWriter(zip.CreateEntry(name).Open(), Utf8NoBom)
            writer.Write(body)
        End Using
    End Sub

End Module
