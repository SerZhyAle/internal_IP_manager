Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Reflection
Imports System.Text.RegularExpressions

''' <summary>
''' Draws the shared ICON-SET glyphs from their catalog geometry (the 24-unit SVG path data embedded under
''' <c>glyph.&lt;meaning id&gt;.svg</c>), at the pixel size and colour asked for, so a glyph is never an enlarged
''' small bitmap or a typed character (BUTTONS section 8 rule 5). Only the path commands those files use are
''' read: M L H V C S A Z in absolute and relative form; arcs are converted to cubic curves. Fill is the SVG default,
''' non-zero winding. Callers render again when the size or the ink changes and own the returned bitmap.
''' </summary>
Friend Module SvgGlyph

    Private Const Grid As Single = 24.0F

    Private ReadOnly Cache As New Dictionary(Of String, GraphicsPath)
    Private ReadOnly TokenPattern As New Regex("[MmLlHhVvCcSsAaZz]|-?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?", RegexOptions.Compiled)
    Private ReadOnly PathDataPattern As New Regex("\sd=""([^""]+)""", RegexOptions.Compiled)

    ''' <summary>Renders the glyph of a meaning id (for example "action.save") as a square bitmap of sizePx pixels.</summary>
    Friend Function Render(id As String, sizePx As Integer, ink As Color) As Bitmap
        Dim size = Math.Max(sizePx, 1)
        Dim bmp As New Bitmap(size, size)
        Using g = Graphics.FromImage(bmp), brush As New SolidBrush(ink)
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.ScaleTransform(size / Grid, size / Grid)
            g.FillPath(brush, PathOf(id))
        End Using
        Return bmp
    End Function

    Private Function PathOf(id As String) As GraphicsPath
        Dim result As GraphicsPath = Nothing
        If Cache.TryGetValue(id, result) Then Return result
        result = New GraphicsPath(FillMode.Winding)
        For Each m As Match In PathDataPattern.Matches(ReadSvg(id))
            AddPathData(result, m.Groups(1).Value)
        Next
        Cache(id) = result
        Return result
    End Function

    Private Function ReadSvg(id As String) As String
        Dim name = $"glyph.{id}.svg"
        Using stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            If stream Is Nothing Then Throw New InvalidOperationException($"Glyph resource {name} is not embedded.")
            Using reader As New StreamReader(stream)
                Return reader.ReadToEnd()
            End Using
        End Using
    End Function

    Private Sub AddPathData(path As GraphicsPath, d As String)
        Dim tokens = TokenPattern.Matches(d).Cast(Of Match)().Select(Function(t) t.Value).ToList()
        Dim i = 0
        Dim cmd = "M"c
        Dim x, y, startX, startY As Double
        Dim lastControlX, lastControlY As Double
        Dim lastWasCubic = False

        While i < tokens.Count
            If Char.IsLetter(tokens(i)(0)) Then
                cmd = tokens(i)(0)
                i += 1
                If cmd = "Z"c OrElse cmd = "z"c Then
                    path.CloseFigure()
                    x = startX
                    y = startY
                    lastWasCubic = False
                    Continue While
                End If
            End If

            Dim rel = Char.IsLower(cmd)
            Dim ox = If(rel, x, 0.0)
            Dim oy = If(rel, y, 0.0)
            Select Case Char.ToUpperInvariant(cmd)
                Case "M"c
                    x = Num(tokens, i) + ox
                    y = Num(tokens, i) + oy
                    startX = x
                    startY = y
                    path.StartFigure()
                    cmd = If(rel, "l"c, "L"c)
                    lastWasCubic = False
                Case "L"c
                    Dim nx = Num(tokens, i) + ox
                    Dim ny = Num(tokens, i) + oy
                    path.AddLine(CSng(x), CSng(y), CSng(nx), CSng(ny))
                    x = nx
                    y = ny
                    lastWasCubic = False
                Case "H"c
                    Dim nx = Num(tokens, i) + ox
                    path.AddLine(CSng(x), CSng(y), CSng(nx), CSng(y))
                    x = nx
                    lastWasCubic = False
                Case "V"c
                    Dim ny = Num(tokens, i) + oy
                    path.AddLine(CSng(x), CSng(y), CSng(x), CSng(ny))
                    y = ny
                    lastWasCubic = False
                Case "C"c
                    Dim c1x = Num(tokens, i) + ox
                    Dim c1y = Num(tokens, i) + oy
                    Dim c2x = Num(tokens, i) + ox
                    Dim c2y = Num(tokens, i) + oy
                    Dim nx = Num(tokens, i) + ox
                    Dim ny = Num(tokens, i) + oy
                    path.AddBezier(CSng(x), CSng(y), CSng(c1x), CSng(c1y), CSng(c2x), CSng(c2y), CSng(nx), CSng(ny))
                    lastControlX = c2x
                    lastControlY = c2y
                    x = nx
                    y = ny
                    lastWasCubic = True
                Case "S"c
                    Dim c1x = If(lastWasCubic, 2 * x - lastControlX, x)
                    Dim c1y = If(lastWasCubic, 2 * y - lastControlY, y)
                    Dim c2x = Num(tokens, i) + ox
                    Dim c2y = Num(tokens, i) + oy
                    Dim nx = Num(tokens, i) + ox
                    Dim ny = Num(tokens, i) + oy
                    path.AddBezier(CSng(x), CSng(y), CSng(c1x), CSng(c1y), CSng(c2x), CSng(c2y), CSng(nx), CSng(ny))
                    lastControlX = c2x
                    lastControlY = c2y
                    x = nx
                    y = ny
                    lastWasCubic = True
                Case "A"c
                    Dim rx = Num(tokens, i)
                    Dim ry = Num(tokens, i)
                    Dim rotation = Num(tokens, i)
                    Dim largeArc = Num(tokens, i) <> 0
                    Dim sweep = Num(tokens, i) <> 0
                    Dim nx = Num(tokens, i) + ox
                    Dim ny = Num(tokens, i) + oy
                    AddArc(path, x, y, rx, ry, rotation, largeArc, sweep, nx, ny)
                    x = nx
                    y = ny
                    lastWasCubic = False
                Case Else
                    Throw New FormatException($"Unsupported path command '{cmd}'.")
            End Select
        End While
    End Sub

    Private Function Num(tokens As List(Of String), ByRef i As Integer) As Double
        If i >= tokens.Count OrElse Char.IsLetter(tokens(i)(0)) Then Throw New FormatException("Path data ended inside a command.")
        Dim value = Double.Parse(tokens(i), Globalization.CultureInfo.InvariantCulture)
        i += 1
        Return value
    End Function

    ''' <summary>SVG endpoint arc (appendix F.6.5) as at most quarter-turn cubic segments.</summary>
    Private Sub AddArc(path As GraphicsPath, x0 As Double, y0 As Double, rxIn As Double, ryIn As Double,
                       rotationDeg As Double, largeArc As Boolean, sweep As Boolean, x As Double, y As Double)
        If x0 = x AndAlso y0 = y Then Return
        Dim rx = Math.Abs(rxIn)
        Dim ry = Math.Abs(ryIn)
        If rx = 0 OrElse ry = 0 Then
            path.AddLine(CSng(x0), CSng(y0), CSng(x), CSng(y))
            Return
        End If

        Dim phi = rotationDeg * Math.PI / 180.0
        Dim cosPhi = Math.Cos(phi)
        Dim sinPhi = Math.Sin(phi)
        Dim halfDx = (x0 - x) / 2.0
        Dim halfDy = (y0 - y) / 2.0
        Dim x1p = cosPhi * halfDx + sinPhi * halfDy
        Dim y1p = -sinPhi * halfDx + cosPhi * halfDy

        Dim excess = (x1p * x1p) / (rx * rx) + (y1p * y1p) / (ry * ry)
        If excess > 1.0 Then
            Dim grow = Math.Sqrt(excess)
            rx *= grow
            ry *= grow
        End If

        Dim numerator = rx * rx * ry * ry - rx * rx * y1p * y1p - ry * ry * x1p * x1p
        Dim denominator = rx * rx * y1p * y1p + ry * ry * x1p * x1p
        Dim coefficient = If(denominator = 0.0, 0.0, Math.Sqrt(Math.Max(0.0, numerator / denominator)))
        If largeArc = sweep Then coefficient = -coefficient
        Dim cxp = coefficient * rx * y1p / ry
        Dim cyp = -coefficient * ry * x1p / rx
        Dim cx = cosPhi * cxp - sinPhi * cyp + (x0 + x) / 2.0
        Dim cy = sinPhi * cxp + cosPhi * cyp + (y0 + y) / 2.0

        Dim theta1 = Math.Atan2((y1p - cyp) / ry, (x1p - cxp) / rx)
        Dim theta2 = Math.Atan2((-y1p - cyp) / ry, (-x1p - cxp) / rx)
        Dim delta = theta2 - theta1
        If sweep AndAlso delta < 0 Then delta += 2.0 * Math.PI
        If Not sweep AndAlso delta > 0 Then delta -= 2.0 * Math.PI

        Dim segments = Math.Max(1, CInt(Math.Ceiling(Math.Abs(delta) / (Math.PI / 2.0) - 0.000001)))
        Dim stepAngle = delta / segments
        Dim handle = 4.0 / 3.0 * Math.Tan(stepAngle / 4.0)
        Dim onEllipse = Function(ux As Double, uy As Double) New PointF(
            CSng(cx + cosPhi * rx * ux - sinPhi * ry * uy),
            CSng(cy + sinPhi * rx * ux + cosPhi * ry * uy))

        Dim a1 = theta1
        For k = 0 To segments - 1
            Dim a2 = a1 + stepAngle
            Dim first = If(k = 0, New PointF(CSng(x0), CSng(y0)), onEllipse(Math.Cos(a1), Math.Sin(a1)))
            Dim c1 = onEllipse(Math.Cos(a1) - handle * Math.Sin(a1), Math.Sin(a1) + handle * Math.Cos(a1))
            Dim c2 = onEllipse(Math.Cos(a2) + handle * Math.Sin(a2), Math.Sin(a2) - handle * Math.Cos(a2))
            Dim last = If(k = segments - 1, New PointF(CSng(x), CSng(y)), onEllipse(Math.Cos(a2), Math.Sin(a2)))
            path.AddBezier(first, c1, c2, last)
            a1 = a2
        Next
    End Sub

End Module
