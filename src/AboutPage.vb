Imports System.ComponentModel
Imports System.Diagnostics
Imports System.IO
Imports System.Reflection

''' <summary>
''' The About page, last on the settings rail (SETTINGS-NAVIGATION 2.0, ABOUT-PAGE 1.1): what the program is, the
''' running version from build metadata, the standalone author block (Serhii Zhyhunenko, https://sza.od.ua), the
''' licence, a privacy statement, the help route, an index of the program's own files and the user-initiated
''' diagnostic export. Opening About contacts no network: the author link opens only on user activation. Outward
''' product links (site, support, download, repository) will be enabled after the first public release verifies live URLs.
''' </summary>
Friend NotInheritable Class AboutPage
    Implements IDisposable

    Friend Const PageId As String = "about"
    Friend Const AuthorName As String = "Serhii Zhyhunenko"
    Friend Const AuthorSiteUrl As String = "https://sza.od.ua"
    Friend Const AuthorLine As String = "Author: " & AuthorName & " - " & AuthorSiteUrl

    Private Const Description As String =
        "IP Manager keeps your list of network devices: it shows which ones answer, finds new ones in your IP range " &
        "and keeps names and addresses in step with your router."
    Private Const Privacy As String =
        "IP Manager collects no usage data or telemetry. It contacts the network only when you click Refresh Online, " &
        "Add by IP or Sync Router: ICMP ping to addresses in your list or scan range, reverse DNS lookups through " &
        "your system DNS resolver for replying hosts, and HTTP(S) requests to the router address you configure. " &
        "The router password is stored protected for your Windows account."

    Friend ReadOnly Page As SettingsPage

    Private ReadOnly _host As Form
    Private ReadOnly _facts As DiagnosticFacts
    Private ReadOnly _layout As FlowLayoutPanel
    Private ReadOnly _title As Label
    Private ReadOnly _mark As PictureBox
    Private ReadOnly _headings As New List(Of Label)
    Private ReadOnly _texts As New List(Of Label)
    Private ReadOnly _author As LinkLabel
    Private ReadOnly _licence As TextBox
    Private ReadOnly _helpButton As Button
    Private ReadOnly _exportButton As Button
    Private ReadOnly _exportResult As Label
    Private _metrics As UiMetrics

    Friend Sub New(host As Form, facts As DiagnosticFacts, deviceListPath As String)
        _host = host
        _facts = facts
        _layout = New FlowLayoutPanel With {
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .Dock = DockStyle.Top
        }
        _title = New Label With {.AutoSize = True, .Text = "IP Manager", .Anchor = AnchorStyles.None}
        _mark = ProductIdentity.HeaderMark()
        _mark.Margin = Padding.Empty
        _mark.Anchor = AnchorStyles.None
        Dim heading As New FlowLayoutPanel With {
            .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .WrapContents = False, .Margin = Padding.Empty
        }
        heading.Controls.Add(_mark)
        heading.Controls.Add(_title)
        _headings.Add(_title)
        _layout.Controls.Add(heading)
        AddText(Description)
        AddText("Version " & RunningVersion())
        _author = New LinkLabel With {
            .Name = "lnkAuthor",
            .AccessibleName = AuthorLine,
            .AutoSize = True,
            .Text = AuthorLine
        }
        _author.Links.Add(AuthorLine.IndexOf(AuthorSiteUrl, StringComparison.Ordinal), AuthorSiteUrl.Length, AuthorSiteUrl)
        AddHandler _author.LinkClicked, AddressOf OnAuthorLinkClicked
        _texts.Add(_author)
        _layout.Controls.Add(_author)

        AddHeading("Licence")
        _licence = New TextBox With {
            .Name = "txtLicence",
            .AccessibleName = "Licence",
            .Multiline = True,
            .ReadOnly = True,
            .ScrollBars = ScrollBars.Vertical,
            .WordWrap = True,
            .Text = LicenceText()
        }
        _layout.Controls.Add(_licence)

        AddHeading("Privacy")
        AddText(Privacy)

        AddHeading("Program files")
        AddText("Device list: " & deviceListPath)
        AddText("Settings: " & AppSettings.FilePath)

        AddHeading("Help and diagnostics")
        Dim commands As New FlowLayoutPanel With {.AutoSize = True, .WrapContents = True, .Margin = Padding.Empty}
        _helpButton = New Button With {.Name = "btnAboutHelp", .Text = "Help", .TextImageRelation = TextImageRelation.ImageBeforeText}
        _exportButton = New Button With {.Name = "btnExportDiagnostics", .Text = "Export diagnostics..",
                                         .TextImageRelation = TextImageRelation.ImageBeforeText}
        AddHandler _helpButton.Click, Sub(sender, e) HelpAsk.Ask(_host, "settings", "")
        AddHandler _exportButton.Click, AddressOf OnExportClick
        commands.Controls.Add(_helpButton)
        commands.Controls.Add(_exportButton)
        _layout.Controls.Add(commands)
        _exportResult = New Label With {.Name = "lblExportResult", .AutoSize = True, .Text = ""}
        _texts.Add(_exportResult)
        _layout.Controls.Add(_exportResult)

        Dim panel As New Panel With {.Name = "pnlAboutPage", .Dock = DockStyle.Fill, .AutoScroll = True, .Visible = False}
        panel.Controls.Add(_layout)
        Page = New SettingsPage(PageId, "About", panel)
        AddHandler Theme.Changed, AddressOf OnThemeChanged
    End Sub

    ''' <summary>The informational version the build stamped into the assembly; the assembly version otherwise.</summary>
    Friend Shared Function RunningVersion() As String
        Dim asm = Assembly.GetExecutingAssembly()
        Dim info = asm.GetCustomAttribute(Of AssemblyInformationalVersionAttribute)()
        If info IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(info.InformationalVersion) Then Return info.InformationalVersion
        Return asm.GetName().Version.ToString()
    End Function

    ''' <summary>Text wraps at the page width the window chose; commands are content-fit at the target height.</summary>
    Friend Sub ApplyMetrics(m As UiMetrics, textFont As Font, width As Integer)
        _metrics = m
        Dim headingFont = UiTokens.Bold(textFont)
        _layout.SuspendLayout()
        _layout.Font = textFont
        _layout.Padding = New Padding(m.GroupGap, m.Gap, m.GroupGap, m.Gap)
        Dim textWidth = Math.Max(width - 2 * m.GroupGap, 4 * m.Target)
        For Each heading In _headings
            heading.Font = headingFont
            heading.Margin = New Padding(0, m.GroupGap \ 2, 0, m.Gap \ 2)
        Next
        _mark.Size = New Size(m.Glyph, m.Glyph)
        _title.Margin = New Padding(m.GlyphGap, 0, 0, 0)
        For Each textLine In _texts
            textLine.MaximumSize = New Size(textWidth, 0)
            textLine.Margin = New Padding(0, 0, 0, m.Gap \ 2)
        Next
        Dim lineHeight = TextRenderer.MeasureText("Ag", textFont).Height
        _licence.Size = New Size(textWidth, lineHeight * 6 + m.Gap)
        SizeCommand(_helpButton, textFont)
        SizeCommand(_exportButton, textFont)
        _layout.ResumeLayout(True)
    End Sub

    Private Sub SizeCommand(command As Button, textFont As Font)
        Dim m = _metrics
        RenderCommandGlyph(command)
        command.Font = textFont
        command.Padding = Padding.Empty
        command.Margin = New Padding(0, 0, m.Gap, m.Gap)
        Dim caption = TextRenderer.MeasureText(command.Text, textFont).Width
        command.Size = New Size(Math.Max(m.Target, 2 * m.PadX + m.Glyph + m.GlyphGap + caption), m.Target)
    End Sub

    Private Sub RenderCommandGlyph(command As Button)
        Dim previous = command.Image
        command.Image = SvgGlyph.Render(CommandGlyphs.ForControl(command.Name), _metrics.Glyph, Palette.Ink)
        previous?.Dispose()
    End Sub

    Private Sub AddHeading(text As String)
        Dim heading As New Label With {.AutoSize = True, .Text = text}
        _headings.Add(heading)
        _layout.Controls.Add(heading)
    End Sub

    Private Sub AddText(text As String)
        Dim line As New Label With {.AutoSize = True, .Text = text}
        _texts.Add(line)
        _layout.Controls.Add(line)
    End Sub

    Private Shared Function LicenceText() As String
        Using stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LICENSE.txt")
            If stream Is Nothing Then Return "MIT License. The full text is in the LICENSE file of the source."
            Using reader As New StreamReader(stream)
                Return reader.ReadToEnd().Replace(vbLf, Environment.NewLine).Replace(vbCr & Environment.NewLine, Environment.NewLine)
            End Using
        End Using
    End Function

    Private Sub OnAuthorLinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs)
        OpenExternalUrl(AuthorSiteUrl)
    End Sub

    Private Sub OpenExternalUrl(url As String)
        Try
            Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
        Catch ex As Exception When TypeOf ex Is Win32Exception OrElse TypeOf ex Is InvalidOperationException
            UserMessages.ShowError(_host, "Open website", "The website address could not be opened in a browser.",
                                   "Open " & url & " in your browser manually.", ex)
        End Try
    End Sub

    Private Sub OnExportClick(sender As Object, e As EventArgs)
        Using dialog As New SaveFileDialog With {
            .Title = "Export diagnostics",
            .FileName = DiagnosticReport.DefaultFileName(DateTime.Now),
            .Filter = "Zip archive (*.zip)|*.zip",
            .DefaultExt = "zip",
            .OverwritePrompt = True
        }
            If dialog.ShowDialog(_host) <> DialogResult.OK Then Return
            Try
                DiagnosticReport.Write(dialog.FileName, _facts)
                _exportResult.Text = "Saved " & Path.GetFileName(dialog.FileName) & "."
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                _exportResult.Text = ""
                UserMessages.ShowError(_host, "Export diagnostics", "The diagnostic report could not be saved.",
                                       "Choose another folder and try again.", ex)
            End Try
        End Using
    End Sub

    Private Sub OnThemeChanged()
        If _metrics Is Nothing Then Return
        For Each commandButton In {_helpButton, _exportButton}
            RenderCommandGlyph(commandButton)
        Next
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        RemoveHandler Theme.Changed, AddressOf OnThemeChanged
        _helpButton.Image?.Dispose()
        _exportButton.Image?.Dispose()
    End Sub

End Class
