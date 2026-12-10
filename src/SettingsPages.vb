''' <summary>One entry of a settings drop-down: the stored value and the caption the user reads.</summary>
Friend NotInheritable Class SettingChoice
    Friend ReadOnly Value As String
    Friend ReadOnly Caption As String

    Friend Sub New(value As String, caption As String)
        Me.Value = value
        Me.Caption = caption
    End Sub

    Public Overrides Function ToString() As String
        Return Caption
    End Function
End Class

''' <summary>A destination of the settings window: its id, the title shown above it and the panel that holds it.</summary>
Friend NotInheritable Class SettingsPage
    Friend ReadOnly Id As String
    Friend ReadOnly Title As String
    Friend ReadOnly Panel As Panel
    ''' <summary>Set once the page was shown in this window, so the next switch to it is timed as warm.</summary>
    Friend Visited As Boolean

    Friend Sub New(id As String, title As String, panel As Panel)
        Me.Id = id
        Me.Title = title
        Me.Panel = panel
    End Sub
End Class

''' <summary>
''' The General and Router pages of the settings window. Every control is built once, before the window is first
''' shown, and a page switch only changes which panel is visible, so a switch never builds, loads or waits on
''' anything (SETTINGS-NAVIGATION, complete frames). The pages hold no network or file work. Each page is one topic
''' laid out in plain rows; General separates its two groups with plain headings rather than collapsible groups.
''' The designer's range label and box are moved onto the General page, so their names and the validator stay.
''' </summary>
Friend NotInheritable Class SettingsPages

    Friend Const GeneralId As String = "general"
    Friend Const RouterId As String = "router"

    Friend ReadOnly General As SettingsPage
    Friend ReadOnly Router As SettingsPage

    Friend ReadOnly ThemeBox As ComboBox
    Friend ReadOnly LanguageBox As ComboBox
    Friend ReadOnly InputBox As ComboBox
    Friend ReadOnly InterfaceSizeBox As ComboBox
    Friend ReadOnly TextSizeBox As ComboBox
    Friend ReadOnly IpRangeBox As TextBox
    Friend ReadOnly RouterHostBox As TextBox
    Friend ReadOnly RouterUserBox As TextBox
    Friend ReadOnly RouterPasswordBox As TextBox

    Private ReadOnly _tables As New List(Of TableLayoutPanel)
    Private ReadOnly _headings As New List(Of Label)
    Private ReadOnly _fields As New List(Of Control)

    Friend Sub New(rangeLabel As Label, rangeBox As TextBox, savedInterfaceSize As String)
        ThemeBox = Choices("cboTheme", "Theme",
                           New SettingChoice("System", "System"),
                           New SettingChoice("Light", "Light"),
                           New SettingChoice("Dark", "Dark"))
        LanguageBox = Choices("cboLanguage", "Language",
                              New SettingChoice("en", "English"))
        InputBox = Choices("cboInputProfile", "Input",
                           New SettingChoice("Pointer", "Mouse and keyboard"),
                           New SettingChoice("Touch", "Touch"))
        Dim sizes As New List(Of SettingChoice)
        ' Compact is offered only to a settings file that already holds it, so opening the window never changes it.
        If savedInterfaceSize = "Compact" Then sizes.Add(New SettingChoice("Compact", "Compact"))
        sizes.AddRange({New SettingChoice("Normal", "Normal"), New SettingChoice("Large", "Large"),
                        New SettingChoice("VeryLarge", "Very large")})
        InterfaceSizeBox = Choices("cboInterfaceSize", "Interface size", sizes.ToArray())
        TextSizeBox = Choices("cboTextSize", "Text size",
                              New SettingChoice("Normal", "Normal"),
                              New SettingChoice("Large", "Large"),
                              New SettingChoice("VeryLarge", "Very large"))

        IpRangeBox = rangeBox
        RouterHostBox = Field("txtRouterHost", "Router", False)
        RouterUserBox = Field("txtRouterUser", "Login", False)
        RouterPasswordBox = Field("txtRouterPassword", "Password", True)

        Dim generalTable = NewTable()
        AddHeading(generalTable, "Appearance")
        AddRow(generalTable, "Theme:", ThemeBox)
        AddRow(generalTable, "Language:", LanguageBox)
        AddRow(generalTable, "Input:", InputBox)
        AddRow(generalTable, "Interface size:", InterfaceSizeBox)
        AddRow(generalTable, "Text size:", TextSizeBox)
        AddHeading(generalTable, "Scanning")
        rangeLabel.AutoSize = True
        AddRow(generalTable, rangeLabel, rangeBox)
        General = New SettingsPage(GeneralId, "General", NewPage("pnlGeneralPage", generalTable))

        Dim routerTable = NewTable()
        AddRow(routerTable, "Router:", RouterHostBox)
        AddRow(routerTable, "Login:", RouterUserBox)
        AddRow(routerTable, "Password:", RouterPasswordBox)
        Router = New SettingsPage(RouterId, "Router", NewPage("pnlRouterPage", routerTable))
    End Sub

    ''' <summary>Row heights reach the window's target, fields share one width that fits the longest value.</summary>
    Friend Sub ApplyMetrics(m As UiMetrics, textFont As Font)
        Dim headingFont = UiTokens.Bold(textFont)
        Dim lineHeight = TextRenderer.MeasureText("Ag", textFont).Height
        Dim rowHeight = Math.Max(m.Target, lineHeight + m.Gap)

        Dim longest = TextRenderer.MeasureText("000.000.000.000-000", textFont).Width
        For Each fieldControl In _fields
            Dim combo = TryCast(fieldControl, ComboBox)
            If combo Is Nothing Then Continue For
            For Each choice In combo.Items
                longest = Math.Max(longest, TextRenderer.MeasureText(choice.ToString(), textFont).Width + m.Glyph)
            Next
        Next
        Dim fieldWidth = Math.Max(longest + 2 * m.PadX, 7 * m.Target)

        For Each fieldControl In _fields
            fieldControl.Font = textFont
            fieldControl.Width = fieldWidth
            fieldControl.Margin = New Padding(0, 0, 0, 0)
            Dim combo = TryCast(fieldControl, ComboBox)
            If combo IsNot Nothing Then combo.ItemHeight = Math.Max(lineHeight, combo.ItemHeight)
        Next
        For Each heading In _headings
            heading.Font = headingFont
            heading.Margin = New Padding(0, m.GroupGap \ 2, 0, m.Gap \ 2)
        Next
        For Each table In _tables
            table.SuspendLayout()
            table.Font = textFont
            table.Padding = New Padding(m.GroupGap, m.Gap, m.GroupGap, m.Gap)
            For i = 0 To table.RowStyles.Count - 1
                Dim isHeading = table.GetControlFromPosition(0, i) IsNot Nothing AndAlso
                                _headings.Contains(TryCast(table.GetControlFromPosition(0, i), Label))
                table.RowStyles(i) = If(isHeading, New RowStyle(SizeType.AutoSize),
                                        New RowStyle(SizeType.Absolute, rowHeight + m.Gap))
            Next
            For Each c As Control In table.Controls
                If TypeOf c Is Label AndAlso Not _headings.Contains(DirectCast(c, Label)) Then
                    c.Margin = New Padding(0, 0, m.Gap * 2, 0)
                End If
            Next
            table.ResumeLayout(True)
        Next
    End Sub

    ''' <summary>The size a page needs at the current metrics, so the window can fit its largest page once.</summary>
    Friend Shared Function PreferredSize(page As SettingsPage) As Size
        Dim content = page.Panel.Controls.Cast(Of Control)().FirstOrDefault()
        If content Is Nothing Then Return Size.Empty
        Return content.GetPreferredSize(Size.Empty)
    End Function

    Friend Shared Sub SelectValue(box As ComboBox, value As String)
        For i = 0 To box.Items.Count - 1
            If DirectCast(box.Items(i), SettingChoice).Value = value Then
                box.SelectedIndex = i
                Return
            End If
        Next
        ' An unknown stored value shows the first choice, which is each setting's default.
        If box.Items.Count > 0 Then box.SelectedIndex = 0
    End Sub

    Friend Shared Function ValueOf(box As ComboBox) As String
        Dim choice = TryCast(box.SelectedItem, SettingChoice)
        Return If(choice Is Nothing, "", choice.Value)
    End Function

    Private Function Choices(name As String, accessibleName As String, ParamArray items As SettingChoice()) As ComboBox
        Dim box As New ComboBox With {.Name = name, .AccessibleName = accessibleName, .DropDownStyle = ComboBoxStyle.DropDownList}
        box.Items.AddRange(items)
        _fields.Add(box)
        Return box
    End Function

    Private Function Field(name As String, accessibleName As String, secret As Boolean) As TextBox
        Dim box As New TextBox With {.Name = name, .AccessibleName = accessibleName, .UseSystemPasswordChar = secret}
        _fields.Add(box)
        Return box
    End Function

    Private Function NewTable() As TableLayoutPanel
        Dim table As New TableLayoutPanel With {
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .ColumnCount = 2,
            .RowCount = 0,
            .Dock = DockStyle.Top
        }
        table.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        table.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        _tables.Add(table)
        Return table
    End Function

    Private Sub AddHeading(table As TableLayoutPanel, text As String)
        Dim heading As New Label With {.AutoSize = True, .Text = text, .Anchor = AnchorStyles.Left}
        _headings.Add(heading)
        Dim row = table.RowCount
        table.RowCount += 1
        table.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        table.Controls.Add(heading, 0, row)
        table.SetColumnSpan(heading, 2)
    End Sub

    Private Sub AddRow(table As TableLayoutPanel, caption As String, field As Control)
        AddRow(table, New Label With {.AutoSize = True, .Text = caption}, field)
    End Sub

    Private Sub AddRow(table As TableLayoutPanel, caption As Label, field As Control)
        caption.Anchor = AnchorStyles.Left
        field.Anchor = AnchorStyles.Left
        If Not _fields.Contains(field) Then _fields.Add(field)
        Dim row = table.RowCount
        table.RowCount += 1
        table.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        table.Controls.Add(caption, 0, row)
        table.Controls.Add(field, 1, row)
        field.TabIndex = row
    End Sub

    Private Shared Function NewPage(name As String, content As Control) As Panel
        Dim page As New Panel With {.Name = name, .Dock = DockStyle.Fill, .AutoScroll = True, .Visible = False}
        page.Controls.Add(content)
        Return page
    End Function

End Class
