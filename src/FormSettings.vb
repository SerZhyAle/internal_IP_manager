''' <summary>
''' The settings window: a start-side page rail (General, Router, About last), one content pane with the page title
''' and the help button at the end of its first row, and the answers Cancel then OK under it. OK validates and then
''' commits every page at once; Cancel drops every change; moving between pages edits nothing, commits nothing and
''' keeps the window rectangle, which is sized once for the largest page. Controls are built in code so the
''' VS-generated designer file stays untouched (it is a read-only zone); the designer's range field, OK and Cancel
''' are moved into the new layout and keep their names and roles.
''' </summary>
Public Class FormSettings

    Public Property IpRange As String
    Public Property RouterHost As String
    Public Property RouterUser As String
    Public Property RouterPassword As String
    Public Property ThemeName As String = "System"
    Public Property LanguageCode As String = "en"
    Public Property InputProfileName As String = "Pointer"
    Public Property InterfaceSizeName As String = "Normal"
    Public Property TextSizeName As String = "Normal"
    ''' <summary>The page to open on, and after closing the page shown last.</summary>
    Public Property LastPage As String = ""

    ''' <summary>Counts for the diagnostic export of the About page; the caller fills them before showing.</summary>
    Friend ReadOnly Property Facts As New DiagnosticFacts()
    Friend Property DeviceListPath As String = ""

    Private _pages As SettingsPages
    Private _about As AboutPage
    Private _rail As SettingsRail
    Private _pageHost As Panel
    Private _header As Panel
    Private _title As Label
    Private _answers As FlowLayoutPanel
    Private _helpButton As Button
    Private ReadOnly _byId As New Dictionary(Of String, SettingsPage)
    Private _current As SettingsPage
    Private _metrics As UiMetrics

    ''' <summary>Copies the stored settings into the window; the password is decrypted only for the open dialog.</summary>
    Friend Sub LoadFrom(s As AppSettings)
        IpRange = s.IpRange
        RouterHost = s.RouterHost
        RouterUser = s.RouterUser
        RouterPassword = s.GetRouterPassword()
        ThemeName = s.ThemeName
        LanguageCode = s.LanguageCode
        InputProfileName = s.InputProfileName
        InterfaceSizeName = s.InterfaceSizeName
        TextSizeName = s.TextSizeName
        LastPage = s.LastSettingsPage
    End Sub

    ''' <summary>Writes the accepted values back; the caller saves. The password goes only through DPAPI.</summary>
    Friend Sub CommitTo(s As AppSettings)
        s.IpRange = IpRange
        s.RouterHost = RouterHost
        s.RouterUser = RouterUser
        s.SetRouterPassword(RouterPassword)
        s.ThemeName = ThemeName
        s.LanguageCode = LanguageCode
        s.InputProfileName = InputProfileName
        s.InterfaceSizeName = InterfaceSizeName
        s.TextSizeName = TextSizeName
    End Sub

    Private Sub FormSettings_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        BuildShell()
        ShowValues()
        ApplyMetrics()
        Theme.Attach(Me)
        ShowPage(LastPage)
        AddHandler Theme.Changed, AddressOf OnThemeChanged
    End Sub

    Private Sub FormSettings_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
        RemoveHandler Theme.Changed, AddressOf OnThemeChanged
        _about?.Dispose()
    End Sub

    Private Sub BuildShell()
        SuspendLayout()
        _pages = New SettingsPages(lblIpRange, txtIpRange, InterfaceSizeName)
        _about = New AboutPage(Me, Facts, DeviceListPath)

        _rail = New SettingsRail()
        _rail.AddDestination(New RailDestination(SettingsPages.GeneralId, "General", "app.settings"))
        _rail.AddDestination(New RailDestination(SettingsPages.RouterId, "Router", "system.wifi"))
        _rail.AddDestination(New RailDestination(AboutPage.PageId, "About", "app.info"))
        AddHandler _rail.PageSelected, AddressOf ShowPage

        _pageHost = New Panel With {.Dock = DockStyle.Fill}
        For Each page In {_pages.General, _pages.Router, _about.Page}
            _byId(page.Id) = page
            _pageHost.Controls.Add(page.Panel)
        Next

        _title = New Label With {.Name = "lblPageTitle", .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft}
        _header = New Panel With {.Dock = DockStyle.Top}
        _header.Controls.Add(_title)
        _helpButton = HelpAsk.AttachCorner(Me, "settings", _header)

        Dim content As New Panel With {.Dock = DockStyle.Fill}
        content.Controls.Add(_pageHost)
        content.Controls.Add(_header)

        ' Right-to-left flow: OK is added first and sits at the trailing end, so the row reads Cancel then OK.
        btnOk.Tag = Theme.PrimaryTag
        btnOk.UseVisualStyleBackColor = False
        btnCancel.UseVisualStyleBackColor = False
        _answers = New FlowLayoutPanel With {.Dock = DockStyle.Bottom, .FlowDirection = FlowDirection.RightToLeft, .WrapContents = False}
        _answers.Controls.Add(btnOk)
        _answers.Controls.Add(btnCancel)

        ' Docking runs from the last added control back to the first: the answers take the bottom edge first, the rail
        ' the start edge of what remains, and the content fills the rest.
        Controls.Add(content)
        Controls.Add(_rail)
        Controls.Add(_answers)

        _rail.TabIndex = 0
        content.TabIndex = 1
        _answers.TabIndex = 2
        btnCancel.TabIndex = 0
        btnOk.TabIndex = 1
        ResumeLayout(False)
    End Sub

    Private Sub ShowValues()
        SettingsPages.SelectValue(_pages.ThemeBox, ThemeName)
        SettingsPages.SelectValue(_pages.LanguageBox, LanguageCode)
        SettingsPages.SelectValue(_pages.InputBox, InputProfileName)
        SettingsPages.SelectValue(_pages.InterfaceSizeBox, InterfaceSizeName)
        SettingsPages.SelectValue(_pages.TextSizeBox, TextSizeName)
        _pages.IpRangeBox.Text = IpRange
        _pages.RouterHostBox.Text = RouterHost
        _pages.RouterUserBox.Text = RouterUser
        _pages.RouterPasswordBox.Text = RouterPassword
    End Sub

    ''' <summary>
    ''' Sizes everything from the window's tokens and fits the window once to its largest page. Called when the window
    ''' opens and after a DPI change, never on a page switch or an input event.
    ''' </summary>
    Private Sub ApplyMetrics()
        _metrics = UiTokens.ForWindow(DeviceDpi)
        Dim m = _metrics
        Dim textFont = UiTokens.TextFont(MyBase.Font, m.FontScale)
        SuspendLayout()
        _rail.ApplyMetrics(m, textFont)
        _pages.ApplyMetrics(m, textFont)

        _title.Font = UiTokens.Bold(textFont)
        _title.Padding = New Padding(m.GroupGap - 3, 0, 0, 0)
        _header.Height = m.Target + 2 * m.Gap
        _header.Padding = New Padding(0, m.Gap, m.Gap, m.Gap)
        HelpAsk.SizeCorner(_helpButton, m, textFont)

        For Each answer In {btnOk, btnCancel}
            answer.Font = textFont
            answer.Margin = New Padding(m.Gap, 0, 0, 0)
            Dim caption = TextRenderer.MeasureText(answer.Text, textFont).Width
            answer.Size = New Size(Math.Max(3 * m.Target, caption + 2 * m.PadX), m.Target)
        Next
        _answers.Padding = New Padding(m.Gap)
        _answers.Height = m.Target + 2 * m.Gap

        Dim pageWidth = 0
        Dim pageHeight = 0
        For Each page In {_pages.General, _pages.Router}
            Dim preferred = SettingsPages.PreferredSize(page)
            pageWidth = Math.Max(pageWidth, preferred.Width)
            pageHeight = Math.Max(pageHeight, preferred.Height)
        Next
        Dim answersWidth = btnOk.Width + btnCancel.Width + 3 * m.Gap
        pageWidth = Math.Max(pageWidth, answersWidth)
        _about.ApplyMetrics(m, textFont, pageWidth)
        pageHeight = Math.Max(pageHeight, SettingsPages.PreferredSize(_about.Page).Height)

        ' Long About text scrolls inside its page rather than growing the window past the screen.
        Dim screenHeight = Screen.FromControl(Me).WorkingArea.Height
        Dim chromeHeight = Height - ClientSize.Height
        Dim clientHeight = Math.Min(_header.Height + pageHeight + _answers.Height, screenHeight - chromeHeight - 2 * m.Target)
        ClientSize = New Size(_rail.Width + pageWidth + SystemInformation.VerticalScrollBarWidth, clientHeight)
        ResumeLayout(True)
    End Sub

    ''' <summary>
    ''' Shows one page; an unknown id shows General. Only visibility changes, inside a suspended layout, so the frame
    ''' appears whole. The switch is timed for the diagnostic report.
    ''' </summary>
    Private Sub ShowPage(pageId As String)
        Dim page As SettingsPage = Nothing
        If Not _byId.TryGetValue(If(pageId, ""), page) Then page = _pages.General
        If page Is _current Then Return

        UiTiming.BeginSwitch(page.Id, Not page.Visited)
        _pageHost.SuspendLayout()
        page.Panel.Visible = True
        If _current IsNot Nothing Then _current.Panel.Visible = False
        _pageHost.ResumeLayout(True)
        _title.Text = page.Title

        _current = page
        page.Visited = True
        LastPage = page.Id
        If _rail.SelectedId <> page.Id Then _rail.SelectId(page.Id)
    End Sub

    Private Sub FormSettings_DpiChanged(sender As Object, e As DpiChangedEventArgs) Handles MyBase.DpiChanged
        If _rail IsNot Nothing Then ApplyMetrics()
    End Sub

    Private Sub OnThemeChanged()
        If _metrics IsNot Nothing Then HelpAsk.SizeCorner(_helpButton, _metrics)
    End Sub

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim value = _pages.IpRangeBox.Text.Trim()
        If Not ValidateIpRange(value) Then
            MessageBox.Show(
                "Invalid range format." & Environment.NewLine &
                "Valid format: A.B.C.S-E" & Environment.NewLine &
                "Example: 192.168.1.1-225" & Environment.NewLine &
                "Conditions: S and E are integers from 1 to 254, S < E.",
                "Invalid Input",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)
            ShowPage(SettingsPages.GeneralId)
            _pages.IpRangeBox.Focus()
            _pages.IpRangeBox.SelectAll()
            Return
        End If
        IpRange = value
        RouterHost = _pages.RouterHostBox.Text.Trim()
        RouterUser = _pages.RouterUserBox.Text.Trim()
        RouterPassword = _pages.RouterPasswordBox.Text
        ThemeName = SettingsPages.ValueOf(_pages.ThemeBox)
        LanguageCode = SettingsPages.ValueOf(_pages.LanguageBox)
        InputProfileName = SettingsPages.ValueOf(_pages.InputBox)
        InterfaceSizeName = SettingsPages.ValueOf(_pages.InterfaceSizeBox)
        TextSizeName = SettingsPages.ValueOf(_pages.TextSizeBox)
        Me.DialogResult = DialogResult.OK
        Me.Close()
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        Me.DialogResult = DialogResult.Cancel
        Me.Close()
    End Sub

    ''' <summary>
    ''' Validates the format "A.B.C.S-E":
    ''' first three octets 0–255, S and E — 1–254, S &lt; E.
    ''' </summary>
    Friend Shared Function ValidateIpRange(value As String) As Boolean
        If String.IsNullOrWhiteSpace(value) Then Return False

        Dim pattern = "^(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3})-(\d{1,3})$"
        Dim m = System.Text.RegularExpressions.Regex.Match(value.Trim(), pattern)
        If Not m.Success Then Return False

        Dim o1, o2, o3, startOctet, endOctet As Integer
        If Not Integer.TryParse(m.Groups(1).Value, o1) OrElse o1 > 255 Then Return False
        If Not Integer.TryParse(m.Groups(2).Value, o2) OrElse o2 > 255 Then Return False
        If Not Integer.TryParse(m.Groups(3).Value, o3) OrElse o3 > 255 Then Return False
        If Not Integer.TryParse(m.Groups(4).Value, startOctet) Then Return False
        If Not Integer.TryParse(m.Groups(5).Value, endOctet) Then Return False
        If startOctet < 1 OrElse startOctet > 254 Then Return False
        If endOctet < 1 OrElse endOctet > 254 Then Return False
        If startOctet >= endOctet Then Return False

        Return True
    End Function

End Class
