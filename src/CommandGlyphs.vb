Friend Module CommandGlyphs
    Private ReadOnly Glyphs As New Dictionary(Of String, String) From {
        {"tsbSave", "action.save"},
        {"tsbRefreshOnline", "action.refresh"},
        {"tsbSettings", "app.settings"},
        {"tsbAddByIp", "action.scan"},
        {"tsbSortBy", "action.sort"},
        {"tsbSyncRouter", "action.sync"},
        {HelpAsk.ButtonKey, "app.help"},
        {"btnAboutHelp", "app.help"},
        {"btnExportDiagnostics", "action.export"}
    }

    Friend Function ForControl(key As String) As String
        Dim glyphId As String = Nothing
        Glyphs.TryGetValue(key, glyphId)
        Return glyphId
    End Function
End Module
