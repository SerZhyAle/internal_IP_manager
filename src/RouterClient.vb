Imports System.Net
Imports System.Net.Http
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json

''' <summary>
''' Minimal client for the TP-Link "stok" web admin (Archer AX/BE family, e.g. BE550 / BE9300).
''' Reproduces the browser handshake: RSA-encrypted password, AES-CBC encrypted body, RSA
''' signature, session token (stok) + sysauth cookie. There is no official local API; this
''' mirrors the web UI requests. All crypto uses System.Security.Cryptography (no external runtime).
''' </summary>
Friend NotInheritable Class RouterClient
    Implements IDisposable

    Private Const LoginPath As String = "/cgi-bin/luci/;stok=/login"

    Private ReadOnly _baseUrl As String
    Private ReadOnly _user As String
    Private ReadOnly _password As String
    Private ReadOnly _handler As HttpClientHandler
    Private ReadOnly _http As HttpClient

    Private _stok As String = ""
    Private _seq As Integer
    Private _aesKey As String = ""
    Private _aesIv As String = ""
    Private _signN As String = ""
    Private _signE As String = ""

    Public Sub New(host As String, user As String, password As String)
        Dim h = If(host, "").Trim()
        If h = "" Then h = "192.168.1.1"
        If Not h.StartsWith("http", StringComparison.OrdinalIgnoreCase) Then h = "http://" & h
        _baseUrl = h.TrimEnd("/"c)
        _user = If(user, "").Trim()
        _password = If(password, "")

        _handler = New HttpClientHandler With {
            .UseCookies = True,
            .CookieContainer = New CookieContainer(),
            .AllowAutoRedirect = False
        }
        _http = New HttpClient(_handler) With {.Timeout = TimeSpan.FromSeconds(15)}
        _http.DefaultRequestHeaders.Referrer = New Uri(_baseUrl & "/")
    End Sub

    Public ReadOnly Property IsLoggedIn As Boolean
        Get
            Return Not String.IsNullOrEmpty(_stok)
        End Get
    End Property

    ' ── Crypto primitives ──────────────────────────────────────────────────────

    Private Shared Function Sha256Hex(s As String) As String
        Using alg = System.Security.Cryptography.SHA256.Create()
            Dim digest = alg.ComputeHash(Encoding.UTF8.GetBytes(s))
            Dim sb As New StringBuilder(digest.Length * 2)
            For Each b In digest
                sb.Append(b.ToString("x2"))
            Next
            Return sb.ToString()
        End Using
    End Function

    ''' <summary>Credential hash over (username + password): SHA-256 or MD5 per firmware feature.</summary>
    Private Shared Function CredentialHash(s As String) As String
        Dim bytes = Encoding.UTF8.GetBytes(s)
        Dim digest As Byte()
        If UseSha256Hash Then
            Using alg = System.Security.Cryptography.SHA256.Create()
                digest = alg.ComputeHash(bytes)
            End Using
        Else
            Using alg = System.Security.Cryptography.MD5.Create()
                digest = alg.ComputeHash(bytes)
            End Using
        End If
        Dim sb As New StringBuilder(digest.Length * 2)
        For Each b In digest
            sb.Append(b.ToString("x2"))
        Next
        Return sb.ToString()
    End Function

    Private Shared Function HexToBytes(hex As String) As Byte()
        Dim clean = hex.Trim()
        If (clean.Length And 1) = 1 Then clean = "0" & clean
        Dim result(clean.Length \ 2 - 1) As Byte
        For i = 0 To result.Length - 1
            result(i) = Convert.ToByte(clean.Substring(i * 2, 2), 16)
        Next
        Return result
    End Function

    ' Encryption variants, confirmed live against the Archer BE550 (Dec 2025 firmware):
    '  - the signature is RSA-OAEP(SHA-1)  (web UI: this.rsa.encrypt(c) -> OAEP)
    '  - the password is RSA-PKCS#1 v1.5   (web UI: Oe.encrypt(pwd, n, e) -> legacy, no OAEP flag)
    '  - the credential hash is SHA-256 of "admin" + password
    Private Const UseSha256Hash As Boolean = True

    ' The local-admin credential hash is md5/sha256 of the literal "admin" + password (not the
    ' configurable username, which is only sent as a separate field for super-admin logins).
    Private Const HashUser As String = "admin"

    ' The web UI chunks the RSA signature into fixed-size character blocks before encrypting.
    Private Const SignatureChunkChars As Integer = 53

    ''' <summary>
    ''' RSA encrypt <paramref name="data"/> in <paramref name="chunkChars"/>-character blocks,
    ''' each block zero-padded to the modulus width; hex output. Mirrors the web UI encryptor.
    ''' </summary>
    Private Shared Function RsaEncrypt(modulusHex As String, exponentHex As String, data As String, chunkChars As Integer, useOaep As Boolean) As String
        Using rsaAlg = RSA.Create()
            rsaAlg.ImportParameters(New RSAParameters With {
                .Modulus = HexToBytes(modulusHex),
                .Exponent = HexToBytes(exponentHex)
            })
            Dim padding = If(useOaep, RSAEncryptionPadding.OaepSHA1, RSAEncryptionPadding.Pkcs1)
            Dim sb As New StringBuilder()
            Dim offset = 0
            While offset < data.Length
                Dim len = Math.Min(chunkChars, data.Length - offset)
                Dim block = Encoding.UTF8.GetBytes(data.Substring(offset, len))
                Dim enc = rsaAlg.Encrypt(block, padding)
                Dim hex As New StringBuilder(enc.Length * 2)
                For Each b In enc
                    hex.Append(b.ToString("x2"))
                Next
                sb.Append(hex.ToString().PadLeft(modulusHex.Length, "0"c))
                offset += len
            End While
            Return sb.ToString()
        End Using
    End Function

    Private Shared Function AesEncrypt(key As String, iv As String, plaintext As String) As String
        Using aesAlg = Aes.Create()
            aesAlg.Mode = CipherMode.CBC
            aesAlg.Padding = PaddingMode.PKCS7
            aesAlg.Key = Encoding.ASCII.GetBytes(key)
            aesAlg.IV = Encoding.ASCII.GetBytes(iv)
            Using enc = aesAlg.CreateEncryptor()
                Dim data = Encoding.UTF8.GetBytes(plaintext)
                Dim cipher = enc.TransformFinalBlock(data, 0, data.Length)
                Return Convert.ToBase64String(cipher)
            End Using
        End Using
    End Function

    Private Shared Function AesDecrypt(key As String, iv As String, b64 As String) As String
        Using aesAlg = Aes.Create()
            aesAlg.Mode = CipherMode.CBC
            aesAlg.Padding = PaddingMode.PKCS7
            aesAlg.Key = Encoding.ASCII.GetBytes(key)
            aesAlg.IV = Encoding.ASCII.GetBytes(iv)
            Using dec = aesAlg.CreateDecryptor()
                Dim cipher = Convert.FromBase64String(b64)
                Dim data = dec.TransformFinalBlock(cipher, 0, cipher.Length)
                Return Encoding.UTF8.GetString(data)
            End Using
        End Using
    End Function

    ''' <summary>Signs <paramref name="data"/> in 53-char chunks with HMAC-SHA256 keyed by "key=..&iv=..".</summary>
    Private Function HmacSign(data As String) As String
        Dim keyBytes = Encoding.UTF8.GetBytes($"k={_aesKey}&i={_aesIv}")
        Using hmac As New HMACSHA256(keyBytes)
            Dim sb As New StringBuilder()
            Dim offset = 0
            While offset < data.Length
                Dim len = Math.Min(SignatureChunkChars, data.Length - offset)
                Dim block = hmac.ComputeHash(Encoding.UTF8.GetBytes(data.Substring(offset, len)))
                For Each b In block
                    sb.Append(b.ToString("x2"))
                Next
                offset += len
            End While
            Return sb.ToString()
        End Using
    End Function

    Private Shared Function GenDigits(count As Integer) As String
        Dim buf(count - 1) As Byte
        Using rng = RandomNumberGenerator.Create()
            rng.GetBytes(buf)
        End Using
        Dim sb As New StringBuilder(count)
        For Each b In buf
            sb.Append((b Mod 10).ToString())
        Next
        Return sb.ToString()
    End Function

    ' ── Login handshake ─────────────────────────────────────────────────────────

    Public Async Function LoginAsync() As Task
        ' (1) RSA key for the password
        Dim keysJson = Await PostFormAsync(LoginPath & "?form=keys", New Dictionary(Of String, String) From {{"operation", "read"}})
        Dim pwdN As String = "", pwdE As String = ""
        Using doc = JsonDocument.Parse(keysJson)
            Dim arr = doc.RootElement.GetProperty("data").GetProperty("password")
            pwdN = arr(0).GetString()
            pwdE = arr(1).GetString()
        End Using

        ' (2) seq + RSA key for the signature
        Dim authJson = Await PostFormAsync(LoginPath & "?form=auth", New Dictionary(Of String, String) From {{"operation", "read"}})
        Using doc = JsonDocument.Parse(authJson)
            Dim d = doc.RootElement.GetProperty("data")
            _seq = d.GetProperty("seq").GetInt32()
            Dim arr = d.GetProperty("key")
            _signN = arr(0).GetString()
            _signE = arr(1).GetString()
        End Using

        ' (3) build the encrypted login payload
        _aesKey = GenDigits(16)
        _aesIv = GenDigits(16)
        ' Password: PKCS#1 v1.5 (legacy path). Signature: OAEP(SHA-1). Two different paddings.
        Dim cryptedPwd = RsaEncrypt(pwdN, pwdE, _password, 200, useOaep:=False)
        ' confirm=true force-logs-in past the router's single concurrent admin-session limit.
        Dim plain = $"operation=login&password={cryptedPwd}&confirm=true"
        Dim data = AesEncrypt(_aesKey, _aesIv, plain)
        Dim hash = CredentialHash(HashUser & _password)
        ' Signature AES-key field names are the short forms k=/i= (per the web UI encryptor).
        Dim signStr = $"k={_aesKey}&i={_aesIv}&h={hash}&s={_seq + data.Length}"
        Dim sign = RsaEncrypt(_signN, _signE, signStr, SignatureChunkChars, useOaep:=True)

        ' (4) login → stok. The response 'data' is AES-encrypted with the session key.
        Dim loginJson = Await PostFormAsync(LoginPath & "?form=login",
            New Dictionary(Of String, String) From {{"sign", sign}, {"data", data}})
        Dim decoded As String = DecodeResponse(loginJson)
        Using doc = JsonDocument.Parse(decoded)
            Dim root = doc.RootElement
            Dim stokElem As JsonElement
            If root.TryGetProperty("stok", stokElem) Then
                _stok = stokElem.GetString()
            Else
                Dim dataElem As JsonElement
                If root.TryGetProperty("data", dataElem) AndAlso dataElem.ValueKind = JsonValueKind.Object _
                   AndAlso dataElem.TryGetProperty("stok", stokElem) Then
                    _stok = stokElem.GetString()
                End If
            End If
        End Using
        If String.IsNullOrEmpty(_stok) Then
            Throw New InvalidOperationException(LoginErrorMessage(decoded))
        End If
    End Function

    ''' <summary>Builds a user-facing message from a failed login response (wrong password / lockout).</summary>
    Private Shared Function LoginErrorMessage(decoded As String) As String
        Try
            Using doc = JsonDocument.Parse(decoded)
                Dim root = doc.RootElement
                Dim code As JsonElement, dataElem As JsonElement
                Dim msg = "Router login failed"
                If root.TryGetProperty("errorcode", code) AndAlso code.ValueKind = JsonValueKind.String Then
                    msg &= $": {code.GetString()}"
                End If
                If root.TryGetProperty("data", dataElem) AndAlso dataElem.ValueKind = JsonValueKind.Object Then
                    Dim remain As JsonElement, attempts As JsonElement
                    If dataElem.TryGetProperty("remainTime", remain) Then
                        msg &= $". The router is locked after too many attempts — wait {remain} and retry"
                    ElseIf dataElem.TryGetProperty("attemptsAllowed", attempts) Then
                        msg &= ". Check the admin password"
                    End If
                End If
                Return msg & "."
            End Using
        Catch
            Return "Router login failed (check host / admin password)."
        End Try
    End Function

    ''' <summary>If the JSON envelope wraps an AES-encrypted string in 'data', decrypts it; else passes through.</summary>
    Private Function DecodeResponse(json As String) As String
        Using doc = JsonDocument.Parse(json)
            Dim d As JsonElement
            If doc.RootElement.TryGetProperty("data", d) AndAlso d.ValueKind = JsonValueKind.String Then
                Return AesDecrypt(_aesKey, _aesIv, d.GetString())
            End If
        End Using
        Return json
    End Function

    ''' <summary>Sends an authenticated, AES-encrypted request and returns the decrypted JSON text.</summary>
    Private Async Function RequestAsync(pathWithQuery As String, innerBody As String) As Task(Of String)
        If Not IsLoggedIn Then Throw New InvalidOperationException("RouterClient is not logged in.")
        Dim data = AesEncrypt(_aesKey, _aesIv, innerBody)
        ' REPLACE_HASH: authenticated requests hash the encrypted payload, not the credentials.
        Dim hash = Sha256Hex(data)
        Dim signStr = $"h={hash}&s={_seq + data.Length}"
        ' Authenticated (non-login) requests sign with HMAC-SHA256 keyed by the AES key/iv,
        ' chunked like the login signature (the web UI uses RSA only for the login step).
        Dim sign = HmacSign(signStr)

        Dim url = $"/cgi-bin/luci/;stok={_stok}/{pathWithQuery}"
        Dim respText = Await PostFormAsync(url,
            New Dictionary(Of String, String) From {{"sign", sign}, {"data", data}})

        Using doc = JsonDocument.Parse(respText)
            Dim d As JsonElement
            If doc.RootElement.TryGetProperty("data", d) AndAlso d.ValueKind = JsonValueKind.String Then
                Return AesDecrypt(_aesKey, _aesIv, d.GetString())
            End If
            Return respText
        End Using
    End Function

    ' ── DHCP read / write ───────────────────────────────────────────────────────

    Friend Structure DhcpLease
        Public ReadOnly Mac As String
        Public ReadOnly Ip As String
        Public ReadOnly Name As String
        Public ReadOnly LeaseTime As String
        Public Sub New(mac As String, ip As String, name As String, leaseTime As String)
            Me.Mac = NormalizeMac(mac)
            Me.Ip = If(ip, "").Trim()
            Me.Name = If(name, "").Trim()
            Me.LeaseTime = If(leaseTime, "").Trim()
        End Sub
    End Structure

    Friend Structure DhcpReservation
        Public ReadOnly Mac As String
        Public ReadOnly Ip As String
        Public ReadOnly Comment As String
        Public ReadOnly Enabled As Boolean
        Public Sub New(mac As String, ip As String, comment As String, enabled As Boolean)
            Me.Mac = NormalizeMac(mac)
            Me.Ip = If(ip, "").Trim()
            Me.Comment = If(comment, "").Trim()
            Me.Enabled = enabled
        End Sub
    End Structure

    ''' <summary>Normalises a MAC to upper-case colon form (matches Form1.MacToSortKey conventions).</summary>
    Friend Shared Function NormalizeMac(mac As String) As String
        If String.IsNullOrWhiteSpace(mac) Then Return ""
        Dim hex = mac.Trim().Replace(":", "").Replace("-", "").ToUpperInvariant()
        If hex.Length <> 12 Then Return mac.Trim().ToUpperInvariant()
        Dim parts As New List(Of String)
        For i = 0 To 10 Step 2
            parts.Add(hex.Substring(i, 2))
        Next
        Return String.Join(":", parts)
    End Function

    Public Async Function GetLeasesAsync() As Task(Of List(Of DhcpLease))
        Dim json = Await RequestAsync("admin/dhcps?form=client", "operation=load")
        Dim result As New List(Of DhcpLease)
        Using doc = JsonDocument.Parse(json)
            For Each item In EnumerateItems(doc.RootElement)
                result.Add(New DhcpLease(
                    GetStr(item, "macaddr", "mac"),
                    GetStr(item, "ipaddr", "ip"),
                    GetStr(item, "name", "hostname"),
                    GetStr(item, "leasetime", "lease_time", "expires")))
            Next
        End Using
        Return result
    End Function

    Public Async Function GetReservationsAsync() As Task(Of List(Of DhcpReservation))
        Dim json = Await RequestAsync("admin/dhcps?form=reservation", "operation=load")
        Dim result As New List(Of DhcpReservation)
        Using doc = JsonDocument.Parse(json)
            For Each item In EnumerateItems(doc.RootElement)
                Dim enabledStr = GetStr(item, "enable", "enabled", "state")
                result.Add(New DhcpReservation(
                    GetStr(item, "mac", "macaddr"),
                    GetStr(item, "ip", "ipaddr"),
                    GetStr(item, "comment", "name", "note"),
                    enabledStr.Equals("on", StringComparison.OrdinalIgnoreCase) OrElse enabledStr.Equals("true", StringComparison.OrdinalIgnoreCase)))
            Next
        End Using
        Return result
    End Function

    ''' <summary>
    ''' Creates (insert) or, for an existing MAC, updates a single DHCP reservation. Write path
    ''' only — no delete. The router's table API uses operation=insert/update with the item as a
    ''' JSON object; MACs are dash-separated. Verified live (insert) against the BE550.
    ''' </summary>
    Public Async Function SetReservationAsync(mac As String, ip As String, comment As String) As Task(Of Boolean)
        Dim normMac = NormalizeMac(mac)
        Dim dashMac = normMac.Replace(":"c, "-"c)
        Dim cleanIp = If(ip, "").Trim()
        Dim cleanComment = If(comment, "").Trim()
        Dim existing = Await GetReservationsAsync()
        Dim match = existing.FirstOrDefault(Function(r) String.Equals(r.Mac, normMac, StringComparison.OrdinalIgnoreCase))

        Dim newItem = ReservationJson(dashMac, cleanIp, cleanComment)
        Dim body As String
        If String.IsNullOrEmpty(match.Mac) Then
            body = $"operation=insert&new={Uri.EscapeDataString(newItem)}&index=0"
        Else
            Dim oldItem = ReservationJson(dashMac, match.Ip, match.Comment)
            body = $"operation=update&new={Uri.EscapeDataString(newItem)}&old={Uri.EscapeDataString(oldItem)}"
        End If

        Dim json = Await RequestAsync("admin/dhcps?form=reservation", body)
        Using doc = JsonDocument.Parse(json)
            Dim ok As JsonElement
            If doc.RootElement.TryGetProperty("success", ok) AndAlso ok.ValueKind = JsonValueKind.False Then Return False
        End Using
        Return True
    End Function

    ''' <summary>Yields the item objects of the first array found under "data" (or any array property).</summary>
    Private Shared Iterator Function EnumerateItems(root As JsonElement) As IEnumerable(Of JsonElement)
        Dim arr As JsonElement = Nothing
        Dim found As Boolean = False
        Dim d As JsonElement
        If root.TryGetProperty("data", d) AndAlso d.ValueKind = JsonValueKind.Array Then
            arr = d : found = True
        ElseIf root.ValueKind = JsonValueKind.Array Then
            arr = root : found = True
        ElseIf root.ValueKind = JsonValueKind.Object Then
            For Each p In root.EnumerateObject()
                If p.Value.ValueKind = JsonValueKind.Array Then
                    arr = p.Value : found = True : Exit For
                End If
            Next
        End If
        If found Then
            For Each item In arr.EnumerateArray()
                Yield item
            Next
        End If
    End Function

    Private Shared Function ReservationJson(mac As String, ip As String, comment As String) As String
        Dim item As New Dictionary(Of String, String) From {
            {"mac", mac}, {"ip", ip}, {"comment", comment}, {"enable", "on"}}
        Return JsonSerializer.Serialize(item)
    End Function

    Private Shared Function GetStr(el As JsonElement, ParamArray names() As String) As String
        For Each n In names
            Dim v As JsonElement
            If el.TryGetProperty(n, v) Then
                Return If(v.ValueKind = JsonValueKind.String, v.GetString(), v.ToString())
            End If
        Next
        Return ""
    End Function

    Private Const MaxResponseBytes As Long = 2 * 1024 * 1024

    Private Async Function PostFormAsync(path As String, fields As Dictionary(Of String, String)) As Task(Of String)
        Using content As New FormUrlEncodedContent(fields)
            Using resp = Await _http.PostAsync(_baseUrl & path, content)
                Dim contentLength = resp.Content.Headers.ContentLength
                If contentLength.HasValue AndAlso contentLength.Value > MaxResponseBytes Then
                    Throw New IO.InvalidDataException($"Router response Content-Length ({contentLength.Value:N0} bytes) exceeds the {MaxResponseBytes:N0} byte limit.")
                End If

                Using stream = Await resp.Content.ReadAsStreamAsync()
                    Using ms As New IO.MemoryStream()
                        Dim buffer(8191) As Byte
                        Dim totalRead As Long = 0
                        While True
                            Dim read = Await stream.ReadAsync(buffer, 0, buffer.Length)
                            If read = 0 Then Exit While
                            totalRead += read
                            If totalRead > MaxResponseBytes Then
                                Throw New IO.InvalidDataException($"Router response exceeded the {MaxResponseBytes:N0} byte limit.")
                            End If
                            ms.Write(buffer, 0, read)
                        End While
                        Return Text.Encoding.UTF8.GetString(ms.ToArray())
                    End Using
                End Using
            End Using
        End Using
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        _http.Dispose()
        _handler.Dispose()
    End Sub

End Class
