Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json

Friend NotInheritable Class AppSettings

    Public Property IpRange As String = "192.168.1.1-225"
    Public Property RouterHost As String = "192.168.1.1"
    Public Property RouterUser As String = "admin"

    ''' <summary>DPAPI-encrypted (CurrentUser) router admin password, Base64. Never the plaintext.</summary>
    Public Property RouterPasswordProtected As String = ""

    ''' <summary>Encrypts and stores the router password; clears it when empty.</summary>
    Friend Sub SetRouterPassword(value As String)
        If String.IsNullOrEmpty(value) Then
            RouterPasswordProtected = ""
            Return
        End If
        Try
            Dim cipher = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), Nothing, DataProtectionScope.CurrentUser)
            RouterPasswordProtected = Convert.ToBase64String(cipher)
        Catch ex As Exception
            Debug.WriteLine($"AppSettings.SetRouterPassword error: {ex.Message}")
            RouterPasswordProtected = ""
        End Try
    End Sub

    ''' <summary>Decrypts the stored router password; returns "" when absent or undecryptable.</summary>
    Friend Function GetRouterPassword() As String
        If String.IsNullOrEmpty(RouterPasswordProtected) Then Return ""
        Try
            Dim cipher = Convert.FromBase64String(RouterPasswordProtected)
            Return Encoding.UTF8.GetString(ProtectedData.Unprotect(cipher, Nothing, DataProtectionScope.CurrentUser))
        Catch ex As Exception
            Debug.WriteLine($"AppSettings.GetRouterPassword error: {ex.Message}")
            Return ""
        End Try
    End Function

    Private Shared ReadOnly SettingsFilePath As String =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                     "internal_IP_manager", "settings.json")

    Private Shared _instance As AppSettings

    Public Shared ReadOnly Property Instance As AppSettings
        Get
            If _instance Is Nothing Then _instance = Load()
            Return _instance
        End Get
    End Property

    Public Sub Save()
        Try
            Dim dir = Path.GetDirectoryName(SettingsFilePath)
            If Not Directory.Exists(dir) Then Directory.CreateDirectory(dir)
            File.WriteAllText(SettingsFilePath,
                JsonSerializer.Serialize(Me, New JsonSerializerOptions With {.WriteIndented = True}))
        Catch ex As Exception
            Debug.WriteLine($"AppSettings.Save error: {ex.Message}")
        End Try
    End Sub

    Private Shared Function Load() As AppSettings
        Try
            If File.Exists(SettingsFilePath) Then
                Dim json = File.ReadAllText(SettingsFilePath)
                Dim loaded = JsonSerializer.Deserialize(Of AppSettings)(json)
                If loaded IsNot Nothing Then Return loaded
            End If
        Catch ex As Exception
            Debug.WriteLine($"AppSettings.Load error: {ex.Message}")
        End Try
        Return New AppSettings()
    End Function

End Class
