Imports System.Data

''' <summary>
''' UI-agnostic merge between the in-memory device table and the router's DHCP state.
''' Adds/updates only — never deletes a row or a reservation (TASK-6 policy). Conflict policy:
''' the app wins (its IP is pushed to the router). Matching is by MAC, falling back to IP4 for
''' rows that have no MAC yet.
''' </summary>
Friend Module RouterSync

    Friend Structure SyncSummary
        Public LeasesRead As Integer
        Public ReservationsRead As Integer
        Public RowsUpdated As Integer
        Public BlanksFilled As Integer
        Public Pushed As Integer
        Public SkippedNoMac As Integer
        Public Notes As List(Of String)
    End Structure

    ''' <summary>Applies router leases/reservations onto the table: sets the DHCP column and fills empty Name/MAC.</summary>
    Friend Function MergeFromRouter(table As DataTable, leases As List(Of RouterClient.DhcpLease),
                                    reservations As List(Of RouterClient.DhcpReservation),
                                    summary As SyncSummary) As SyncSummary
        summary.LeasesRead = leases.Count
        summary.ReservationsRead = reservations.Count

        Dim leaseByMac = ToMacMap(leases, Function(l) l.Mac)
        Dim leaseByIp = ToIpMap(leases, Function(l) l.Ip)
        Dim resvByMac = ToMacMap(reservations, Function(r) r.Mac)
        Dim resvByIp = ToIpMap(reservations, Function(r) r.Ip)

        For Each row As DataRow In table.Rows
            If row.RowState = DataRowState.Deleted Then Continue For
            Dim rowMac = NormMac(row(Col.Mac))
            Dim rowIp = SafeTrim(row(Col.IP4))

            Dim resvHit As Boolean = (rowMac <> "" AndAlso resvByMac.ContainsKey(rowMac)) OrElse
                                     (rowIp <> "" AndAlso resvByIp.ContainsKey(rowIp))
            Dim leaseHit As Boolean = (rowMac <> "" AndAlso leaseByMac.ContainsKey(rowMac)) OrElse
                                      (rowIp <> "" AndAlso leaseByIp.ContainsKey(rowIp))

            Dim newState = If(resvHit, "Reserved", If(leaseHit, "Lease", ""))
            Dim changed As Boolean = False

            If SafeTrim(row(Col.Dhcp)) <> newState Then
                row(Col.Dhcp) = newState
                changed = True
            End If

            ' Fill blank MAC / Name from the matching router record (mirrors Form1.SetDeviceStatus).
            Dim matchMac As String = ""
            Dim matchName As String = ""
            If rowMac <> "" AndAlso leaseByMac.ContainsKey(rowMac) Then
                matchName = leaseByMac(rowMac).Name
            ElseIf rowIp <> "" AndAlso leaseByIp.ContainsKey(rowIp) Then
                matchMac = leaseByIp(rowIp).Mac
                matchName = leaseByIp(rowIp).Name
            ElseIf rowIp <> "" AndAlso resvByIp.ContainsKey(rowIp) Then
                matchMac = resvByIp(rowIp).Mac
            End If

            If matchMac <> "" AndAlso SafeTrim(row(Col.Mac)) = "" Then
                row(Col.Mac) = matchMac
                summary.BlanksFilled += 1
                changed = True
            End If
            If matchName <> "" AndAlso SafeTrim(row(Col.Name)) = "" Then
                row(Col.Name) = matchName
                summary.BlanksFilled += 1
                changed = True
            End If

            If changed Then
                row(Col.ModifiedAt) = DateTime.Now.ToString(Col.DateFormat)
                summary.RowsUpdated += 1
            End If
        Next

        Return summary
    End Function

    ''' <summary>Reservations to push: every row with a MAC + valid IP4 whose router reservation is missing or differs (app-wins).</summary>
    Friend Function ComputePushSet(table As DataTable, reservations As List(Of RouterClient.DhcpReservation)) As List(Of RouterClient.DhcpReservation)
        Dim resvByMac = ToMacMap(reservations, Function(r) r.Mac)
        Dim push As New List(Of RouterClient.DhcpReservation)

        For Each row As DataRow In table.Rows
            If row.RowState = DataRowState.Deleted Then Continue For
            Dim mac = NormMac(row(Col.Mac))
            Dim ip = SafeTrim(row(Col.IP4))
            If mac = "" OrElse Not IsValidIpv4(ip) Then Continue For

            Dim needsPush As Boolean = True
            Dim existing As RouterClient.DhcpReservation = Nothing
            If resvByMac.TryGetValue(mac, existing) Then
                needsPush = Not String.Equals(existing.Ip, ip, StringComparison.OrdinalIgnoreCase)
            End If
            If needsPush Then
                push.Add(New RouterClient.DhcpReservation(mac, ip, SafeTrim(row(Col.Name)), True))
            End If
        Next

        Return push
    End Function

    Private Function ToMacMap(Of T)(items As List(Of T), macOf As Func(Of T, String)) As Dictionary(Of String, T)
        Dim map As New Dictionary(Of String, T)(StringComparer.OrdinalIgnoreCase)
        For Each it In items
            Dim m = macOf(it)
            If m <> "" Then map(m) = it
        Next
        Return map
    End Function

    Private Function ToIpMap(Of T)(items As List(Of T), ipOf As Func(Of T, String)) As Dictionary(Of String, T)
        Dim map As New Dictionary(Of String, T)(StringComparer.OrdinalIgnoreCase)
        For Each it In items
            Dim ip = ipOf(it)
            If ip <> "" Then map(ip) = it
        Next
        Return map
    End Function

    Private Function NormMac(value As Object) As String
        Return RouterClient.NormalizeMac(SafeTrim(value))
    End Function

    Private Function SafeTrim(value As Object) As String
        Return If(value Is Nothing OrElse value Is DBNull.Value, "", value.ToString().Trim())
    End Function

    Private Function IsValidIpv4(ip As String) As Boolean
        Dim parsed As Net.IPAddress = Nothing
        Return Net.IPAddress.TryParse(ip, parsed) AndAlso parsed.AddressFamily = Net.Sockets.AddressFamily.InterNetwork
    End Function

End Module
