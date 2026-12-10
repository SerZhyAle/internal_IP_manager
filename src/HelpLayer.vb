Imports System.Drawing.Drawing2D

''' <summary>
''' The help layer of CONTEXT-HELP rule 6: a read-only picture of the window with a numbered pin on each
''' explained element, and a panel that lists the elements, each with a marker button for Tab and the mouse.
''' It is a modal window owned by the host, so it activates nothing in the host, the host stays open behind it
''' (a settings dialog stays answerable once the layer closes), and closing it returns the focus to where it
''' was. Esc, F1, or a click outside a pin or the panel close it. It reads no data and makes no request.
''' </summary>
Friend NotInheritable Class HelpLayer
    Inherits Form

    Private Const PinDiameter As Integer = 22
    Private Const MarkerSize As Integer = 24
    Private Const MinOverlayHeight As Integer = 200
    Private Const ExtensionHeight As Integer = 340
    Private Const DetailHeight As Integer = 96
    Private Const Gap As Integer = 12
    Private Const TextMargin As Integer = 8

    Private NotInheritable Class PinInfo
        Friend Number As Integer
        Friend Element As HelpElement
        Friend Center As Point
        Friend Outline As Rectangle
        Friend Visible As Boolean
        Friend Marker As Button
    End Class

    Private ReadOnly _snapshot As Bitmap
    Private ReadOnly _clientOrigin As Point
    Private ReadOnly _pins As New List(Of PinInfo)()
    Private ReadOnly _boldFont As Font
    Private ReadOnly _body As New Panel()
    Private ReadOnly _detail As New Label()
    Private _selected As PinInfo
    Private _scrollTarget As PinInfo

    Friend Sub New(host As Form, surface As HelpSurface, anchorKey As String)
        Me.Text = surface.Name & " - Help"
        Me.Font = host.Font
        Me.FormBorderStyle = FormBorderStyle.None
        Me.ShowInTaskbar = False
        Me.StartPosition = FormStartPosition.Manual
        Me.AutoScaleMode = AutoScaleMode.None
        Me.DoubleBuffered = True
        Me.BackColor = Palette.Scrim
        _boldFont = New Font(Me.Font, FontStyle.Bold)
        _snapshot = TakeSnapshot(host)

        Dim elements = HelpContent.ElementsOf(surface.Id)
        For i = 0 To elements.Count - 1
            _pins.Add(New PinInfo With {.Number = i + 1, .Element = elements(i)})
        Next

        Dim client = host.ClientSize
        Dim pinBottom = 0
        For Each info In _pins
            Dim r = ElementBounds(host, info.Element.Key)
            If r.IsEmpty Then Continue For
            info.Center = PinCenter(r, client)
            info.Outline = r
            info.Visible = True
            pinBottom = Math.Max(pinBottom, info.Center.Y + PinDiameter \ 2)
        Next

        Dim clientScreen = host.RectangleToScreen(host.ClientRectangle)
        Dim panelWidth = Math.Max(Math.Min(client.Width - 2 * Gap, 520), 200)
        Dim overlayTop = pinBottom + Gap \ 2
        Dim extraTop = 0
        Dim extraBottom = 0
        Dim panelRect As Rectangle
        If client.Height - overlayTop - Gap >= MinOverlayHeight Then
            panelRect = New Rectangle(Gap, overlayTop, panelWidth, client.Height - overlayTop - Gap)
        Else
            Dim area = Screen.FromControl(host).WorkingArea
            If area.Bottom - clientScreen.Bottom >= ExtensionHeight + Gap Then
                extraBottom = ExtensionHeight + Gap
                panelRect = New Rectangle(Gap, client.Height + Gap \ 2, panelWidth, ExtensionHeight)
            ElseIf clientScreen.Top - area.Top >= ExtensionHeight + Gap Then
                extraTop = ExtensionHeight + Gap
                panelRect = New Rectangle(Gap, Gap \ 2, panelWidth, ExtensionHeight)
            Else
                panelRect = New Rectangle(Gap, overlayTop, panelWidth, Math.Max(client.Height - overlayTop - Gap, 80))
            End If
        End If

        _clientOrigin = New Point(0, extraTop)
        For Each info In _pins
            info.Center = New Point(info.Center.X, info.Center.Y + extraTop)
            info.Outline = New Rectangle(info.Outline.X, info.Outline.Y + extraTop, info.Outline.Width, info.Outline.Height)
        Next
        Me.Bounds = New Rectangle(clientScreen.Left, clientScreen.Top - extraTop, client.Width, client.Height + extraTop + extraBottom)

        BuildPanel(surface, panelRect)
        Dim anchor = If(anchorKey = "", Nothing, _pins.FirstOrDefault(Function(p) p.Element.Key = anchorKey))
        _scrollTarget = anchor
        Dim first = If(anchor, _pins.FirstOrDefault())
        If first IsNot Nothing Then
            SelectPin(first)
            Me.ActiveControl = first.Marker
        End If
    End Sub

    Private Sub BuildPanel(surface As HelpSurface, panelRect As Rectangle)
        Dim card As New Panel With {
            .Bounds = panelRect,
            .BackColor = Palette.Window,
            .BorderStyle = BorderStyle.FixedSingle
        }
        Dim inner = card.ClientSize
        Dim detailHeight = Math.Min(DetailHeight, inner.Height \ 2)
        _body.SetBounds(0, 0, inner.Width, inner.Height - detailHeight)
        _body.AutoScroll = True
        _detail.SetBounds(0, _body.Bottom, inner.Width, detailHeight)
        _detail.AutoSize = False
        _detail.UseMnemonic = False
        _detail.Padding = New Padding(TextMargin)
        _detail.BackColor = Palette.Raised
        card.Controls.Add(_body)
        card.Controls.Add(_detail)
        Me.Controls.Add(card)
        Theme.Apply(card)

        Dim width = _body.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2 * TextMargin
        Dim y = TextMargin
        Dim productName = HelpMap.ProductName()
        Dim headingHasProduct = Not String.IsNullOrEmpty(productName) AndAlso
                                surface.Name.IndexOf(productName, StringComparison.OrdinalIgnoreCase) >= 0
        Dim headerMark = ProductIdentity.HeaderMark(If(headingHasProduct, Nothing, productName))
        y = AddText(surface.Name, y, width, _boldFont, artwork:=headerMark, artworkSize:=_boldFont.Height) + 4
        y = AddText(HelpContent.Purpose(surface.Id), y, width, Me.Font) + 8
        y = AddText(HelpContent.OrderHeading(surface.Id), y, width, _boldFont) + 2
        Dim lines = HelpContent.OrderLines(surface.Id)
        For i = 0 To lines.Length - 1
            Dim prefix = If(HelpContent.Numbered(surface.Id), $"{i + 1}. ", "- ")
            y = AddText(prefix & lines(i), y, width, Me.Font) + 2
        Next
        y = AddText("Elements - Tab or point to a number for the full text", y + 8, width, _boldFont) + 4
        For Each info In _pins
            y = AddElementRow(info, y, width)
        Next
    End Sub

    ''' <summary>Adds a wrapped text block to the panel body and returns the y below it.</summary>
    Private Function AddText(text As String, y As Integer, width As Integer, textFont As Font,
                             Optional left As Integer = TextMargin, Optional artwork As PictureBox = Nothing,
                             Optional artworkSize As Integer = 0) As Integer
        If artwork IsNot Nothing Then
            artwork.SetBounds(left, y + 3, artworkSize, artworkSize)
            _body.Controls.Add(artwork)
            left += artworkSize + TextMargin
            width -= artworkSize + TextMargin
        End If
        Dim measured = TextRenderer.MeasureText(text, textFont, New Size(width - 6, Integer.MaxValue), TextFormatFlags.WordBreak)
        Dim lbl As New Label With {
            .AutoSize = False,
            .UseMnemonic = False,
            .Font = textFont,
            .Text = text,
            .Bounds = New Rectangle(left, y, width, measured.Height + 6)
        }
        _body.Controls.Add(lbl)
        Return If(artwork Is Nothing, lbl.Bottom, Math.Max(lbl.Bottom, artwork.Bottom))
    End Function

    Private Function AddElementRow(info As PinInfo, y As Integer, width As Integer) As Integer
        Dim marker As New Button With {
            .Text = info.Number.ToString(),
            .Bounds = New Rectangle(TextMargin, y, MarkerSize, MarkerSize),
            .FlatStyle = FlatStyle.Flat,
            .BackColor = Palette.Accent,
            .ForeColor = Palette.PlateText,
            .UseVisualStyleBackColor = False,
            .TabStop = True,
            .TabIndex = info.Number,
            .AccessibleName = $"{info.Number}. {info.Element.Name}",
            .AccessibleDescription = info.Element.Summary & " " & info.Element.Detail
        }
        marker.FlatAppearance.BorderSize = 0
        marker.Padding = New Padding(0)
        Using circle As New GraphicsPath()
            circle.AddEllipse(0, 0, MarkerSize, MarkerSize)
            marker.Region = New Region(circle)
        End Using
        AddHandler marker.GotFocus, Sub(sender, e) SelectPin(info)
        AddHandler marker.MouseEnter, Sub(sender, e) SelectPin(info)
        AddHandler marker.Click, Sub(sender, e) SelectPin(info)
        info.Marker = marker
        _body.Controls.Add(marker)

        Dim textLeft = TextMargin + MarkerSize + 6
        Dim glyphId = CommandGlyphs.ForControl(info.Element.Key)
        Dim glyph As PictureBox = Nothing
        Dim glyphSize = Me.Font.Height
        If glyphId IsNot Nothing Then glyph = ProductIdentity.Decoration(SvgGlyph.Render(glyphId, glyphSize, Palette.Ink))
        Dim bottom = AddText(info.Element.Name & " - " & info.Element.Summary, y + 3, width - MarkerSize - 6,
                             Me.Font, textLeft, glyph, glyphSize)
        Return Math.Max(bottom, marker.Bottom) + 4
    End Function

    Private Sub SelectPin(info As PinInfo)
        If info Is _selected Then Return
        _selected = info
        For Each p In _pins
            If p.Marker IsNot Nothing Then p.Marker.BackColor = If(p Is info, Palette.StateWarning, Palette.Accent)
        Next
        _detail.Text = $"{info.Number}. {info.Element.Name}" & Environment.NewLine & info.Element.Detail
        Invalidate()
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        If _scrollTarget IsNot Nothing Then _body.ScrollControlIntoView(_scrollTarget.Marker)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim g = e.Graphics
        Dim clientRect = New Rectangle(_clientOrigin, _snapshot.Size)
        g.DrawImage(_snapshot, clientRect)
        Using scrim As New SolidBrush(Color.FromArgb(120, Palette.Scrim))
            g.FillRectangle(scrim, clientRect)
        End Using
        g.SmoothingMode = SmoothingMode.AntiAlias
        For Each info In _pins
            If info.Visible Then DrawPin(g, info)
        Next
    End Sub

    Private Sub DrawPin(g As Graphics, info As PinInfo)
        Dim isSelected = info Is _selected
        Dim half = PinDiameter \ 2
        Dim circle As New Rectangle(info.Center.X - half, info.Center.Y - half, PinDiameter, PinDiameter)
        If isSelected Then
            Using pen As New Pen(Palette.StateWarning, 2)
                g.DrawRectangle(pen, info.Outline)
            End Using
        End If
        Using brush As New SolidBrush(If(isSelected, Palette.StateWarning, Palette.Accent))
            g.FillEllipse(brush, circle)
        End Using
        TextRenderer.DrawText(g, info.Number.ToString(), _boldFont, circle, Palette.PlateText,
                              TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        Dim radius = PinDiameter / 2.0
        Dim hit = _pins.FirstOrDefault(Function(p) p.Visible AndAlso
                                           (p.Center.X - e.X) ^ 2 + (p.Center.Y - e.Y) ^ 2 <= radius ^ 2)
        If hit Is Nothing Then
            Close()
        Else
            SelectPin(hit)
            hit.Marker.Focus()
        End If
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.Escape OrElse keyData = Keys.F1 Then
            Close()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _snapshot.Dispose()
            _boldFont.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    ''' <summary>
    ''' A picture of the host's client area, built control by control from the bottom of the z-order up, so the
    ''' layer shows the window as it is now (disabled and busy states included) without touching it.
    ''' </summary>
    Private Shared Function TakeSnapshot(host As Form) As Bitmap
        Dim bmp As New Bitmap(Math.Max(host.ClientSize.Width, 1), Math.Max(host.ClientSize.Height, 1))
        Using g = Graphics.FromImage(bmp)
            g.Clear(host.BackColor)
        End Using
        For i = host.Controls.Count - 1 To 0 Step -1
            Dim c = host.Controls(i)
            If Not c.Visible OrElse c.Width <= 0 OrElse c.Height <= 0 Then Continue For
            Try
                c.DrawToBitmap(bmp, c.Bounds)
            Catch ex As ArgumentException
                Debug.WriteLine($"Help: could not draw {c.Name} into the layer: {ex.Message}")
            End Try
        Next
        Return bmp
    End Function

    Private Shared Iterator Function Descendants(parent As Control) As IEnumerable(Of Control)
        For Each c As Control In parent.Controls
            Yield c
            For Each d In Descendants(c)
                Yield d
            Next
        Next
    End Function

    ''' <summary>
    ''' Bounds of an element in host client coordinates, read from the live control tree: a control, a tool-strip
    ''' item or a grid column header. Empty when the element is not shown now (for example an item that moved into
    ''' the overflow menu), so it gets no pin but keeps its row in the panel.
    ''' </summary>
    Private Shared Function ElementBounds(host As Form, key As String) As Rectangle
        Dim onScreen = Rectangle.Empty
        Dim ctl = Descendants(host).FirstOrDefault(Function(c) c.Name = key)
        If ctl IsNot Nothing Then
            If ctl.Visible AndAlso ctl.Parent IsNot Nothing Then onScreen = ctl.Parent.RectangleToScreen(ctl.Bounds)
        Else
            For Each strip In Descendants(host).OfType(Of ToolStrip)()
                Dim item = strip.Items.Cast(Of ToolStripItem)().FirstOrDefault(Function(i) i.Name = key)
                If item IsNot Nothing AndAlso item.Available AndAlso Not item.IsOnOverflow Then
                    onScreen = strip.RectangleToScreen(item.Bounds)
                    Exit For
                End If
            Next
            If onScreen.IsEmpty Then
                For Each grid In Descendants(host).OfType(Of DataGridView)()
                    If Not grid.Columns.Contains(key) Then Continue For
                    Dim header = grid.GetCellDisplayRectangle(grid.Columns(key).Index, -1, False)
                    If header.Width > 0 AndAlso header.Height > 0 Then
                        onScreen = grid.RectangleToScreen(header)
                        Exit For
                    End If
                Next
            End If
        End If
        If onScreen.IsEmpty Then Return Rectangle.Empty
        Return host.RectangleToClient(onScreen)
    End Function

    ''' <summary>A pin sits just below a small element and at the right edge of a tall one, clear of the element's own text.</summary>
    Private Shared Function PinCenter(r As Rectangle, client As Size) As Point
        Dim half = PinDiameter \ 2
        Dim x As Integer
        Dim y As Integer
        If r.Height <= 48 Then
            x = r.Left + r.Width \ 2
            y = r.Bottom + half + 2
        Else
            x = r.Right - half - 4
            y = r.Top + r.Height \ 2
        End If
        x = Math.Max(half, Math.Min(client.Width - half, x))
        y = Math.Max(half, Math.Min(client.Height - half, y))
        Return New Point(x, y)
    End Function

End Class
