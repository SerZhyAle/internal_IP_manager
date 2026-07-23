Public Class FormSettings

    Public Property IpRange As String
    Public Property RouterHost As String
    Public Property RouterUser As String
    Public Property RouterPassword As String

    Private lblRouterHost As Label
    Private lblRouterUser As Label
    Private lblRouterPassword As Label
    Private txtRouterHost As TextBox
    Private txtRouterUser As TextBox
    Private txtRouterPassword As TextBox

    Private Sub FormSettings_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        BuildRouterControls()
        txtIpRange.Text = IpRange
        txtRouterHost.Text = RouterHost
        txtRouterUser.Text = RouterUser
        txtRouterPassword.Text = RouterPassword
    End Sub

    ''' <summary>
    ''' Builds the router-access controls in code so the VS-generated designer file stays
    ''' untouched (it is a read-only zone), then grows the dialog and relocates the buttons.
    ''' </summary>
    Private Sub BuildRouterControls()
        lblRouterHost = New Label With {.AutoSize = True, .Location = New Drawing.Point(12, 47), .Text = "Router:"}
        txtRouterHost = New TextBox With {.Location = New Drawing.Point(110, 44), .Size = New Drawing.Size(200, 23), .TabIndex = 1}
        lblRouterUser = New Label With {.AutoSize = True, .Location = New Drawing.Point(12, 77), .Text = "Login:"}
        txtRouterUser = New TextBox With {.Location = New Drawing.Point(110, 74), .Size = New Drawing.Size(200, 23), .TabIndex = 2}
        lblRouterPassword = New Label With {.AutoSize = True, .Location = New Drawing.Point(12, 107), .Text = "Password:"}
        txtRouterPassword = New TextBox With {.Location = New Drawing.Point(110, 104), .Size = New Drawing.Size(200, 23), .TabIndex = 3, .UseSystemPasswordChar = True}

        Me.Controls.Add(lblRouterHost)
        Me.Controls.Add(txtRouterHost)
        Me.Controls.Add(lblRouterUser)
        Me.Controls.Add(txtRouterUser)
        Me.Controls.Add(lblRouterPassword)
        Me.Controls.Add(txtRouterPassword)

        Me.ClientSize = New Drawing.Size(324, 185)
        btnOk.Location = New Drawing.Point(110, 145)
        btnCancel.Location = New Drawing.Point(210, 145)
        btnOk.TabIndex = 4
        btnCancel.TabIndex = 5
    End Sub

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim value = txtIpRange.Text.Trim()
        If Not ValidateIpRange(value) Then
            MessageBox.Show(
                "Invalid range format." & Environment.NewLine &
                "Valid format: A.B.C.S-E" & Environment.NewLine &
                "Example: 192.168.1.1-225" & Environment.NewLine &
                "Conditions: S and E are integers from 1 to 254, S < E.",
                "Invalid Input",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)
            Return
        End If
        IpRange = value
        RouterHost = txtRouterHost.Text.Trim()
        RouterUser = txtRouterUser.Text.Trim()
        RouterPassword = txtRouterPassword.Text
        Me.DialogResult = DialogResult.OK
        Me.Close()
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        Me.DialogResult = DialogResult.Cancel
        Me.Close()
    End Sub

    ''' <summary>
    ''' Validates the format "A.B.C.S-E":
    ''' first three octets 0–255, S and E — 1–254, S &lt; E.
    ''' </summary>
    Friend Shared Function ValidateIpRange(value As String) As Boolean
        If String.IsNullOrWhiteSpace(value) Then Return False

        Dim pattern = "^(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3})-(\d{1,3})$"
        Dim m = System.Text.RegularExpressions.Regex.Match(value.Trim(), pattern)
        If Not m.Success Then Return False

        Dim o1, o2, o3, startOctet, endOctet As Integer
        If Not Integer.TryParse(m.Groups(1).Value, o1) OrElse o1 > 255 Then Return False
        If Not Integer.TryParse(m.Groups(2).Value, o2) OrElse o2 > 255 Then Return False
        If Not Integer.TryParse(m.Groups(3).Value, o3) OrElse o3 > 255 Then Return False
        If Not Integer.TryParse(m.Groups(4).Value, startOctet) Then Return False
        If Not Integer.TryParse(m.Groups(5).Value, endOctet) Then Return False
        If startOctet < 1 OrElse startOctet > 254 Then Return False
        If endOctet < 1 OrElse endOctet > 254 Then Return False
        If startOctet >= endOctet Then Return False

        Return True
    End Function

End Class
