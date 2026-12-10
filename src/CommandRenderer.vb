Imports System.Drawing.Drawing2D

''' <summary>
''' Paints the command row (BUTTONS section 3): a modest rounded rectangle with a 1 unit border, a neutral control
''' face, hover, pressed and keyboard-focus states from <see cref="Palette"/>, the glyph before the caption, and a
''' trailing marker on a menu. Geometry comes from the <see cref="UiMetrics"/> the owning <see cref="CommandRow"/>
''' resolved, so nothing here is a fixed size. Items that carry no <see cref="CommandSpec"/> (the entries of the
''' Sort menu) keep the stock layout and take only the palette.
''' </summary>
Friend NotInheritable Class CommandRenderer
    Inherits ToolStripProfessionalRenderer

    Friend Property Metrics As UiMetrics

    Friend Sub New()
        MyBase.New()
        RoundedEdges = False
    End Sub

    Protected Overrides Sub OnRenderToolStripBackground(e As ToolStripRenderEventArgs)
        Dim raised = TypeOf e.ToolStrip Is ToolStripDropDown
        Using brush As New SolidBrush(If(raised, Palette.Raised, Palette.Window))
            e.Graphics.FillRectangle(brush, e.AffectedBounds)
        End Using
    End Sub

    Protected Overrides Sub OnRenderToolStripBorder(e As ToolStripRenderEventArgs)
        If Not TypeOf e.ToolStrip Is ToolStripDropDown Then Return
        Using pen As New Pen(Palette.Border)
            e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1)
        End Using
    End Sub

    Protected Overrides Sub OnRenderImageMargin(e As ToolStripRenderEventArgs)
    End Sub

    Protected Overrides Sub OnRenderButtonBackground(e As ToolStripItemRenderEventArgs)
        PaintCommand(e.Graphics, e.Item)
    End Sub

    Protected Overrides Sub OnRenderDropDownButtonBackground(e As ToolStripItemRenderEventArgs)
        PaintCommand(e.Graphics, e.Item)
    End Sub

    Protected Overrides Sub OnRenderMenuItemBackground(e As ToolStripItemRenderEventArgs)
        If Not (e.Item.Selected AndAlso e.Item.Enabled) Then Return
        Using brush As New SolidBrush(Palette.ControlHover)
            e.Graphics.FillRectangle(brush, New Rectangle(Point.Empty, e.Item.Size))
        End Using
    End Sub

    Protected Overrides Sub OnRenderItemText(e As ToolStripItemTextRenderEventArgs)
        If TypeOf e.Item.Tag Is CommandSpec Then Return
        e.TextColor = If(e.Item.Enabled, Palette.Ink, Palette.InkDisabled)
        MyBase.OnRenderItemText(e)
    End Sub

    Protected Overrides Sub OnRenderItemImage(e As ToolStripItemImageRenderEventArgs)
        If TypeOf e.Item.Tag Is CommandSpec Then Return
        MyBase.OnRenderItemImage(e)
    End Sub

    Protected Overrides Sub OnRenderArrow(e As ToolStripArrowRenderEventArgs)
        If TypeOf e.Item.Tag Is CommandSpec Then Return
        e.ArrowColor = If(e.Item.Enabled, Palette.Ink, Palette.InkDisabled)
        MyBase.OnRenderArrow(e)
    End Sub

    Private Sub PaintCommand(g As Graphics, item As ToolStripItem)
        Dim spec = TryCast(item.Tag, CommandSpec)
        If spec Is Nothing OrElse Metrics Is Nothing Then Return
        Dim m = Metrics

        Dim face = If(Not item.Enabled, Palette.Control,
                      If(item.Pressed, Palette.ControlPressed, If(item.Selected, Palette.ControlHover, Palette.Control)))
        Dim bounds = New Rectangle(0, 0, item.Width - 1, item.Height - 1)
        g.SmoothingMode = SmoothingMode.AntiAlias
        Using path = RoundedRect(bounds, m.Radius), fill As New SolidBrush(face), pen As New Pen(Palette.Border, m.Border)
            g.FillPath(fill, path)
            g.DrawPath(pen, path)
        End Using

        ' The strip has the keyboard focus and this is its current item: a ring that does not depend on the fill.
        If item.Enabled AndAlso item.Selected AndAlso item.Owner IsNot Nothing AndAlso item.Owner.Focused Then
            Dim ring = Rectangle.Inflate(bounds, -1, -1)
            Using path = RoundedRect(ring, Math.Max(m.Radius - 1, 0)), pen As New Pen(Palette.Accent, Math.Max(m.Border * 2, 2))
                g.DrawPath(pen, path)
            End Using
        End If

        Dim glyph = If(item.Enabled, spec.Normal, spec.Disabled)
        Dim glyphY = (item.Height - glyph.Height) \ 2
        If item.DisplayStyle = ToolStripItemDisplayStyle.Image OrElse String.IsNullOrEmpty(item.Text) Then
            g.DrawImageUnscaled(glyph, (item.Width - glyph.Width) \ 2, glyphY)
            Return
        End If

        g.DrawImageUnscaled(glyph, m.PadX, glyphY)
        Dim textLeft = m.PadX + glyph.Width + m.GlyphGap
        Dim textRight = item.Width - m.PadX - If(spec.IsMenu, m.GlyphGap + glyph.Width, 0)
        Dim ink = If(item.Enabled, Palette.Ink, Palette.InkDisabled)
        TextRenderer.DrawText(g, item.Text, item.Font, New Rectangle(textLeft, 0, Math.Max(textRight - textLeft, 1), item.Height),
                              ink, CommandRow.TextFlags Or TextFormatFlags.Left Or TextFormatFlags.VerticalCenter)
        If spec.IsMenu Then
            Dim marker = If(item.Enabled, spec.Marker, spec.MarkerDisabled)
            g.DrawImageUnscaled(marker, item.Width - m.PadX - marker.Width, (item.Height - marker.Height) \ 2)
        End If
    End Sub

    Private Shared Function RoundedRect(r As Rectangle, radius As Integer) As GraphicsPath
        Dim path As New GraphicsPath()
        Dim d = Math.Max(radius, 0) * 2
        If d = 0 Then
            path.AddRectangle(r)
            Return path
        End If
        path.AddArc(r.X, r.Y, d, d, 180, 90)
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90)
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90)
        path.CloseFigure()
        Return path
    End Function

End Class
