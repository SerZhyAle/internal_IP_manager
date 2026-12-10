''' <summary>
''' Input profiles of UI-SIZING rule 2.1. A window picks one when it opens, from the saved choice, and keeps it:
''' no input event may switch it.
''' </summary>
Friend Enum InputProfile
    Pointer
    Touch
End Enum

''' <summary>
''' The resolved metrics of one window, in device pixels. Every covered component (command row, dialog answers,
''' rail rows, help button) reads these and no other number, so one size choice reaches them all together
''' (UI-SIZING rule 2.2).
''' </summary>
Friend NotInheritable Class UiMetrics
    ''' <summary>Ordinary single-line height and hit-target baseline; also the height of a rail row.</summary>
    Friend ReadOnly Target As Integer
    ''' <summary>Horizontal padding per side of a command.</summary>
    Friend ReadOnly PadX As Integer
    ''' <summary>Caption and rail glyph size.</summary>
    Friend ReadOnly Glyph As Integer
    ''' <summary>Gap between a glyph and its caption.</summary>
    Friend ReadOnly GlyphGap As Integer
    Friend ReadOnly Radius As Integer
    Friend ReadOnly Border As Integer
    ''' <summary>Gap between neighbouring commands and between wrapped rows.</summary>
    Friend ReadOnly Gap As Integer
    ''' <summary>Gap between semantic groups of commands.</summary>
    Friend ReadOnly GroupGap As Integer
    ''' <summary>Text enlargement factor, independent of the interface size.</summary>
    Friend ReadOnly FontScale As Single
    ''' <summary>True when the Touch input profile is active (BUTTONS section 11 item F).</summary>
    Friend ReadOnly IsTouch As Boolean

    Friend Sub New(target As Integer, padX As Integer, glyph As Integer, glyphGap As Integer, radius As Integer,
                   border As Integer, gap As Integer, groupGap As Integer, fontScale As Single,
                   Optional isTouch As Boolean = False)
        Me.Target = target
        Me.PadX = padX
        Me.Glyph = glyph
        Me.GlyphGap = glyphGap
        Me.Radius = radius
        Me.Border = border
        Me.Gap = gap
        Me.GroupGap = groupGap
        Me.FontScale = fontScale
        Me.IsTouch = isTouch
    End Sub
End Class

''' <summary>
''' The one token resolver (UI-SIZING rule 2.2): ordinary baselines of BUTTONS section 3 and SETTINGS-NAVIGATION
''' rule 2.5, scaled by the chosen interface size and the device DPI, with text enlargement kept separate.
''' Resolve is a pure function of its inputs, so applying it again after a DPI or size change is idempotent and
''' never compounds a scale that WinForms already applied.
''' </summary>
Friend Module UiTokens

    Private Const LogicalDpi As Single = 96.0F

    ' Scales outside this range never reach a component: a target must not reach zero or grow without bound.
    Private Const MinScale As Single = 0.5F
    Private Const MaxScale As Single = 3.0F

    ' Text-only enlargement may grow glyphs moderately; the recorded bound is 25 percent over the tier.
    Private Const GlyphGrowthBound As Single = 1.25F

    Private ReadOnly Fonts As New Dictionary(Of String, Font)

    Friend Function Resolve(profile As InputProfile, interfaceScale As Single, textScale As Single,
                            deviceDpi As Integer) As UiMetrics
        Dim touch = (profile = InputProfile.Touch)
        Dim s = Math.Min(Math.Max(interfaceScale, MinScale), MaxScale) * Math.Max(deviceDpi, 1) / LogicalDpi
        Dim glyphGrowth = Math.Min(Math.Max(textScale, 1.0F), GlyphGrowthBound)
        Return New UiMetrics(
            target:=Px(If(touch, 48, 32), s),
            padX:=Px(If(touch, 16, 12), s),
            glyph:=Px(If(touch, 20, 16), s * glyphGrowth),
            glyphGap:=Px(8, s),
            radius:=Px(4, s),
            border:=Px(1, s),
            gap:=Px(8, s),
            groupGap:=Px(16, s),
            fontScale:=Math.Min(Math.Max(textScale, MinScale), MaxScale),
            isTouch:=touch)
    End Function

    ''' <summary>Metrics of a window from the saved choices.</summary>
    Friend Function ForWindow(deviceDpi As Integer) As UiMetrics
        Dim saved = AppSettings.Instance
        Return Resolve(ProfileOf(saved.InputProfileName), InterfaceScaleOf(saved.InterfaceSizeName),
                       TextScaleOf(saved.TextSizeName), deviceDpi)
    End Function

    ''' <summary>
    ''' Interface size steps. Compact is accepted from a hand-edited settings file but not offered in the settings
    ''' window until its smallest targets are measured (UI-SIZING rule 2.4).
    ''' </summary>
    Friend Function InterfaceScaleOf(stepName As String) As Single
        Select Case stepName
            Case "Compact" : Return 0.75F
            Case "Large" : Return 1.25F
            Case "VeryLarge" : Return 1.5F
            Case Else : Return 1.0F
        End Select
    End Function

    Friend Function TextScaleOf(stepName As String) As Single
        Select Case stepName
            Case "Large" : Return 1.25F
            Case "VeryLarge" : Return 1.5F
            Case Else : Return 1.0F
        End Select
    End Function

    Friend Function ProfileOf(name As String) As InputProfile
        Return If(String.Equals(name, "Touch", StringComparison.OrdinalIgnoreCase), InputProfile.Touch, InputProfile.Pointer)
    End Function

    ''' <summary>
    ''' The window's base font at a text enlargement factor. Fonts are cached per (family, size, style) for the life of
    ''' the process, so a control can keep one after a later change without a disposed-font hazard.
    ''' </summary>
    Friend Function TextFont(baseFont As Font, fontScale As Single) As Font
        Dim size = baseFont.SizeInPoints * fontScale
        Dim key = $"{baseFont.FontFamily.Name}|{size}|{CInt(baseFont.Style)}"
        Dim cached As Font = Nothing
        If Not Fonts.TryGetValue(key, cached) Then
            cached = New Font(baseFont.FontFamily, size, baseFont.Style, GraphicsUnit.Point)
            Fonts(key) = cached
        End If
        Return cached
    End Function

    ''' <summary>The bold face of a text font, from the same cache, for headings and the selected rail row.</summary>
    Friend Function Bold(regularFont As Font) As Font
        Using bolder As New Font(regularFont, FontStyle.Bold)
            Return TextFont(bolder, 1.0F)
        End Using
    End Function

    Private Function Px(value As Integer, scale As Single) As Integer
        Return Math.Max(1, CInt(Math.Round(value * scale)))
    End Function

End Module
