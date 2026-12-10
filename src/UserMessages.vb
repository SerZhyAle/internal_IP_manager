''' <summary>
''' The one factory for failure dialogs: the headline says what happened and gives one next step; the
''' exception text sits below it as secondary details and is never the headline.
''' </summary>
Friend Module UserMessages

    Friend Sub ShowError(owner As IWin32Window, title As String, whatHappened As String, nextStep As String, Optional ex As Exception = Nothing)
        Dim text = $"{whatHappened} {nextStep}"
        If ex IsNot Nothing Then
            Debug.WriteLine($"{title}: {ex}")
            text &= Environment.NewLine & Environment.NewLine & $"Details: {ex.Message}"
        End If
        MessageBox.Show(owner, text, title, MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

End Module
