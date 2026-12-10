Imports System.IO
Imports System.Text.Json

''' <summary>One row of the help map: a window (or a group of messages) and the form of its help.</summary>
Friend NotInheritable Class HelpSurface
    Friend ReadOnly Id As String
    Friend ReadOnly Name As String
    Friend ReadOnly Kind As String

    Friend Sub New(id As String, name As String, kind As String)
        Me.Id = id
        Me.Name = name
        Me.Kind = kind
    End Sub
End Class

''' <summary>
''' Reads the help map embedded in the exe (src/help-map.json). The resolver and scripts/check-help.ps1 read the
''' same file, so a window cannot have help in one and not in the other.
''' </summary>
Friend Module HelpMap

    Private Const ResourceName As String = "help-map.json"
    Private _rows As Dictionary(Of String, HelpSurface)
    Private _productName As String = ""

    ''' <summary>The row for a surface id, or Nothing when the map has none.</summary>
    Friend Function Find(surfaceId As String) As HelpSurface
        If _rows Is Nothing Then _rows = Load()
        Dim row As HelpSurface = Nothing
        Return If(_rows.TryGetValue(surfaceId, row), row, Nothing)
    End Function

    ''' <summary>The product name from the help map, used when a surface heading omits it.</summary>
    Friend Function ProductName() As String
        If _rows Is Nothing Then _rows = Load()
        Return If(String.IsNullOrWhiteSpace(_productName), "IP Manager", _productName)
    End Function

    Private Function Load() As Dictionary(Of String, HelpSurface)
        Dim rows As New Dictionary(Of String, HelpSurface)(StringComparer.Ordinal)
        Try
            Using stream = Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
                If stream Is Nothing Then
                    Debug.WriteLine($"Help: resource {ResourceName} is not embedded")
                    Return rows
                End If
                Using doc = JsonDocument.Parse(stream)
                    Dim prod As JsonElement
                    If doc.RootElement.TryGetProperty("product", prod) AndAlso prod.ValueKind = JsonValueKind.String Then
                        _productName = prod.GetString()
                    End If
                    For Each node In doc.RootElement.GetProperty("surfaces").EnumerateArray()
                        Dim id = node.GetProperty("id").GetString()
                        rows(id) = New HelpSurface(id, node.GetProperty("name").GetString(), node.GetProperty("form").GetString())
                    Next
                End Using
            End Using
        Catch ex As Exception When TypeOf ex Is JsonException OrElse TypeOf ex Is KeyNotFoundException OrElse TypeOf ex Is InvalidOperationException
            Debug.WriteLine($"Help: the help map could not be read: {ex.Message}")
            rows.Clear()
        End Try
        Return rows
    End Function

End Module
