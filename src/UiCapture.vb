Imports System.Drawing.Imaging
Imports System.Globalization
Imports System.IO
Imports System.Text

''' <summary>One appearance combination the harness renders.</summary>
Friend NotInheritable Class CaptureScenario
    Friend ReadOnly Name As String
    Friend ReadOnly ThemeName As String
    Friend ReadOnly InputProfileName As String
    Friend ReadOnly InterfaceSizeName As String
    Friend ReadOnly TextSizeName As String

    Friend Sub New(name As String, themeName As String, inputProfileName As String, interfaceSizeName As String, textSizeName As String)
        Me.Name = name
        Me.ThemeName = themeName
        Me.InputProfileName = inputProfileName
        Me.InterfaceSizeName = interfaceSizeName
        Me.TextSizeName = textSizeName
    End Sub
End Class

''' <summary>
''' The developer evidence harness behind <c>--capture &lt;folder&gt;</c> (BUTTONS section 5: generated captures, not
''' hand screenshots). It renders the main window and every settings page for a baseline set of appearance
''' combinations plus the risky ones (largest size with touch, dark with the largest text) to PNG files, and writes
''' report.txt with the measured geometry (row heights, widths against content, targets) and the WCAG contrast of the
''' palette's text pairs, each line PASS or FAIL. It changes the settings only in memory and never saves them, opens
''' no connection, and sets a non-zero exit code when any line fails. The monitor scale is the one the run is
''' started on; the release run repeats it at 100, 150 and 200 percent.
''' </summary>
Friend Module UiCapture

    Friend Const SwitchName As String = "--capture"

    Private Const TextContrastFloor As Double = 4.5

    Private ReadOnly Scenarios As CaptureScenario() = {
        New CaptureScenario("light-normal-pointer", "Light", "Pointer", "Normal", "Normal"),
        New CaptureScenario("dark-normal-pointer", "Dark", "Pointer", "Normal", "Normal"),
        New CaptureScenario("light-large-pointer", "Light", "Pointer", "Large", "Normal"),
        New CaptureScenario("light-verylarge-touch", "Light", "Touch", "VeryLarge", "Normal"),
        New CaptureScenario("dark-normal-pointer-verylargetext", "Dark", "Pointer", "Normal", "VeryLarge"),
        New CaptureScenario("dark-verylarge-touch-largetext", "Dark", "Touch", "VeryLarge", "Large")
    }

    ''' <summary>The folder after the switch, or Nothing when the switch is absent.</summary>
    Friend Function RequestedFolder(args As IEnumerable(Of String)) As String
        Dim list = args.ToList()
        Dim index = list.FindIndex(Function(a) String.Equals(a, SwitchName, StringComparison.OrdinalIgnoreCase))
        If index < 0 Then Return Nothing
        Return If(index + 1 < list.Count, list(index + 1), "capture")
    End Function

    ''' <summary>Renders every scenario into the folder; returns the number of failed report lines.</summary>
    Friend Function Run(folder As String) As Integer
        Directory.CreateDirectory(folder)
        Dim report As New StringBuilder()
        Dim failures = 0
        Dim settings = AppSettings.Instance
        Dim saved = {settings.ThemeName, settings.InputProfileName, settings.InterfaceSizeName, settings.TextSizeName}
        Theme.Start()
        report.AppendLine($"generated_utc: {DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture)}")
        report.AppendLine($"version: {AboutPage.RunningVersion()}")
        Try
            For Each scenario In Scenarios
                settings.ThemeName = scenario.ThemeName
                settings.InputProfileName = scenario.InputProfileName
                settings.InterfaceSizeName = scenario.InterfaceSizeName
                settings.TextSizeName = scenario.TextSizeName
                Theme.SetMode(Theme.ModeOf(scenario.ThemeName))
                report.AppendLine()
                report.AppendLine($"# {scenario.Name}")
                failures += Contrast(report)
                failures += CaptureMain(folder, scenario, report)
                failures += CaptureSettings(folder, scenario, report)
            Next
        Finally
            settings.ThemeName = saved(0)
            settings.InputProfileName = saved(1)
            settings.InterfaceSizeName = saved(2)
            settings.TextSizeName = saved(3)
        End Try
        report.AppendLine()
        report.AppendLine($"verdict: {If(failures = 0, "PASS", "FAIL")} ({failures} failed line(s))")
        File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString(), New UTF8Encoding(False))
        Return failures
    End Function

    Private Function CaptureMain(folder As String, scenario As CaptureScenario, report As StringBuilder) As Integer
        Using main As New Form1()
            ShowOffscreen(main)
            Dim m = UiTokens.ForWindow(main.DeviceDpi)
            Dim failures = 0
            Dim items = main.toolStripMain.Items.Cast(Of ToolStripItem)().Where(Function(i) TypeOf i.Tag Is CommandSpec).ToList()
            For Each rowItems In items.GroupBy(Function(i) i.Bounds.Top)
                Dim heights = rowItems.Select(Function(i) i.Height).Distinct().ToList()
                failures += Check(report, heights.Count = 1, $"main row at y={rowItems.Key}: one height ({String.Join(",", heights)})")
            Next
            For Each item In items
                failures += Check(report, item.Height >= m.Target AndAlso item.Width >= m.Target,
                                  $"main {item.Name}: {item.Width}x{item.Height} reaches target {m.Target}")
                If item.DisplayStyle <> ToolStripItemDisplayStyle.Image Then
                    Dim content = TextRenderer.MeasureText(item.Text, item.Font).Width + m.Glyph + m.GlyphGap
                    failures += Check(report, item.Width >= content + 2 * m.PadX,
                                      $"main {item.Name}: width {item.Width} fits content {content} plus padding")
                    failures += Check(report, item.Width < main.toolStripMain.ClientSize.Width,
                                      $"main {item.Name}: not stretched to the row width")
                End If
            Next
            Save(main, folder, scenario.Name & "-main.png")
            main.Hide()
            Return failures
        End Using
    End Function

    Private Function CaptureSettings(folder As String, scenario As CaptureScenario, report As StringBuilder) As Integer
        Dim failures = 0
        Using dialog As New FormSettings()
            dialog.LoadFrom(AppSettings.Instance)
            ShowOffscreen(dialog)
            Dim m = UiTokens.ForWindow(dialog.DeviceDpi)
            Dim rail = TryCast(dialog.Controls.Find("lstSettingsRail", True).FirstOrDefault(), ListBox)
            Dim ok = dialog.Controls.Find("btnOk", True).FirstOrDefault()
            Dim cancel = dialog.Controls.Find("btnCancel", True).FirstOrDefault()
            Dim help = dialog.Controls.Find(HelpAsk.ButtonKey, True).FirstOrDefault()
            If ok IsNot Nothing AndAlso cancel IsNot Nothing Then
                failures += Check(report, ok.Height = cancel.Height AndAlso ok.Height >= m.Target,
                                  $"settings answers: heights {cancel.Height},{ok.Height} equal and reach target {m.Target}")
                failures += Check(report, cancel.Left < ok.Left, "settings answers: Cancel then OK")
            End If
            If help IsNot Nothing Then
                failures += Check(report, help.Width >= m.Target AndAlso help.Height >= m.Target,
                                  $"settings help button: {help.Width}x{help.Height} reaches target {m.Target}")
            End If
            If rail Is Nothing Then
                failures += Check(report, False, "settings rail: found")
                Return failures
            End If
            failures += Check(report, rail.ItemHeight >= m.Target, $"settings rail rows: {rail.ItemHeight} reach target {m.Target}")
            Dim frame = dialog.Bounds
            For i = 0 To rail.Items.Count - 1
                rail.SelectedIndex = i
                System.Windows.Forms.Application.DoEvents()
                failures += Check(report, dialog.Bounds = frame, $"settings page {rail.Items(i)}: window rectangle unchanged")
                Save(dialog, folder, $"{scenario.Name}-settings-{rail.Items(i).ToString().ToLowerInvariant()}.png")
            Next
            dialog.Hide()
        End Using
        Return failures
    End Function

    ''' <summary>WCAG 2 contrast of every text pair the palette promises at 4.5:1, in the current theme.</summary>
    Private Function Contrast(report As StringBuilder) As Integer
        Dim pairs = {
            ("text on window", Palette.Ink, Palette.Window),
            ("text on raised", Palette.Ink, Palette.Raised),
            ("text on control", Palette.Ink, Palette.Control),
            ("text on control hover", Palette.Ink, Palette.ControlHover),
            ("muted text on window", Palette.InkMuted, Palette.Window),
            ("selected text on selected", Palette.SelectedInk, Palette.Selected),
            ("plate text on accent", Palette.PlateText, Palette.Accent),
            ("plate text on warning", Palette.PlateText, Palette.StateWarning)
        }
        Dim failures = 0
        For Each pair In pairs
            Dim ratio = ContrastRatio(pair.Item2, pair.Item3)
            failures += Check(report, ratio >= TextContrastFloor,
                              $"contrast {pair.Item1}: {ratio.ToString("0.00", CultureInfo.InvariantCulture)}:1")
        Next
        Return failures
    End Function

    Friend Function ContrastRatio(a As Color, b As Color) As Double
        Dim la = Luminance(a)
        Dim lb = Luminance(b)
        Return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05)
    End Function

    Private Function Luminance(c As Color) As Double
        Return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B)
    End Function

    Private Function Channel(value As Byte) As Double
        Dim v = value / 255.0
        Return If(v <= 0.03928, v / 12.92, Math.Pow((v + 0.055) / 1.055, 2.4))
    End Function

    Private Function Check(report As StringBuilder, passed As Boolean, what As String) As Integer
        report.AppendLine($"{If(passed, "PASS", "FAIL")} {what}")
        Return If(passed, 0, 1)
    End Function

    ''' <summary>Shows a window outside every screen, so it lays out and paints without appearing to the user.</summary>
    Private Sub ShowOffscreen(window As Form)
        window.StartPosition = FormStartPosition.Manual
        window.Location = New Point(SystemInformation.VirtualScreen.Right + 100, SystemInformation.VirtualScreen.Top)
        window.ShowInTaskbar = False
        window.Show()
        System.Windows.Forms.Application.DoEvents()
    End Sub

    Private Sub Save(window As Form, folder As String, fileName As String)
        Using bmp As New Bitmap(Math.Max(window.Width, 1), Math.Max(window.Height, 1))
            window.DrawToBitmap(bmp, New Rectangle(Point.Empty, bmp.Size))
            bmp.Save(Path.Combine(folder, fileName), ImageFormat.Png)
        End Using
    End Sub

End Module
