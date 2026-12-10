Imports System.Text.RegularExpressions
Imports System.Net.NetworkInformation
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Diagnostics

Public Class Form1
    Private dataTable As New DataTable()
    Private ReadOnly filePath As String = DeviceListStore.ResolvePath()
    Private isDataModified As Boolean = False
    Private _sortColumn As String = ""
    Private _sortAscending As Boolean = True

    Private WithEvents tsbSyncRouter As ToolStripButton
    Private _commandRow As CommandRow
    Private _gridBaseFont As Font

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LoadCsvFile()
        ConfigureDataGridView()
        tsbSortBy.Text = "Sort by"

        ' Sync button added in code (Designer files are a read-only zone).
        tsbSyncRouter = New ToolStripButton With {
            .Name = "tsbSyncRouter",
            .Text = "Sync Router",
            .DisplayStyle = ToolStripItemDisplayStyle.Text,
            .ToolTipText = "Read DHCP from the router and push reservations"
        }
        toolStripMain.Items.Add(tsbSyncRouter)
        tsbSave.ToolTipText = "Write the list to ipnew.txt (Ctrl+S)"
        DataGridView1.Dock = DockStyle.Fill
        _gridBaseFont = DataGridView1.Font
        Theme.Start()
        _commandRow = New CommandRow(Me, toolStripMain, "main")
        Theme.Attach(Me)
        ApplyAppearance()
    End Sub

    ''' <summary>Applies the saved size choices: the command row resolves its own tokens, the table takes the text size.</summary>
    Friend Sub ApplyAppearance()
        DataGridView1.Font = UiTokens.TextFont(_gridBaseFont, UiTokens.ForWindow(DeviceDpi).FontScale)
        _commandRow.Reapply()
    End Sub

    ''' <summary>Ctrl+S runs the Save command through its button, so the key and the click share one path.</summary>
    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = (Keys.Control Or Keys.S) AndAlso tsbSave.Enabled Then
            tsbSave.PerformClick()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Sub LoadCsvFile()
        dataTable.Clear()
        dataTable.Columns.Clear()

        Const MaxCsvFileBytes As Long = 10 * 1024 * 1024

        Try
            If IO.File.Exists(filePath) Then
                Dim fileInfo As New IO.FileInfo(filePath)
                If fileInfo.Length > MaxCsvFileBytes Then
                    UserMessages.ShowError(Me, "Device list", "The device list file is too large to open.",
                                           $"ipnew.txt is {fileInfo.Length:N0} bytes (limit is {MaxCsvFileBytes:N0} bytes). Trim or replace the file and restart the app.")
                    Return
                End If

                Dim lines = IO.File.ReadAllLines(filePath)
                If lines.Length > 0 Then
                    ' Parse headers
                    Dim headers = ParseCsvLine(lines(0))
                    For Each header In headers
                        dataTable.Columns.Add(header, GetType(String))
                    Next

                    ' Parse rows
                    Dim malformedRows As New List(Of Integer)
                    For i = 1 To lines.Length - 1
                        Dim fields = ParseCsvLine(lines(i))
                        If fields.Length = headers.Length Then
                            dataTable.Rows.Add(fields)
                        Else
                            malformedRows.Add(i + 1)
                            Dim normalized(headers.Length - 1) As String
                            If fields.Length < headers.Length Then
                                Array.Copy(fields, normalized, fields.Length)
                                For j = fields.Length To headers.Length - 1
                                    normalized(j) = ""
                                Next
                            Else
                                Array.Copy(fields, normalized, headers.Length - 1)
                                normalized(headers.Length - 1) = String.Join(",", fields.Skip(headers.Length - 1))
                            End If
                            dataTable.Rows.Add(normalized)
                            Debug.WriteLine($"Preserved malformed row {i + 1}: {fields.Length} fields instead of {headers.Length}")
                        End If
                    Next

                    If malformedRows.Count > 0 Then
                        MessageBox.Show(Me,
                                        $"Loaded {malformedRows.Count} malformed row(s) (lines: {String.Join(", ", malformedRows)}) with adjusted fields to prevent data loss.",
                                        "Device list",
                                        MessageBoxButtons.OK,
                                        MessageBoxIcon.Warning)
                    End If

                    ' Safety: add Status column if missing (legacy file)
                    If Not dataTable.Columns.Contains(Col.Status) Then
                        dataTable.Columns.Add(Col.Status, GetType(String))
                        For Each row As DataRow In dataTable.Rows
                            row(Col.Status) = "NeverFound"
                        Next
                    End If
                End If
            End If
        Catch ex As Exception
            UserMessages.ShowError(Me, "Device list", "Couldn't read the device list.",
                                   "Close any program that has ipnew.txt open and restart the app.", ex)
        End Try

        MigrateColumnName("IP", Col.IP4)
        MigrateColumnName("MAC", Col.Mac)
        MigrateColumnName("MAC-адресс", Col.Mac)
        MigrateColumnName("CreatedAt", Col.CreatedAt)
        MigrateColumnName("ModifiedAt", Col.ModifiedAt)
        InitDefaultSchema()
        DataGridView1.DataSource = dataTable
        isDataModified = False
    End Sub

    Private Sub InitDefaultSchema()
        For Each colName As String In {Col.Status, Col.Dhcp, Col.RowNum, Col.Mac, Col.IP4, Col.IP6, Col.Name, Col.AutoName, Col.Group, Col.Description, Col.CreatedAt, Col.ModifiedAt}
            If Not dataTable.Columns.Contains(colName) Then
                dataTable.Columns.Add(colName, GetType(String))
            End If
        Next
    End Sub

    Private Sub MigrateColumnName(oldName As String, newName As String)
        If dataTable.Columns.Contains(oldName) AndAlso Not dataTable.Columns.Contains(newName) Then
            dataTable.Columns(oldName).ColumnName = newName
        End If
    End Sub

    Private Function ParseCsvLine(line As String) As String()
        ' Split line into fields, handling RFC 4180 quoted values and escaped "" quotes
        Dim fields As New List(Of String)
        If line Is Nothing Then Return fields.ToArray()

        Dim current As New Text.StringBuilder()
        Dim inQuotes As Boolean = False
        Dim i As Integer = 0

        While i < line.Length
            Dim ch As Char = line(i)
            If inQuotes Then
                If ch = """"c Then
                    If i + 1 < line.Length AndAlso line(i + 1) = """"c Then
                        current.Append(""""c)
                        i += 1
                    Else
                        inQuotes = False
                    End If
                Else
                    current.Append(ch)
                End If
            Else
                If ch = """"c AndAlso current.Length = 0 Then
                    inQuotes = True
                ElseIf ch = ","c Then
                    fields.Add(current.ToString())
                    current.Clear()
                Else
                    current.Append(ch)
                End If
            End If
            i += 1
        End While

        fields.Add(current.ToString())
        Return fields.ToArray()
    End Function

    Private Sub ConfigureDataGridView()
        DataGridView1.AutoGenerateColumns = False
        DataGridView1.Columns.Clear()

        ' First — status indicator column
        If dataTable.Columns.Contains(Col.Status) Then
            Dim colStatus As New DataGridViewTextBoxColumn With {
                .DataPropertyName = Col.Status,
                .HeaderText = "●",
                .Name = "colStatus",
                .Width = 28,
                .ReadOnly = True,
                .MinimumWidth = 28
            }
            DataGridView1.Columns.Add(colStatus)
        End If

        ' Second — DHCP indicator column (synthetic, like Status; rendered in CellFormatting)
        If dataTable.Columns.Contains(Col.Dhcp) Then
            Dim colDhcp As New DataGridViewTextBoxColumn With {
                .DataPropertyName = Col.Dhcp,
                .HeaderText = "DHCP",
                .Name = "colDhcp",
                .Width = 40,
                .ReadOnly = True,
                .MinimumWidth = 40
            }
            DataGridView1.Columns.Add(colDhcp)
        End If

        ' Remaining columns (Status and DHCP already added)
        For Each column As DataColumn In dataTable.Columns
            If column.ColumnName = Col.Status OrElse column.ColumnName = Col.Dhcp Then Continue For
            Dim gridCol As New DataGridViewTextBoxColumn With {
                .DataPropertyName = column.ColumnName,
                .HeaderText = column.ColumnName,
                .Name = column.ColumnName
            }
            DataGridView1.Columns.Add(gridCol)
        Next

        DataGridView1.DataSource = dataTable
        DataGridView1.AllowUserToAddRows = True
        DataGridView1.AllowUserToDeleteRows = True
        DataGridView1.EditMode = DataGridViewEditMode.EditOnEnter
        DataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
    End Sub

    Private Sub SaveCsvFile()
        Try
            Dim sb As New Text.StringBuilder()
            sb.AppendLine(String.Join(",", dataTable.Columns.Cast(Of DataColumn).Select(Function(c) $"""{c.ColumnName.Replace("""", """""")}""")))
            For Each row As DataRow In dataTable.Rows
                sb.AppendLine(String.Join(",", row.ItemArray.Select(Function(item) $"""{If(item?.ToString(), "").Replace("""", """""")}""")))
            Next
            DeviceListStore.EnsureParentDirectory(filePath)
            IO.File.WriteAllText(filePath, sb.ToString())
            isDataModified = False
        Catch ex As Exception
            UserMessages.ShowError(Me, "Device list", "Couldn't save the device list.",
                                   "Make sure ipnew.txt isn't open elsewhere and its folder is writable, then save again.", ex)
        End Try
    End Sub

    Private Sub Form1_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If isDataModified Then
            Dim result = MessageBox.Show("Data has been modified. Save changes?", "Save", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
            If result = DialogResult.Yes Then
                SaveCsvFile()
            ElseIf result = DialogResult.Cancel Then
                e.Cancel = True
            End If
        End If
    End Sub

    Private Sub DataGridView1_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellValueChanged
        isDataModified = True
    End Sub

    Private Sub DataGridView1_UserAddedRow(sender As Object, e As DataGridViewRowEventArgs) Handles DataGridView1.UserAddedRow
        isDataModified = True
    End Sub

    Private Sub DataGridView1_UserDeletedRow(sender As Object, e As DataGridViewRowEventArgs) Handles DataGridView1.UserDeletedRow
        isDataModified = True
    End Sub

    Private Sub tsbSave_Click(sender As Object, e As EventArgs) Handles tsbSave.Click
        SaveCsvFile()
    End Sub

    ' ── TASK-1: Status indicator ──────────────────────────────────────────────

    Private Function GetStatusColor(status As String) As Color
        Select Case status?.Trim().ToLower()
            Case "online"
                Return Palette.StateOk
            Case "offline"
                Return Palette.Neutral
            Case Else
                Return Palette.Window
        End Select
    End Function

    Private Sub DataGridView1_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs) Handles DataGridView1.CellFormatting
        If e.RowIndex < 0 Then Return
        Dim rowView = TryCast(DataGridView1.Rows(e.RowIndex).DataBoundItem, DataRowView)
        If rowView Is Nothing Then Return

        If DataGridView1.Columns.Contains("colStatus") AndAlso e.ColumnIndex = DataGridView1.Columns("colStatus").Index Then
            Dim clr = GetStatusColor(rowView(Col.Status)?.ToString())
            e.CellStyle.BackColor = clr
            e.CellStyle.SelectionBackColor = clr
            e.Value = ""
            e.FormattingApplied = True
            Return
        End If

        If DataGridView1.Columns.Contains("colDhcp") AndAlso e.ColumnIndex = DataGridView1.Columns("colDhcp").Index Then
            Dim glyph As String
            Dim clr As Color
            Dim fore As Color = e.CellStyle.ForeColor
            ' Non-colour cue (text) in addition to colour, for accessibility.
            Select Case rowView(Col.Dhcp)?.ToString()
                Case "Reserved"
                    glyph = "R" : clr = Palette.Accent : fore = Palette.PlateText
                Case "Lease"
                    glyph = "L" : clr = Palette.StateWarning : fore = Palette.PlateText
                Case Else
                    glyph = "" : clr = Palette.Window
            End Select
            e.CellStyle.BackColor = clr
            e.CellStyle.SelectionBackColor = clr
            e.CellStyle.ForeColor = fore
            e.CellStyle.SelectionForeColor = fore
            e.Value = glyph
            e.FormattingApplied = True
            Return
        End If
    End Sub

    Friend Sub SetDeviceStatus(ipAddress As String, status As String, Optional hostname As String = "", Optional mac As String = "")
        Dim row = dataTable.AsEnumerable().FirstOrDefault(
            Function(r)
                Return String.Equals(r(Col.IP4)?.ToString().Trim(), ipAddress, StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(r(Col.IP6)?.ToString().Trim(), ipAddress, StringComparison.OrdinalIgnoreCase)
            End Function)
        If row Is Nothing Then Return

        row(Col.Status) = status
        row(Col.ModifiedAt) = DateTime.Now.ToString(Col.DateFormat)
        If Not String.IsNullOrEmpty(hostname) AndAlso String.IsNullOrEmpty(row(Col.Name)?.ToString()) Then
            row(Col.Name) = hostname
        End If
        If Not String.IsNullOrEmpty(mac) AndAlso String.IsNullOrEmpty(row(Col.Mac)?.ToString()) Then
            row(Col.Mac) = mac
        End If
        DataGridView1.Refresh()
    End Sub

    ' ── TASK-2: Refresh online ─────────────────────────────────────────────────

    Private Async Sub tsbRefreshOnline_Click(sender As Object, e As EventArgs) Handles tsbRefreshOnline.Click
        DataGridView1.EndEdit()
        BindingContext(dataTable).EndCurrentEdit()
        tsbRefreshOnline.Enabled = False
        tsbRefreshOnline.Text = CommandRow.RefreshBusyText
        Try
            Await RefreshOnlineStatusAsync()
        Catch ex As Exception
            UserMessages.ShowError(Me, "Refresh Online", "Couldn't finish checking the devices.",
                                   "Check the network connection and try again.", ex)
        Finally
            tsbRefreshOnline.Enabled = True
            tsbRefreshOnline.Text = "Refresh Online"
        End Try
    End Sub

    Private Async Function RefreshOnlineStatusAsync() As Task
        Dim ipList As New List(Of String)
        For Each row As DataRow In dataTable.Rows
            For Each colName In {Col.IP4, Col.IP6}
                Dim ip = row(colName)?.ToString().Trim()
                If String.IsNullOrEmpty(ip) Then Continue For
                Dim parsedIp As Net.IPAddress = Nothing
                If Net.IPAddress.TryParse(ip, parsedIp) Then
                    ipList.Add(ip)
                End If
            Next
        Next

        ipList = ipList.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        Dim total = ipList.Count
        If total = 0 Then
            MessageBox.Show("No valid IP4/IP6 addresses found in the table.", "Refresh Online", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim completed As Integer = 0
        Dim semaphore As New SemaphoreSlim(20)

        Dim tasks = ipList.Select(Async Function(ip)
                                      Await semaphore.WaitAsync()
                                      Dim status As String
                                      Try
                                          status = Await PingHostAsync(ip)
                                          Me.BeginInvoke(Sub()
                                                             completed += 1
                                                             tsbRefreshOnline.Text = $"Checking... ({completed}/{total})"
                                                             SetDeviceStatus(ip, status)
                                                         End Sub)
                                      Finally
                                          semaphore.Release()
                                      End Try

                                      If status = "Online" Then
                                          Dim mac = Await GetMacFromArpAsync(ip)
                                          Dim hostname = Await ResolveHostnameAsync(ip)
                                          If Not String.IsNullOrEmpty(mac) OrElse Not String.IsNullOrEmpty(hostname) Then
                                              Me.BeginInvoke(Sub() SetDeviceStatus(ip, status, hostname:=hostname, mac:=mac))
                                          End If
                                      End If
                                  End Function).ToList()

        Await Task.WhenAll(tasks)
    End Function

    Private Async Function PingHostAsync(ipAddress As String) As Task(Of String)
        Try
            Using pingSender As New Ping()
                Dim reply = Await pingSender.SendPingAsync(ipAddress, 1000)
                Return If(reply.Status = IPStatus.Success, "Online", "Offline")
            End Using
        Catch ex As Exception
            Debug.WriteLine($"Ping error for {ipAddress}: {ex.Message}")
            Return "Offline"
        End Try
    End Function

    ' ── TASK-3: Settings ───────────────────────────────────────────────────────

    Private Sub tsbSettings_Click(sender As Object, e As EventArgs) Handles tsbSettings.Click
        Dim settings = AppSettings.Instance
        Using dlg As New FormSettings()
            dlg.LoadFrom(settings)
            dlg.Facts.DeviceCount = dataTable.Rows.Count
            dlg.Facts.ColumnCount = dataTable.Columns.Count
            dlg.Facts.DpiScale = DeviceDpi / 96.0F
            dlg.DeviceListPath = IO.Path.GetFullPath(filePath)
            Dim accepted = (dlg.ShowDialog(Me) = DialogResult.OK)
            ' The page shown last is window state, not a setting value: kept in memory either way, saved with OK.
            settings.LastSettingsPage = dlg.LastPage
            If accepted Then
                dlg.CommitTo(settings)
                settings.Save()
                Theme.SetMode(Theme.ModeOf(settings.ThemeName))
                ApplyAppearance()
            End If
        End Using
    End Sub

    ' ── TASK-6: Sync with router (DHCP) ─────────────────────────────────────────

    Private Async Sub tsbSyncRouter_Click(sender As Object, e As EventArgs) Handles tsbSyncRouter.Click
        Dim host = AppSettings.Instance.RouterHost
        Dim pwd = AppSettings.Instance.GetRouterPassword()
        If String.IsNullOrWhiteSpace(host) OrElse String.IsNullOrEmpty(pwd) Then
            MessageBox.Show("Set the router address and admin password in Settings first.",
                            "Sync Router", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        DataGridView1.EndEdit()
        BindingContext(dataTable).EndCurrentEdit()
        tsbSyncRouter.Enabled = False
        tsbSyncRouter.Text = "Syncing..."

        Dim summary As New RouterSync.SyncSummary With {.Notes = New List(Of String)()}
        Dim client As RouterClient = Nothing
        Try
            client = New RouterClient(host, AppSettings.Instance.RouterUser, pwd)
            Await client.LoginAsync()
            Dim leases = Await client.GetLeasesAsync()
            Dim reservations = Await client.GetReservationsAsync()

            ' Async event handlers resume on the UI thread, so DataTable mutation is already marshalled.
            summary = RouterSync.MergeFromRouter(dataTable, leases, reservations, summary)
            summary.SkippedNoMac = CountPushSkipped()

            For Each resv In RouterSync.ComputePushSet(dataTable, reservations)
                If Await client.SetReservationAsync(resv.Mac, resv.Ip, resv.Comment) Then
                    summary.Pushed += 1
                End If
            Next

            If summary.RowsUpdated > 0 OrElse summary.Pushed > 0 Then isDataModified = True
            DataGridView1.Refresh()
            MessageBox.Show(
                $"Leases read: {summary.LeasesRead}" & Environment.NewLine &
                $"Reservations read: {summary.ReservationsRead}" & Environment.NewLine &
                $"Rows updated: {summary.RowsUpdated}" & Environment.NewLine &
                $"Blanks filled: {summary.BlanksFilled}" & Environment.NewLine &
                $"Reservations pushed: {summary.Pushed}" & Environment.NewLine &
                $"Skipped (no MAC): {summary.SkippedNoMac}",
                "Sync Router", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            UserMessages.ShowError(Me, "Sync Router", "Couldn't sync with the router.",
                                   "Check the router address and admin password in Settings, then try again.", ex)
        Finally
            client?.Dispose()
            tsbSyncRouter.Enabled = True
            tsbSyncRouter.Text = "Sync Router"
        End Try
    End Sub

    ''' <summary>Counts rows that have a valid IPv4 but no MAC, so they cannot be pushed as reservations.</summary>
    Private Function CountPushSkipped() As Integer
        Dim n As Integer = 0
        For Each row As DataRow In dataTable.Rows
            Dim mac = row(Col.Mac)?.ToString().Trim()
            Dim ip = row(Col.IP4)?.ToString().Trim()
            Dim parsed As Net.IPAddress = Nothing
            If String.IsNullOrEmpty(mac) AndAlso Not String.IsNullOrEmpty(ip) AndAlso Net.IPAddress.TryParse(ip, parsed) Then
                n += 1
            End If
        Next
        Return n
    End Function

    ' ── TASK-4: Add by IP ──────────────────────────────────────────────────────

    Private Function ParseIpRange(rangeStr As String) As List(Of String)
        Dim result As New List(Of String)
        If Not FormSettings.ValidateIpRange(rangeStr) Then Return result

        Dim pattern = "^(\d{1,3}\.\d{1,3}\.\d{1,3})\.(\d{1,3})-(\d{1,3})$"
        Dim m = Regex.Match(rangeStr.Trim(), pattern)
        If Not m.Success Then Return result

        Dim prefix = m.Groups(1).Value
        Dim startOctet = Integer.Parse(m.Groups(2).Value)
        Dim endOctet = Integer.Parse(m.Groups(3).Value)

        For i = startOctet To endOctet
            result.Add($"{prefix}.{i}")
        Next
        Return result
    End Function

    Private Async Sub tsbAddByIp_Click(sender As Object, e As EventArgs) Handles tsbAddByIp.Click
        Dim rangeStr = AppSettings.Instance.IpRange
        Dim ipList = ParseIpRange(rangeStr)

        If ipList.Count = 0 Then
            MessageBox.Show(
                $"Couldn't read the range ""{rangeStr}""." & Environment.NewLine &
                "Open Settings and check the range.",
                "Range Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        tsbAddByIp.Enabled = False
        tsbAddByIp.Text = "Scanning..."
        Try
            Dim result = Await ScanNetworkAsync(ipList)
            MessageBox.Show(
                $"Found on network: {result.Found}" & Environment.NewLine &
                $"Added: {result.Added}" & Environment.NewLine &
                $"Skipped (already in table): {result.Skipped}",
                "Scan complete", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Finally
            tsbAddByIp.Enabled = True
            tsbAddByIp.Text = "Add by IP"
        End Try
    End Sub

    Private Async Function ScanNetworkAsync(ipList As List(Of String)) As Task(Of (Found As Integer, Added As Integer, Skipped As Integer))
        Dim semaphore As New SemaphoreSlim(20)
        Dim total = ipList.Count
        Dim completed As Integer = 0
        Dim onlineDevices As New List(Of (Ip As String, Hostname As String, Mac As String))
        Dim lockObj As New Object()

        Dim pingTasks = ipList.Select(Async Function(ip)
                                          Await semaphore.WaitAsync()
                                          Try
                                              Dim status = Await PingHostAsync(ip)
                                              If status = "Online" Then
                                                  Dim hostname = Await ResolveHostnameAsync(ip)
                                                  Dim mac = Await GetMacFromArpAsync(ip)
                                                  SyncLock lockObj
                                                      onlineDevices.Add((Ip:=ip, Hostname:=hostname, Mac:=mac))
                                                  End SyncLock
                                              End If
                                              Me.Invoke(Sub()
                                                            completed += 1
                                                            tsbAddByIp.Text = $"Scanning... ({completed}/{total})"
                                                        End Sub)
                                          Finally
                                              semaphore.Release()
                                          End Try
                                      End Function).ToList()

        Await Task.WhenAll(pingTasks)

        Dim existingIps As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each row As DataRow In dataTable.Rows
            Dim ip4 = row(Col.IP4)?.ToString().Trim()
            If Not String.IsNullOrEmpty(ip4) Then existingIps.Add(ip4)
            Dim ip6 = row(Col.IP6)?.ToString().Trim()
            If Not String.IsNullOrEmpty(ip6) Then existingIps.Add(ip6)
        Next

        Dim added As Integer = 0
        Dim skipped As Integer = 0
        Dim now = DateTime.Now.ToString(Col.DateFormat)

        Dim maxRowNum As Integer = 0
        For Each row As DataRow In dataTable.Rows
            Dim num As Integer
            If Integer.TryParse(row(Col.RowNum)?.ToString().Trim(), num) Then
                maxRowNum = Math.Max(maxRowNum, num)
            End If
        Next

        For Each device In onlineDevices
            If existingIps.Contains(device.Ip) Then
                skipped += 1
            Else
                Dim newRow = dataTable.NewRow()
                newRow(Col.Status) = "Online"
                newRow(Col.RowNum) = maxRowNum + added + 1
                newRow(Col.Mac) = device.Mac
                newRow(Col.IP4) = device.Ip
                newRow(Col.IP6) = ""
                newRow(Col.Name) = device.Hostname
                newRow(Col.CreatedAt) = now
                newRow(Col.ModifiedAt) = now
                dataTable.Rows.Add(newRow)
                existingIps.Add(device.Ip)
                added += 1
            End If
        Next

        If added > 0 Then
            isDataModified = True
            ' IP and MAC sorts rebuild the rows once instead of keeping a view sort, so new rows are placed explicitly.
            ApplySort()
        End If
        Return (onlineDevices.Count, added, skipped)
    End Function

    ' ── TASK-5: Sort ─────────────────────────────────────────────────────────

    Private Sub SortMenuItem_Click(sender As Object, e As EventArgs) _
        Handles tsbSortByName.Click, tsbSortByIp.Click, tsbSortByMac.Click,
                tsbSortByGroup.Click, tsbSortByCreatedAt.Click, tsbSortByModifiedAt.Click
        Dim menuItem = TryCast(sender, ToolStripMenuItem)
        If menuItem Is Nothing Then Return
        Dim column = menuItem.Tag?.ToString()
        If String.IsNullOrEmpty(column) Then Return
        If _sortColumn = column Then
            _sortAscending = Not _sortAscending
        Else
            _sortColumn = column
            _sortAscending = True
        End If
        ApplySort()
    End Sub

    Private Sub ApplySort()
        If String.IsNullOrEmpty(_sortColumn) Then Return
        If Not dataTable.Columns.Contains(_sortColumn) Then Return

        Select Case _sortColumn
            Case Col.IP4
                PhysicallySortRows(Function(r) IpToSortKey(r(Col.IP4)?.ToString()))
            Case Col.Mac
                PhysicallySortRows(Function(r) MacToSortKey(r(Col.Mac)?.ToString()))
            Case Else
                dataTable.DefaultView.Sort = $"{_sortColumn} {If(_sortAscending, "ASC", "DESC")}"
        End Select

        Dim dirSymbol = If(_sortAscending, "▲", "▼")
        tsbSortBy.Text = $"Sort: {_sortColumn} {dirSymbol}"
        For Each item As ToolStripMenuItem In tsbSortBy.DropDownItems.OfType(Of ToolStripMenuItem)()
            item.Checked = (item.Tag?.ToString() = _sortColumn)
        Next
    End Sub

    Private Sub PhysicallySortRows(keySelector As Func(Of DataRow, String))
        Dim snapshot = dataTable.AsEnumerable().ToList()
        Dim sorted As List(Of DataRow)
        If _sortAscending Then
            sorted = snapshot.OrderBy(keySelector).ToList()
        Else
            sorted = snapshot.OrderByDescending(keySelector).ToList()
        End If

        Dim wasModified = isDataModified
        dataTable.DefaultView.Sort = ""
        Dim items = sorted.Select(Function(r) r.ItemArray).ToList()
        dataTable.Rows.Clear()
        For Each itemArray In items
            dataTable.Rows.Add(itemArray)
        Next
        isDataModified = wasModified
    End Sub

    Private Function IpToSortKey(ip As String) As String
        If String.IsNullOrEmpty(ip?.Trim()) Then Return ""
        Try
            Dim parts = ip.Trim().Split("."c)
            If parts.Length = 4 Then
                Return String.Join(".", parts.Select(Function(p) CInt(p).ToString("D3")))
            End If
        Catch
        End Try
        Return ip
    End Function

    Private Function MacToSortKey(mac As String) As String
        If String.IsNullOrEmpty(mac?.Trim()) Then Return ""
        Return mac.Trim().Replace(":", "").Replace("-", "").ToUpper().PadLeft(12, "0"c)
    End Function

    ' ── Network utilities ──────────────────────────────────────────────────────

    Private Async Function ResolveHostnameAsync(ipAddress As String) As Task(Of String)
        Try
            Dim entry = Await System.Net.Dns.GetHostEntryAsync(ipAddress)
            Return entry.HostName
        Catch
            Return ""
        End Try
    End Function

    Private Async Function GetMacFromArpAsync(ipAddress As String) As Task(Of String)
        Try
            Dim psi As New ProcessStartInfo("arp", $"-a {ipAddress}") With {
                .RedirectStandardOutput = True,
                .UseShellExecute = False,
                .CreateNoWindow = True
            }
            Dim proc = Process.Start(psi)
            If proc Is Nothing Then Return ""
            Dim output = Await proc.StandardOutput.ReadToEndAsync()
            Await proc.WaitForExitAsync()
            proc.Dispose()
            Dim m = Regex.Match(output, "[\da-fA-F]{2}-[\da-fA-F]{2}-[\da-fA-F]{2}-[\da-fA-F]{2}-[\da-fA-F]{2}-[\da-fA-F]{2}")
            If m.Success Then Return m.Value.ToUpper().Replace("-", ":")
        Catch ex As Exception
            Debug.WriteLine($"ARP error for {ipAddress}: {ex.Message}")
        End Try
        Return ""
    End Function

End Class
