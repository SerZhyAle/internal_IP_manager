''' <summary>
''' The one resolver of CONTEXT-HELP rule 17: every F1 handler and every help button calls Ask, which reads
''' the help map and shows the layer; no window carries help code of its own. F1 is handled at the window
''' (KeyPreview), never registered system-wide, and the key and the button always give the same answer.
''' </summary>
Friend Module HelpAsk

    ''' <summary>Name of the help button on every surface; the layer finds the button's bounds by it.</summary>
    Friend Const ButtonKey As String = "helpButton"
    Friend Const ButtonText As String = "Help (F1)"
    Friend Const ButtonCaption As String = "Help"

    ''' <summary>Adds F1 and the help item at the end of a window's command row; the row paints its glyph.</summary>
    Friend Sub AttachToolbar(host As Form, surfaceId As String, strip As ToolStrip)
        HookKey(host, surfaceId)
        Dim item As New ToolStripButton With {
            .Name = ButtonKey,
            .Text = ButtonCaption,
            .DisplayStyle = ToolStripItemDisplayStyle.Image,
            .ToolTipText = ButtonText,
            .AccessibleName = ButtonText
        }
        AddHandler item.Click, Sub(sender, e) Ask(host, surfaceId, "")
        strip.Items.Add(item)
    End Sub

    ''' <summary>
    ''' Adds F1 and an icon-only help button docked at the trailing end of a dialog's first row (the given parent).
    ''' The caller sizes it with <see cref="SizeCorner"/> from its tokens, again after a DPI or theme change.
    ''' </summary>
    Friend Function AttachCorner(host As Form, surfaceId As String, parent As Control) As Button
        HookKey(host, surfaceId)
        Dim tip As New ToolTip()
        Dim helpBtn As New Button With {
            .Name = ButtonKey,
            .Dock = DockStyle.Right,
            .AccessibleName = ButtonText
        }
        tip.SetToolTip(helpBtn, ButtonText)
        AddHandler helpBtn.Click, Sub(sender, e) Ask(host, surfaceId, "")
        AddHandler host.Disposed, Sub(sender, e)
                                      helpBtn.Image?.Dispose()
                                      tip.Dispose()
                                  End Sub
        parent.Controls.Add(helpBtn)
        Return helpBtn
    End Function

    ''' <summary>
    ''' Gives a corner help button the window's target size and a glyph in the current ink. Under Touch profile
    ''' (BUTTONS section 11 item F route 1), shows the visible caption beside the glyph.
    ''' </summary>
    Friend Sub SizeCorner(helpBtn As Button, m As UiMetrics, Optional textFont As Font = Nothing)
        Dim previous = helpBtn.Image
        helpBtn.Image = SvgGlyph.Render(CommandGlyphs.ForControl(ButtonKey), m.Glyph, Palette.Ink)
        previous?.Dispose()
        If textFont IsNot Nothing Then helpBtn.Font = textFont
        helpBtn.AccessibleName = ButtonText
        helpBtn.Padding = Padding.Empty
        helpBtn.ImageAlign = ContentAlignment.MiddleCenter
        If m.IsTouch Then
            helpBtn.Text = ButtonCaption
            helpBtn.TextImageRelation = TextImageRelation.ImageBeforeText
            helpBtn.TextAlign = ContentAlignment.MiddleCenter
            Dim captionWidth = TextRenderer.MeasureText(helpBtn.Text, helpBtn.Font,
                                                        New Size(Integer.MaxValue, Integer.MaxValue),
                                                        CommandRow.TextFlags).Width
            helpBtn.Size = New Size(Math.Max(m.Target, 2 * m.PadX + m.Glyph + m.GlyphGap + captionWidth), m.Target)
        Else
            helpBtn.Text = ""
            helpBtn.TextImageRelation = TextImageRelation.Overlay
            helpBtn.Size = New Size(m.Target, m.Target)
        End If
    End Sub

    ''' <summary>Resolves a surface to its help and shows it; an unmapped or non-layer surface shows nothing.</summary>
    Friend Sub Ask(host As Form, surfaceId As String, elementKey As String)
        Dim row = HelpMap.Find(surfaceId)
        If row Is Nothing OrElse row.Kind <> "layer" Then
            Debug.WriteLine($"Help: surface '{surfaceId}' has no layer in the help map")
            Return
        End If
        Using layer As New HelpLayer(host, row, elementKey)
            layer.ShowDialog(host)
        End Using
    End Sub

    Private Sub HookKey(host As Form, surfaceId As String)
        host.KeyPreview = True
        AddHandler host.KeyDown, Sub(sender, e)
                                     If e.KeyCode <> Keys.F1 OrElse e.Control OrElse e.Alt OrElse e.Shift Then Return
                                     e.Handled = True
                                     e.SuppressKeyPress = True
                                     Ask(host, surfaceId, FocusedKey(host))
                                 End Sub
    End Sub

    ''' <summary>
    ''' The element that has the focus, so F1 opens the layer at its entry (CONTEXT-HELP rule 3). Empty for the help
    ''' button itself and for anything without an entry: the layer then opens at the top.
    ''' </summary>
    Private Function FocusedKey(host As Form) As String
        Dim focused = host.ActiveControl
        If focused Is Nothing OrElse focused.Name = ButtonKey Then Return ""
        Dim strip = TryCast(focused, ToolStrip)
        If strip IsNot Nothing Then
            Dim item = strip.Items.Cast(Of ToolStripItem)().FirstOrDefault(Function(i) i.Selected)
            Return If(item Is Nothing OrElse item.Name = ButtonKey, "", item.Name)
        End If
        Return focused.Name
    End Function

End Module
