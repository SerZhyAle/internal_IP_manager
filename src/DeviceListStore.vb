Imports System.IO

''' <summary>
''' Public packages always use the per-user list. Private drops can keep a list beside the executable or in the working folder.
''' </summary>
Friend Module DeviceListStore

    Friend Const FileName As String = "ipnew.txt"

    ''' <summary>Fixed per-user path used by public packages alongside <c>settings.json</c>.</summary>
    Friend Function UserDataPath() As String
        Return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "internal_IP_manager",
            FileName)
    End Function

#If PublicPortablePackage Then
    Friend Function ResolvePath() As String
        Return UserDataPath()
    End Function
#Else
    ''' <summary>Resolves the directory containing the real executable, following symlinks.</summary>
    Friend Function ExecutableDirectory() As String
        Try
            Dim processPath = Environment.ProcessPath
            If Not String.IsNullOrWhiteSpace(processPath) AndAlso File.Exists(processPath) Then
                Dim resolved = New FileInfo(processPath).ResolveLinkTarget(True)
                Dim realPath = If(resolved IsNot Nothing, resolved.FullName, processPath)
                Dim dir = Path.GetDirectoryName(realPath)
                If Not String.IsNullOrEmpty(dir) Then Return dir
            End If
        Catch ex As Exception
            Debug.WriteLine($"DeviceListStore.ExecutableDirectory fallback: {ex.Message}")
        End Try
        Return AppContext.BaseDirectory
    End Function

    ''' <summary>
    ''' Chooses the active <c>ipnew.txt</c> path:
    ''' 1. An existing file beside the resolved executable (preserves private drop installations).
    ''' 2. An existing per-user file under <c>%LocalAppData%\internal_IP_manager\</c>.
    ''' 3. An existing file in the current working directory (preserves local checkout / legacy runs).
    ''' 4. Otherwise the per-user path.
    ''' </summary>
    Friend Function ResolvePath() As String
        Dim exeDir = ExecutableDirectory()
        If Not String.IsNullOrWhiteSpace(exeDir) Then
            Dim besideExe = Path.Combine(exeDir, FileName)
            If File.Exists(besideExe) Then Return Path.GetFullPath(besideExe)
        End If

        Dim perUser = UserDataPath()
        If File.Exists(perUser) Then Return Path.GetFullPath(perUser)

        Dim inWorkingDir = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, FileName))
        If File.Exists(inWorkingDir) Then Return inWorkingDir

        Return Path.GetFullPath(perUser)
    End Function
#End If

    ''' <summary>Creates the parent folder when saving into a fresh per-user data directory.</summary>
    Friend Sub EnsureParentDirectory(filePath As String)
        Dim dir = Path.GetDirectoryName(Path.GetFullPath(filePath))
        If Not String.IsNullOrEmpty(dir) AndAlso Not Directory.Exists(dir) Then
            Directory.CreateDirectory(dir)
        End If
    End Sub

End Module
