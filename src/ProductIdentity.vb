Friend Module ProductIdentity
    Friend Function HeaderMark(Optional accessibleName As String = Nothing) As PictureBox
        Using stream = GetType(Form1).Assembly.GetManifestResourceStream("identity.header.png")
            Using decoded As New Bitmap(stream)
                Dim picture = Decoration(New Bitmap(decoded))
                If Not String.IsNullOrWhiteSpace(accessibleName) Then
                    picture.AccessibleRole = AccessibleRole.Graphic
                    picture.AccessibleName = accessibleName
                End If
                Return picture
            End Using
        End Using
    End Function

    Friend Function Decoration(bitmap As Bitmap) As PictureBox
        Dim picture As New PictureBox With {
            .Image = bitmap,
            .SizeMode = PictureBoxSizeMode.Zoom,
            .AccessibleRole = AccessibleRole.None,
            .TabStop = False
        }
        AddHandler picture.Disposed, Sub(sender, e) bitmap.Dispose()
        Return picture
    End Function
End Module

Partial Public Class Form1
    Protected Overrides Sub OnLoad(e As EventArgs)
        Using stream = GetType(Form1).Assembly.GetManifestResourceStream("identity.window.ico")
            Dim windowIcon As New Icon(stream)
            Icon = windowIcon
            AddHandler Disposed, Sub(sender, args) windowIcon.Dispose()
        End Using
        MyBase.OnLoad(e)
    End Sub
End Class
