''' <summary>
''' The one colour table (APP-STYLE rule 3): every role is a light and dark pair, and every read resolves through the
''' current theme, so switching the theme reaches whatever asks again. While the system is in a high-contrast theme
''' the surface and ink roles return system colours (WINDOWS-UI section 6, rule 5). Hue roles come from the shared
''' ICON-RENDER palette.json (accent, state.ok, state.warning, category.other; read 2026-11-12); surface, control and
''' text pairs are this product's own (APP-STYLE rule 4: the values are each product's own). Text roles measure at
''' least 4.5:1 on the surfaces they sit on; the harness reports the actual pairs. No literal colour belongs outside
''' this module.
''' </summary>
Friend Module Palette

    ''' <summary>A role that returns system colours in high contrast.</summary>
    Private Function Pick(light As Integer, dark As Integer, highContrast As Color) As Color
        If Theme.HighContrast Then Return highContrast
        Return Rgb(If(Theme.IsDark, dark, light))
    End Function

    ''' <summary>A hue role that keeps its identity in high contrast (a state mark, not text).</summary>
    Private Function Hue(light As Integer, dark As Integer) As Color
        Return Rgb(If(Theme.IsDark, dark, light))
    End Function

    Private Function Rgb(value As Integer) As Color
        Return Color.FromArgb(&HFF000000 Or value)
    End Function

    ''' <summary>surface.window</summary>
    Friend ReadOnly Property Window As Color
        Get
            Return Pick(&HFFFFFF, &H1E1E1E, SystemColors.Window)
        End Get
    End Property

    ''' <summary>surface.raised: a rail or panel sitting on the window</summary>
    Friend ReadOnly Property Raised As Color
        Get
            Return Pick(&HF5F5F5, &H2A2A2A, SystemColors.Control)
        End Get
    End Property

    ''' <summary>surface.selected: the selected rail row or grid row</summary>
    Friend ReadOnly Property Selected As Color
        Get
            Return Pick(&HDDEBFA, &H2F4A63, SystemColors.Highlight)
        End Get
    End Property

    ''' <summary>Text drawn on Selected.</summary>
    Friend ReadOnly Property SelectedInk As Color
        Get
            Return Pick(&H1F1F1F, &HEDEDED, SystemColors.HighlightText)
        End Get
    End Property

    ''' <summary>control: an interactive control's own face</summary>
    Friend ReadOnly Property Control As Color
        Get
            Return Pick(&HF0F0F0, &H333333, SystemColors.Control)
        End Get
    End Property

    ''' <summary>control.hover</summary>
    Friend ReadOnly Property ControlHover As Color
        Get
            Return Pick(&HE2E2E2, &H3D3D3D, SystemColors.ControlLight)
        End Get
    End Property

    ''' <summary>control.pressed</summary>
    Friend ReadOnly Property ControlPressed As Color
        Get
            Return Pick(&HD0D0D0, &H4A4A4A, SystemColors.ControlDark)
        End Get
    End Property

    ''' <summary>border: every separating line</summary>
    Friend ReadOnly Property Border As Color
        Get
            Return Pick(&HBDBDBD, &H666666, SystemColors.WindowFrame)
        End Get
    End Property

    ''' <summary>text.primary</summary>
    Friend ReadOnly Property Ink As Color
        Get
            Return Pick(&H1F1F1F, &HEDEDED, SystemColors.WindowText)
        End Get
    End Property

    ''' <summary>text.muted: secondary text that must still be read</summary>
    Friend ReadOnly Property InkMuted As Color
        Get
            Return Pick(&H5C5C5C, &HB0B0B0, SystemColors.WindowText)
        End Get
    End Property

    ''' <summary>text.disabled: text and glyphs of an unavailable control</summary>
    Friend ReadOnly Property InkDisabled As Color
        Get
            Return Pick(&H8A8A8A, &H7A7A7A, SystemColors.GrayText)
        End Get
    End Property

    ''' <summary>accent, the shared default: the primary action's fill and the keyboard focus mark</summary>
    Friend ReadOnly Property Accent As Color
        Get
            Return Pick(&H1976D2, &H64B5F6, SystemColors.Highlight)
        End Get
    End Property

    ''' <summary>accent.hover: the accent fill under the pointer</summary>
    Friend ReadOnly Property AccentHover As Color
        Get
            Return Pick(&H2A86E0, &H90CAF9, SystemColors.Highlight)
        End Get
    End Property

    ''' <summary>
    ''' accent.ink: text drawn on Accent or StateWarning. Black measures 4.56:1 on the light Accent and 6.8:1 on the
    ''' light StateWarning, above the 4.5:1 text bar; white would give only 3.08:1 on StateWarning.
    ''' </summary>
    Friend ReadOnly Property PlateText As Color
        Get
            Return Pick(&H0, &H0, SystemColors.HighlightText)
        End Get
    End Property

    ''' <summary>The dimming veil of the help layer; black in every theme.</summary>
    Friend ReadOnly Property Scrim As Color = Color.Black

    ''' <summary>state.ok</summary>
    Friend ReadOnly Property StateOk As Color
        Get
            Return Hue(&H2E7D32, &H81C784)
        End Get
    End Property

    ''' <summary>state.warning</summary>
    Friend ReadOnly Property StateWarning As Color
        Get
            Return Hue(&HEF6C00, &HFFB74D)
        End Get
    End Property

    ''' <summary>category.other, the shared neutral</summary>
    Friend ReadOnly Property Neutral As Color
        Get
            Return Hue(&H616161, &HB0BEC5)
        End Get
    End Property

End Module
