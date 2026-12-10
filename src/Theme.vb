Imports Microsoft.Win32
Imports System.Threading

''' <summary>The three modes of APP-STYLE rule 2; the saved names are System, Light and Dark.</summary>
Friend Enum ThemeMode
    FollowSystem
    Light
    Dark
End Enum

''' <summary>
''' The one place that decides which theme is current and paints it on windows (APP-STYLE rule 2, WINDOWS-UI
''' section 6). The mode is read from the settings once, the system preference is read live and re-read when the
''' system announces a change, and every attached window is re-styled at once. .NET 8 WinForms has no dark-mode
''' API, so each control kind is coloured here from <see cref="Palette"/>, and the title bar is switched through the
''' window manager's dark-title attribute. High contrast wins over the mode: the palette then returns system colours.
''' Native scrollbars and drop-down lists keep the system look; the release run reports that as a measured gap.
''' </summary>
Friend Module Theme

    ''' <summary>Tag of a button that is the primary action of its surface (accent fill).</summary>
    Friend Const PrimaryTag As String = "primary"

    ''' <summary>Tag of a panel that sits raised on the window (rail background).</summary>
    Friend Const RaisedTag As String = "raised"

    ''' <summary>Raised after every attached window was re-styled, for owners that redraw their own glyphs.</summary>
    Friend Event Changed()

    Private Const DwmUseImmersiveDarkMode As Integer = 20

    Private Declare Function DwmSetWindowAttribute Lib "dwmapi.dll" (hwnd As IntPtr, attribute As Integer,
                                                                     ByRef value As Integer, size As Integer) As Integer

    Private _mode As ThemeMode = ThemeMode.FollowSystem
    Private _systemDark As Boolean
    Private _started As Boolean
    Private _context As SynchronizationContext
    Private ReadOnly _forms As New HashSet(Of Form)

    Friend ReadOnly Property HighContrast As Boolean
        Get
            Return SystemInformation.HighContrast
        End Get
    End Property

    Friend ReadOnly Property IsDark As Boolean
        Get
            Select Case _mode
                Case ThemeMode.Dark : Return True
                Case ThemeMode.Light : Return False
                Case Else : Return _systemDark
            End Select
        End Get
    End Property

    Friend Function ModeOf(name As String) As ThemeMode
        Select Case name
            Case "Light" : Return ThemeMode.Light
            Case "Dark" : Return ThemeMode.Dark
            Case Else : Return ThemeMode.FollowSystem
        End Select
    End Function

    Friend Function ModeName(mode As ThemeMode) As String
        Select Case mode
            Case ThemeMode.Light : Return "Light"
            Case ThemeMode.Dark : Return "Dark"
            Case Else : Return "System"
        End Select
    End Function

    ''' <summary>Reads the saved mode and starts following the system preference; call once, on the UI thread.</summary>
    Friend Sub Start()
        If _started Then Return
        _started = True
        _context = SynchronizationContext.Current
        _mode = ModeOf(AppSettings.Instance.ThemeName)
        _systemDark = ReadSystemDark()
        AddHandler SystemEvents.UserPreferenceChanged, AddressOf OnUserPreferenceChanged
        AddHandler System.Windows.Forms.Application.ApplicationExit, AddressOf OnExit
    End Sub

    ''' <summary>Switches the mode and re-styles every attached window; the caller persists the choice.</summary>
    Friend Sub SetMode(mode As ThemeMode)
        If mode = _mode Then Return
        _mode = mode
        ReapplyAll()
    End Sub

    ''' <summary>Styles a window now and keeps it in step with later theme changes until it is disposed.</summary>
    Friend Sub Attach(form As Form)
        If Not _forms.Add(form) Then Return
        AddHandler form.Disposed, Sub(sender, e) _forms.Remove(form)
        AddHandler form.HandleCreated, Sub(sender, e) ApplyTitleBar(form)
        Apply(form)
    End Sub

    ''' <summary>Styles a control tree; safe to call again, for example on a page built after its window was attached.</summary>
    Friend Sub Apply(root As Control)
        root.SuspendLayout()
        Try
            ApplyTree(root)
        Finally
            root.ResumeLayout(True)
        End Try
        Dim form = TryCast(root, Form)
        If form IsNot Nothing Then ApplyTitleBar(form)
    End Sub

    Private Sub ReapplyAll()
        For Each form In _forms.ToList()
            If Not form.IsDisposed Then Apply(form)
        Next
        RaiseEvent Changed()
    End Sub

    Private Sub OnUserPreferenceChanged(sender As Object, e As UserPreferenceChangedEventArgs)
        If _context Is Nothing Then Return
        _context.Post(Sub(state)
                          _systemDark = ReadSystemDark()
                          ReapplyAll()
                      End Sub, Nothing)
    End Sub

    Private Sub OnExit(sender As Object, e As EventArgs)
        RemoveHandler SystemEvents.UserPreferenceChanged, AddressOf OnUserPreferenceChanged
        RemoveHandler System.Windows.Forms.Application.ApplicationExit, AddressOf OnExit
    End Sub

    Private Function ReadSystemDark() As Boolean
        Try
            Using key = Registry.CurrentUser.OpenSubKey("Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")
                Dim value = key?.GetValue("AppsUseLightTheme")
                Return value IsNot Nothing AndAlso Convert.ToInt32(value) = 0
            End Using
        Catch ex As Exception
            Debug.WriteLine($"Theme.ReadSystemDark error: {ex.Message}")
            Return False
        End Try
    End Function

    Private Sub ApplyTitleBar(form As Form)
        If Not form.IsHandleCreated Then Return
        Dim dark As Integer = If(IsDark AndAlso Not HighContrast, 1, 0)
        Try
            DwmSetWindowAttribute(form.Handle, DwmUseImmersiveDarkMode, dark, 4)
        Catch ex As Exception
            Debug.WriteLine($"Theme.ApplyTitleBar error: {ex.Message}")
        End Try
    End Sub

    Private Sub ApplyTree(c As Control)
        Style(c)
        For Each child As Control In c.Controls
            ApplyTree(child)
        Next
    End Sub

    Private Sub Style(c As Control)
        If TypeOf c Is Form Then
            c.BackColor = Palette.Window
            c.ForeColor = Palette.Ink
        ElseIf TypeOf c Is DataGridView Then
            StyleGrid(DirectCast(c, DataGridView))
        ElseIf TypeOf c Is ToolStrip Then
            c.BackColor = Palette.Window
            c.ForeColor = Palette.Ink
        ElseIf TypeOf c Is Button Then
            StyleButton(DirectCast(c, Button))
        ElseIf TypeOf c Is TextBoxBase Then
            c.BackColor = Palette.Control
            c.ForeColor = Palette.Ink
            DirectCast(c, TextBoxBase).BorderStyle = BorderStyle.FixedSingle
        ElseIf TypeOf c Is ComboBox Then
            c.BackColor = Palette.Control
            c.ForeColor = Palette.Ink
            DirectCast(c, ComboBox).FlatStyle = FlatStyle.Flat
        ElseIf TypeOf c Is ListBox Then
            c.BackColor = Palette.Raised
            c.ForeColor = Palette.Ink
        ElseIf TypeOf c Is LinkLabel Then
            Dim link = DirectCast(c, LinkLabel)
            link.ForeColor = Palette.Ink
            link.LinkColor = Palette.Accent
            link.ActiveLinkColor = Palette.AccentHover
            link.VisitedLinkColor = Palette.Accent
            link.DisabledLinkColor = Palette.InkDisabled
        ElseIf TypeOf c Is Label Then
            c.ForeColor = Palette.Ink
        ElseIf TypeOf c Is Panel Then
            c.BackColor = If(Object.Equals(c.Tag, RaisedTag), Palette.Raised, Palette.Window)
            c.ForeColor = Palette.Ink
        End If
    End Sub

    Private Sub StyleButton(b As Button)
        Dim primary = Object.Equals(b.Tag, PrimaryTag)
        b.FlatStyle = FlatStyle.Flat
        b.UseVisualStyleBackColor = False
        b.BackColor = If(primary, Palette.Accent, Palette.Control)
        b.ForeColor = If(primary, Palette.PlateText, Palette.Ink)
        b.FlatAppearance.BorderSize = 1
        b.FlatAppearance.BorderColor = If(primary, Palette.Accent, Palette.Border)
        b.FlatAppearance.MouseOverBackColor = If(primary, Palette.AccentHover, Palette.ControlHover)
        b.FlatAppearance.MouseDownBackColor = If(primary, Palette.AccentHover, Palette.ControlPressed)
    End Sub

    Private Sub StyleGrid(g As DataGridView)
        g.EnableHeadersVisualStyles = False
        g.BackgroundColor = Palette.Window
        g.GridColor = Palette.Border
        g.BorderStyle = BorderStyle.None
        With g.DefaultCellStyle
            .BackColor = Palette.Window
            .ForeColor = Palette.Ink
            .SelectionBackColor = Palette.Selected
            .SelectionForeColor = Palette.SelectedInk
        End With
        For Each headerStyle In {g.ColumnHeadersDefaultCellStyle, g.RowHeadersDefaultCellStyle}
            headerStyle.BackColor = Palette.Raised
            headerStyle.ForeColor = Palette.Ink
            headerStyle.SelectionBackColor = Palette.Raised
            headerStyle.SelectionForeColor = Palette.Ink
        Next
    End Sub

End Module
