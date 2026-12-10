''' <summary>
''' What the renderer needs to paint one command: its glyph in both ink states and, for a menu, the trailing marker.
''' Stored in the item's Tag, which also tells the renderer that the item is a styled command.
''' </summary>
Friend NotInheritable Class CommandSpec
    Friend ReadOnly IsMenu As Boolean
    Friend ReadOnly Normal As Bitmap
    Friend ReadOnly Disabled As Bitmap
    Friend ReadOnly Marker As Bitmap
    Friend ReadOnly MarkerDisabled As Bitmap

    Friend Sub New(glyphId As String, isMenu As Boolean, size As Integer)
        Me.IsMenu = isMenu
        Normal = SvgGlyph.Render(glyphId, size, Palette.Ink)
        Disabled = SvgGlyph.Render(glyphId, size, Palette.InkDisabled)
        If isMenu Then
            Marker = SvgGlyph.Render("nav.dropdown", size, Palette.Ink)
            MarkerDisabled = SvgGlyph.Render("nav.dropdown", size, Palette.InkDisabled)
        End If
    End Sub

    Friend Sub Release()
        Normal.Dispose()
        Disabled.Dispose()
        If Marker IsNot Nothing Then Marker.Dispose()
        If MarkerDisabled IsNot Nothing Then MarkerDisabled.Dispose()
    End Sub
End Class

