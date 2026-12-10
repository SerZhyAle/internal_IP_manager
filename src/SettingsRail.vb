''' <summary>One destination of the settings rail: a page id, its short caption and its ICON-SET meaning.</summary>
Friend NotInheritable Class RailDestination
    Friend ReadOnly Id As String
    Friend ReadOnly Caption As String
    Friend ReadOnly GlyphId As String

    Friend Sub New(id As String, caption As String, glyphId As String)
        Me.Id = id
        Me.Caption = caption
        Me.GlyphId = glyphId
    End Sub

    ''' <summary>The list box reads this for its accessible item names and type-ahead.</summary>
    Public Overrides Function ToString() As String
        Return Caption
    End Function
End Class

''' <summary>
''' The start-side page rail of SETTINGS-NAVIGATION 2.0: one level, short captions, one monochrome glyph per
''' destination (the permitted mono policy), always visible. It is a native list box drawn by its owner, so arrow
''' keys, type-ahead and the selected state reach keyboard and screen-reader users as the system provides them. The
''' selected row carries a non-colour cue as well as its fill: a start-side accent bar and a bold caption.
''' Selecting a row only raises <see cref="PageSelected"/>; the rail never edits or commits a value.
''' </summary>
Friend NotInheritable Class SettingsRail
    Inherits ListBox

    Friend Event PageSelected(pageId As String)

    Private ReadOnly _glyphs As New Dictionary(Of String, Bitmap)
    Private _metrics As UiMetrics
    Private _boldFont As Font

    Friend Sub New()
        Name = "lstSettingsRail"
        AccessibleName = "Settings pages"
        DrawMode = DrawMode.OwnerDrawFixed
        BorderStyle = BorderStyle.None
        IntegralHeight = False
        Dock = DockStyle.Left
        AddHandler Theme.Changed, AddressOf OnThemeChanged
    End Sub

    Friend Sub AddDestination(destination As RailDestination)
        Items.Add(destination)
    End Sub

    Friend ReadOnly Property SelectedId As String
        Get
            Dim d = TryCast(SelectedItem, RailDestination)
            Return If(d Is Nothing, "", d.Id)
        End Get
    End Property

    ''' <summary>Selects a destination by id; an unknown id selects the first, which is the main page.</summary>
    Friend Sub SelectId(pageId As String)
        Dim index = 0
        For i = 0 To Items.Count - 1
            If DirectCast(Items(i), RailDestination).Id = pageId Then index = i
        Next
        If Items.Count > 0 Then SelectedIndex = index
    End Sub

    ''' <summary>Row height, glyph size and width from the window's tokens; the width fits the longest caption.</summary>
    Friend Sub ApplyMetrics(m As UiMetrics, textFont As Font)
        _metrics = m
        Font = textFont
        _boldFont = UiTokens.Bold(textFont)
        Dim lineHeight = TextRenderer.MeasureText("Ag", _boldFont).Height
        ItemHeight = Math.Min(Math.Max(m.Target, lineHeight + m.Gap), 255)
        Dim widest = 0
        For Each d As RailDestination In Items
            widest = Math.Max(widest, TextRenderer.MeasureText(d.Caption, _boldFont).Width)
        Next
        Width = BarWidth(m) + m.PadX + m.Glyph + m.GlyphGap + widest + m.PadX
        RenderGlyphs()
        Invalidate()
    End Sub

    Protected Overrides Sub OnSelectedIndexChanged(e As EventArgs)
        MyBase.OnSelectedIndexChanged(e)
        Invalidate()
        If SelectedIndex >= 0 Then RaiseEvent PageSelected(SelectedId)
    End Sub

    Protected Overrides Sub OnDrawItem(e As DrawItemEventArgs)
        If e.Index < 0 OrElse e.Index >= Items.Count OrElse _metrics Is Nothing Then Return
        Dim d = DirectCast(Items(e.Index), RailDestination)
        Dim m = _metrics
        Dim selected = (e.State And DrawItemState.Selected) = DrawItemState.Selected
        Dim ink = If(selected, Palette.SelectedInk, Palette.Ink)

        Using back As New SolidBrush(If(selected, Palette.Selected, Palette.Raised))
            e.Graphics.FillRectangle(back, e.Bounds)
        End Using
        If selected Then
            Using bar As New SolidBrush(Palette.Accent)
                e.Graphics.FillRectangle(bar, New Rectangle(e.Bounds.Left, e.Bounds.Top, BarWidth(m), e.Bounds.Height))
            End Using
        End If

        Dim glyphLeft = e.Bounds.Left + BarWidth(m) + m.PadX
        Dim glyph As Bitmap = Nothing
        If _glyphs.TryGetValue(GlyphKey(d.GlyphId, selected), glyph) Then
            e.Graphics.DrawImageUnscaled(glyph, glyphLeft, e.Bounds.Top + (e.Bounds.Height - glyph.Height) \ 2)
        End If
        Dim textLeft = glyphLeft + m.Glyph + m.GlyphGap
        TextRenderer.DrawText(e.Graphics, d.Caption, If(selected, _boldFont, Font),
                              New Rectangle(textLeft, e.Bounds.Top, Math.Max(e.Bounds.Right - textLeft, 1), e.Bounds.Height),
                              ink, TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix Or TextFormatFlags.EndEllipsis)

        If (e.State And DrawItemState.Focus) = DrawItemState.Focus AndAlso Focused Then
            Using pen As New Pen(Palette.Accent, Math.Max(m.Border * 2, 2))
                e.Graphics.DrawRectangle(pen, Rectangle.Inflate(e.Bounds, -2, -2))
            End Using
        End If
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            RemoveHandler Theme.Changed, AddressOf OnThemeChanged
            ReleaseGlyphs()
        End If
        MyBase.Dispose(disposing)
    End Sub

    Private Sub OnThemeChanged()
        If _metrics Is Nothing Then Return
        RenderGlyphs()
        Invalidate()
    End Sub

    Private Sub RenderGlyphs()
        ReleaseGlyphs()
        For Each d As RailDestination In Items
            _glyphs(GlyphKey(d.GlyphId, False)) = SvgGlyph.Render(d.GlyphId, _metrics.Glyph, Palette.Ink)
            _glyphs(GlyphKey(d.GlyphId, True)) = SvgGlyph.Render(d.GlyphId, _metrics.Glyph, Palette.SelectedInk)
        Next
    End Sub

    Private Sub ReleaseGlyphs()
        For Each bmp In _glyphs.Values
            bmp.Dispose()
        Next
        _glyphs.Clear()
    End Sub

    Private Shared Function GlyphKey(glyphId As String, selected As Boolean) As String
        Return glyphId & If(selected, "|selected", "|normal")
    End Function

    Private Shared Function BarWidth(m As UiMetrics) As Integer
        Return Math.Max(m.Border * 3, 3)
    End Function

End Class
