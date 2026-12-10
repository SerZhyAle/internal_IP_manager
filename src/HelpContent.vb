''' <summary>
''' One explained element of a surface. Key is the Name of the control, tool-strip item or grid column it
''' describes, so the layer finds its bounds in the live control tree.
''' </summary>
Friend NotInheritable Class HelpElement
    Friend ReadOnly SurfaceId As String
    Friend ReadOnly Key As String
    Friend ReadOnly Name As String
    Friend ReadOnly Summary As String
    Friend ReadOnly Detail As String

    Friend Sub New(surfaceId As String, key As String, name As String, summary As String, detail As String)
        Me.SurfaceId = surfaceId
        Me.Key = key
        Me.Name = name
        Me.Summary = summary
        Me.Detail = detail
    End Sub
End Class

''' <summary>
''' The one source of the help text, for the layer. Element lines stay one per line, with plain string
''' literals (no doubled quotes), because scripts/check-help.ps1 reads the surface id, key and name from them.
''' </summary>
Friend Module HelpContent

    Private ReadOnly Elements As HelpElement() = {
        New HelpElement("main", "tsbSave", "Save", "Writes the list to ipnew.txt.", "Writes every row and column to ipnew.txt and replaces the file as it was. Use it after you add, edit or delete devices, or reorder the list. A save cannot be undone; the program also asks before you close with unsaved changes."),
        New HelpElement("main", "tsbRefreshOnline", "Refresh Online", "Checks which devices answer now.", "Pings every IP4 and IP6 address in the table and colours the status dot green or grey. For devices that answer it also fills an empty Name and MAC Address, never over what you typed. It runs in the background and shows its progress on the button; the changes stay unsaved until you Save."),
        New HelpElement("main", "tsbSettings", "Settings", "Opens the settings window.", "Sets the look of the program, the IP range that Add by IP scans and the router address, login and password that Sync Router uses, and shows About. OK keeps the changes and Cancel drops them. The settings window has its own help: press F1 there."),
        New HelpElement("main", "tsbAddByIp", "Add by IP", "Scans your IP range for new devices.", "Pings every address in the range from Settings and adds each device that answers and is not in the table yet, with its name and MAC Address when they can be read. Devices already listed are skipped. A summary appears when the scan ends. Added rows stay unsaved until you Save, and you can delete them again."),
        New HelpElement("main", "tsbSortBy", "Sort by", "Puts the list in order.", "Choose name, IP4, MAC address, group, created date or modified date. Choosing the same entry again reverses the order. IP4 sorts by number, so .9 comes before .10. Sorting is not an edit: the new order reaches ipnew.txt with the next Save."),
        New HelpElement("main", "tsbSyncRouter", "Sync Router", "Matches the list with the router's DHCP.", "Signs in to the router set in Settings, reads its DHCP leases and reservations, fills the DHCP column and any empty Name and MAC Address, and sends the router a reservation for each device that has a MAC Address and an IP4 the router does not hold yet. It adds and updates only and never deletes a row or a reservation. A summary shows the counts. Without a router address and password it asks you to set them first."),
        New HelpElement("main", HelpAsk.ButtonKey, "Help", "Explains this window.", "Opens this explanation. F1 does the same anywhere in the window. Esc, F1 or a click outside the numbers closes it and returns you to where you were."),
        New HelpElement("main", "DataGridView1", "Device table", "One row per device.", "Click a cell to edit it, use the empty last row to add a device, select a row and press Delete to remove it. Edits stay in memory until you Save. Status and DHCP are filled by the buttons, not typed."),
        New HelpElement("main", "colStatus", "Status", "A coloured dot: does the device answer?", "Green: it answered the last Refresh Online or scan. Grey: it did not. No colour: it has not been checked yet. The dot is a result, so it cannot be edited."),
        New HelpElement("main", "colDhcp", "DHCP", "R or L: what the router knows.", "R on blue: the router holds a reservation for this device. L on orange: the router only lists a lease. Blank: the router does not list it, or Sync Router has not run. The letter is a result of Sync Router and cannot be edited."),
        New HelpElement("settings", "lstSettingsRail", "Pages", "Moves between the pages of Settings.", "General holds the look of the program and the scan range, Router the way into your router, About what the program is. Moving between pages changes nothing: OK keeps the changes of every page at once and Cancel drops them. The arrow keys move between the pages too."),
        New HelpElement("settings", "cboTheme", "Theme", "Light, dark or as Windows is set.", "System follows the Windows app colour setting and changes with it. Light and Dark keep that look whatever Windows uses. A Windows high-contrast theme always wins. The new look appears when you press OK."),
        New HelpElement("settings", "cboLanguage", "Language", "The language of the program.", "English is the language the program is written in today."),
        New HelpElement("settings", "cboInputProfile", "Input", "Mouse and keyboard, or touch.", "Touch makes every button and row larger, so a finger hits it reliably. The choice stays as you set it; touching the screen does not switch it."),
        New HelpElement("settings", "cboInterfaceSize", "Interface size", "How large buttons and rows are.", "Large and Very large grow the buttons, rows, icons and text together. Pick it when the program is hard to read or to hit. The new size appears when you press OK."),
        New HelpElement("settings", "cboTextSize", "Text size", "How large the text is, on its own.", "Grows only the text, and the rows grow to fit it; the icons grow a little at most. Use it together with Interface size or alone."),
        New HelpElement("settings", "btnAboutHelp", "Help", "Opens this explanation.", "The same as the help button at the top or F1: the explanation of the settings window, page by page."),
        New HelpElement("settings", "btnExportDiagnostics", "Export diagnostics", "Saves a report for troubleshooting.", "Asks where to save, then writes one zip file there: counts and versions of the program and of Windows, and which settings are set. It holds no device list, no address, no login and no password, and it is sent nowhere; you decide whom to give it to."),        New HelpElement("settings", "txtIpRange", "IP Range", "The addresses Add by IP scans.", "Write it as A.B.C.S-E, for example 192.168.1.1-225: the first three numbers are your network, S and E are the first and last address to try (1 to 254, S below E). Add by IP reads this value. OK refuses a range it cannot read, and you can change it again at any time."),
        New HelpElement("settings", "txtRouterHost", "Router", "The address of your router.", "The router's web address, for example 192.168.1.1. Sync Router connects here. Leave it empty if you do not use the router sync."),
        New HelpElement("settings", "txtRouterUser", "Login", "The router's login name.", "The user name of the router's admin account, admin on most routers. Sync Router sends it when the router asks for one."),
        New HelpElement("settings", "txtRouterPassword", "Password", "The router's admin password.", "Shown as dots while you type. It is stored protected for your Windows account only and is used only by Sync Router to sign in to your router."),
        New HelpElement("settings", HelpAsk.ButtonKey, "Help", "Explains this window.", "Opens this explanation. F1 does the same anywhere in the window. Esc, F1 or a click outside the numbers closes it and returns you to where you were.")
    }

    Friend Function ElementsOf(surfaceId As String) As List(Of HelpElement)
        Return Elements.Where(Function(e) e.SurfaceId = surfaceId).ToList()
    End Function

    Friend Function Purpose(surfaceId As String) As String
        Select Case surfaceId
            Case "main"
                Return "IP Manager keeps your list of network devices. It shows which ones answer right now, finds new ones in your IP range and keeps names and addresses in step with your router."
            Case "settings"
                Return "Settings holds the look of the program, what Add by IP and Sync Router need, and About. Pick a page on the left; OK keeps the changes of every page and Cancel drops them."
            Case Else
                Return ""
        End Select
    End Function

    Friend Function OrderHeading(surfaceId As String) As String
        Return If(Numbered(surfaceId), "In this order", "No fixed order - three pages")
    End Function

    ''' <summary>True when the lines are steps to follow one after another, false when they only group the fields.</summary>
    Friend Function Numbered(surfaceId As String) As Boolean
        Return surfaceId = "main"
    End Function

    Friend Function OrderLines(surfaceId As String) As String()
        Select Case surfaceId
            Case "main"
                Return {
                    "Open the program: the list loads from ipnew.txt.",
                    "Settings: enter the IP range and, for the router sync, the router address, login and password.",
                    "Add by IP: scan the range and add the devices that answer.",
                    "Refresh Online: see which listed devices answer now.",
                    "Sync Router: bring the router's DHCP and your list in line.",
                    "Sort by: put the list in the order you like.",
                    "Save: write the list back to ipnew.txt."
                }
            Case "settings"
                Return {
                    "General - Theme, Language, Input, Interface size, Text size and the IP Range to scan.",
                    "Router - Router, Login and Password for the router sync.",
                    "About - the program, its licence and files, and Export diagnostics.",
                    "The toolbar that uses these values is explained by F1 in the main window."
                }
            Case Else
                Return Array.Empty(Of String)()
        End Select
    End Function

End Module