''' <summary>
''' The main window's command row under BUTTONS 2.0 and UI-SIZING: the designer's tool strip is switched to flow
''' layout so whole commands wrap, every command gets content-fit width (its widest known state, so a busy caption
''' never moves a neighbour), the height of the row's tallest member, a catalog glyph before its caption, and the
''' one shared token set. The strip has one tab stop with arrow navigation. Reapply resolves everything again from
''' the saved choices, so a DPI, theme, profile or size change is one idempotent call and never compounds a scale.
''' </summary>
Friend NotInheritable Class CommandRow
    Implements IDisposable

    ''' <summary>Caption of Refresh Online while it runs; the row reserves room for it.</summary>
    Friend Const RefreshBusyText As String = "Checking.."

    Friend Shared ReadOnly TextFlags As TextFormatFlags =
        TextFormatFlags.SingleLine Or TextFormatFlags.NoPrefix Or TextFormatFlags.NoPadding

    Private Shared ReadOnly BusyTexts As New Dictionary(Of String, String) From {
        {"tsbRefreshOnline", RefreshBusyText}
    }

    Private ReadOnly _host As Form
    Private ReadOnly _strip As ToolStrip
    Private ReadOnly _helpStrip As New ToolStrip()
    Private ReadOnly _header As New TableLayoutPanel()
    Private ReadOnly _renderer As New CommandRenderer()
    Private ReadOnly _baseFont As Font
    Private ReadOnly _specs As New List(Of CommandSpec)
    Private _font As Font

    Friend Sub New(host As Form, strip As ToolStrip, surfaceId As String)
        _host = host
        _strip = strip
        _baseFont = strip.Font

        _header.Dock = DockStyle.Top
        _header.AutoSize = True
        _header.AutoSizeMode = AutoSizeMode.GrowAndShrink
        _header.TabIndex = strip.TabIndex
        _header.ColumnCount = 2
        _header.RowCount = 1
        _header.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        _header.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute))
        _header.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        _strip.Margin = Padding.Empty
        _header.Controls.Add(_strip, 0, 0)

        _helpStrip.Dock = DockStyle.Top
        _helpStrip.Margin = Padding.Empty
        _helpStrip.GripStyle = ToolStripGripStyle.Hidden
        _helpStrip.CanOverflow = False
        _helpStrip.TabIndex = 1
        _helpStrip.TabStop = True
        _helpStrip.Renderer = _renderer
        HelpAsk.AttachToolbar(host, surfaceId, _helpStrip)
        _header.Controls.Add(_helpStrip, 1, 0)
        host.Controls.Add(_header)

        AddHandler host.DpiChanged, AddressOf OnAppearanceChanged
        AddHandler Theme.Changed, AddressOf OnThemeChanged
        AddHandler host.Disposed, AddressOf OnHostDisposed
        Reapply()
    End Sub

    Friend Sub Reapply()
        Dim m = UiTokens.ForWindow(_host.DeviceDpi)
        _renderer.Metrics = m

        _font = UiTokens.TextFont(_baseFont, m.FontScale)
        _strip.Font = _font
        _helpStrip.Font = _font

        _header.SuspendLayout()
        _strip.SuspendLayout()
        _strip.LayoutStyle = ToolStripLayoutStyle.Flow
        _strip.Dock = DockStyle.Top
        _strip.AutoSize = True
        _strip.GripStyle = ToolStripGripStyle.Hidden
        _strip.CanOverflow = False
        _strip.TabStop = True
        _strip.Padding = New Padding(m.Gap, m.Gap, 0, 0)
        Dim flow = TryCast(_strip.LayoutSettings, FlowLayoutSettings)
        If flow IsNot Nothing Then
            flow.WrapContents = True
            flow.FlowDirection = FlowDirection.LeftToRight
        End If
        _strip.Renderer = _renderer

        ' Group separators do not survive whole-command wrapping; the order is the grouping.
        For Each separator In _strip.Items.OfType(Of ToolStripSeparator)().ToList()
            _strip.Items.Remove(separator)
        Next

        For Each spec In _specs
            spec.Release()
        Next
        _specs.Clear()

        Dim lineHeight = TextRenderer.MeasureText("Ag", _font, New Size(Integer.MaxValue, Integer.MaxValue), TextFlags).Height
        Dim rowHeight = Math.Max(m.Target, lineHeight + m.Gap)
        For Each item As ToolStripItem In _strip.Items
            Dim glyphId = CommandGlyphs.ForControl(item.Name)
            If glyphId IsNot Nothing Then StyleCommand(item, glyphId, m, rowHeight)
        Next
        StyleMenus(m, lineHeight)
        StyleCommand(_helpStrip.Items(0), CommandGlyphs.ForControl(HelpAsk.ButtonKey), m, rowHeight)
        _helpStrip.Items(0).Margin = Padding.Empty
        _helpStrip.Padding = New Padding(0, m.Gap, m.Gap, 0)
        Dim helpSlotWidth = _helpStrip.Items(0).Width + m.Gap
        _header.ColumnStyles(1).Width = helpSlotWidth
        _strip.ResumeLayout(True)
        _header.ResumeLayout(True)
        _helpStrip.Invalidate()

        Dim widest = _strip.Items.Cast(Of ToolStripItem)().Select(Function(i) i.Width).DefaultIfEmpty(0).Max()
        Dim chrome = _host.Width - _host.ClientSize.Width
        _host.MinimumSize = New Size(widest + 2 * m.Gap + helpSlotWidth + chrome, _host.MinimumSize.Height)
        _strip.Invalidate()
    End Sub

    Private Sub StyleCommand(item As ToolStripItem, glyphId As String, m As UiMetrics, rowHeight As Integer)
        Dim isMenu = TypeOf item Is ToolStripDropDownButton
        Dim isHelp = (item.Name = HelpAsk.ButtonKey)
        Dim iconOnly = (isHelp AndAlso Not m.IsTouch)

        Dim spec As New CommandSpec(glyphId, isMenu, m.Glyph)
        _specs.Add(spec)
        item.Tag = spec
        If isMenu Then DirectCast(item, ToolStripDropDownButton).ShowDropDownArrow = False

        item.AutoSize = False
        item.Alignment = ToolStripItemAlignment.Left
        item.DisplayStyle = If(iconOnly, ToolStripItemDisplayStyle.Image, ToolStripItemDisplayStyle.Text)
        item.Margin = New Padding(0, 0, m.Gap, m.Gap)
        item.Padding = Padding.Empty
        If String.IsNullOrEmpty(item.AccessibleName) Then item.AccessibleName = If(isHelp, HelpAsk.ButtonText, item.Text)

        Dim width As Integer
        If iconOnly Then
            width = m.Target
        Else
            Dim captionWidth = TextWidth(item.Text)
            Dim busyText As String = Nothing
            If BusyTexts.TryGetValue(item.Name, busyText) Then captionWidth = Math.Max(captionWidth, TextWidth(busyText))
            Dim content = m.Glyph + m.GlyphGap + captionWidth + If(isMenu, m.GlyphGap + m.Glyph, 0)
            width = Math.Max(m.Target, content + 2 * m.PadX)
        End If
        item.Size = New Size(width, rowHeight)
    End Sub

    ''' <summary>The entries of the Sort menu take the same font and a row height that reaches the target.</summary>
    Private Sub StyleMenus(m As UiMetrics, lineHeight As Integer)
        Dim padY = Math.Max(0, (m.Target - lineHeight) \ 2)
        For Each owner In _strip.Items.OfType(Of ToolStripDropDownItem)()
            owner.DropDown.Font = _font
            owner.DropDown.Renderer = _renderer
            For Each entry In owner.DropDownItems.OfType(Of ToolStripMenuItem)()
                entry.Padding = New Padding(m.PadX, padY, m.PadX, padY)
            Next
        Next
    End Sub

    Private Function TextWidth(text As String) As Integer
        Return TextRenderer.MeasureText(text, _font, New Size(Integer.MaxValue, Integer.MaxValue), TextFlags).Width
    End Function

    Private Sub OnAppearanceChanged(sender As Object, e As EventArgs)
        Reapply()
    End Sub

    Private Sub OnThemeChanged()
        Reapply()
    End Sub

    Private Sub OnHostDisposed(sender As Object, e As EventArgs)
        Dispose()
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        RemoveHandler _host.DpiChanged, AddressOf OnAppearanceChanged
        RemoveHandler Theme.Changed, AddressOf OnThemeChanged
        RemoveHandler _host.Disposed, AddressOf OnHostDisposed
        For Each spec In _specs
            spec.Release()
        Next
        _specs.Clear()
    End Sub

End Class
