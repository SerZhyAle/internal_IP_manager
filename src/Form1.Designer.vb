<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class Form1
    Inherits System.Windows.Forms.Form

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.toolStripMain = New System.Windows.Forms.ToolStrip()
        Me.tsbSave = New System.Windows.Forms.ToolStripButton()
        Me.tsbRefreshOnline = New System.Windows.Forms.ToolStripButton()
        Me.tsbSettings = New System.Windows.Forms.ToolStripButton()
        Me.tsbAddByIp = New System.Windows.Forms.ToolStripButton()
        Me.tsbSortBy = New System.Windows.Forms.ToolStripDropDownButton()
        Me.tsbSortByName = New System.Windows.Forms.ToolStripMenuItem()
        Me.tsbSortByIp = New System.Windows.Forms.ToolStripMenuItem()
        Me.tsbSortByMac = New System.Windows.Forms.ToolStripMenuItem()
        Me.tsbSortByGroup = New System.Windows.Forms.ToolStripMenuItem()
        Me.tsbSortByCreatedAt = New System.Windows.Forms.ToolStripMenuItem()
        Me.tsbSortByModifiedAt = New System.Windows.Forms.ToolStripMenuItem()
        Me.DataGridView1 = New System.Windows.Forms.DataGridView()
        Me.toolStripMain.SuspendLayout()
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'toolStripMain
        '
        Me.toolStripMain.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.tsbSave, Me.tsbRefreshOnline, Me.tsbSettings, Me.tsbAddByIp, New System.Windows.Forms.ToolStripSeparator(), Me.tsbSortBy})
        Me.toolStripMain.Location = New System.Drawing.Point(0, 0)
        Me.toolStripMain.Name = "toolStripMain"
        Me.toolStripMain.Size = New System.Drawing.Size(800, 25)
        Me.toolStripMain.TabIndex = 0
        '
        'tsbSave
        '
        Me.tsbSave.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text
        Me.tsbSave.Name = "tsbSave"
        Me.tsbSave.Text = "Save"
        '
        'tsbRefreshOnline
        '
        Me.tsbRefreshOnline.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text
        Me.tsbRefreshOnline.Name = "tsbRefreshOnline"
        Me.tsbRefreshOnline.Text = "Refresh Online"
        Me.tsbRefreshOnline.ToolTipText = "Check availability of all devices via Ping"
        '
        'tsbSettings
        '
        Me.tsbSettings.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text
        Me.tsbSettings.Name = "tsbSettings"
        Me.tsbSettings.Text = "Settings"
        Me.tsbSettings.ToolTipText = "Application settings"
        '
        'tsbAddByIp
        '
        Me.tsbAddByIp.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text
        Me.tsbAddByIp.Name = "tsbAddByIp"
        Me.tsbAddByIp.Text = "Add by IP"
        Me.tsbAddByIp.ToolTipText = "Add all devices from IP range"
        '
        'tsbSortBy
        '
        Me.tsbSortBy.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text
        Me.tsbSortBy.DropDownItems.AddRange(New System.Windows.Forms.ToolStripItem() {Me.tsbSortByName, Me.tsbSortByIp, Me.tsbSortByMac, Me.tsbSortByGroup, Me.tsbSortByCreatedAt, Me.tsbSortByModifiedAt})
        Me.tsbSortBy.Name = "tsbSortBy"
        Me.tsbSortBy.ShowDropDownArrow = True
        Me.tsbSortBy.Text = "Sort by"
        '
        'tsbSortByName
        '
        Me.tsbSortByName.Name = "tsbSortByName"
        Me.tsbSortByName.Tag = "Name"
        Me.tsbSortByName.Text = "By name"
        '
        'tsbSortByIp
        '
        Me.tsbSortByIp.Name = "tsbSortByIp"
        Me.tsbSortByIp.Tag = "IP4"
        Me.tsbSortByIp.Text = "By IP4"
        '
        'tsbSortByMac
        '
        Me.tsbSortByMac.Name = "tsbSortByMac"
        Me.tsbSortByMac.Tag = "MAC Address"
        Me.tsbSortByMac.Text = "By MAC address"
        '
        'tsbSortByGroup
        '
        Me.tsbSortByGroup.Name = "tsbSortByGroup"
        Me.tsbSortByGroup.Tag = "Group"
        Me.tsbSortByGroup.Text = "By group"
        '
        'tsbSortByCreatedAt
        '
        Me.tsbSortByCreatedAt.Name = "tsbSortByCreatedAt"
        Me.tsbSortByCreatedAt.Tag = "Created At"
        Me.tsbSortByCreatedAt.Text = "By created date"
        '
        'tsbSortByModifiedAt
        '
        Me.tsbSortByModifiedAt.Name = "tsbSortByModifiedAt"
        Me.tsbSortByModifiedAt.Tag = "Updated At"
        Me.tsbSortByModifiedAt.Text = "By modified date"
        '
        'DataGridView1
        '
        Me.DataGridView1.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        Me.DataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.DataGridView1.Location = New System.Drawing.Point(0, 25)
        Me.DataGridView1.Name = "DataGridView1"
        Me.DataGridView1.Size = New System.Drawing.Size(800, 425)
        Me.DataGridView1.TabIndex = 1
        '
        'Form1
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(800, 450)
        Me.Controls.Add(Me.DataGridView1)
        Me.Controls.Add(Me.toolStripMain)
        Me.Name = "Form1"
        Me.Text = "IP Manager"
        Me.toolStripMain.ResumeLayout(False)
        Me.toolStripMain.PerformLayout()
        CType(Me.DataGridView1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()
    End Sub

    Friend WithEvents toolStripMain As System.Windows.Forms.ToolStrip
    Friend WithEvents tsbSave As System.Windows.Forms.ToolStripButton
    Friend WithEvents tsbRefreshOnline As System.Windows.Forms.ToolStripButton
    Friend WithEvents tsbSettings As System.Windows.Forms.ToolStripButton
    Friend WithEvents tsbAddByIp As System.Windows.Forms.ToolStripButton
    Friend WithEvents tsbSortBy As System.Windows.Forms.ToolStripDropDownButton
    Friend WithEvents tsbSortByName As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tsbSortByIp As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tsbSortByMac As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tsbSortByGroup As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tsbSortByCreatedAt As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents tsbSortByModifiedAt As System.Windows.Forms.ToolStripMenuItem
    Friend WithEvents DataGridView1 As System.Windows.Forms.DataGridView
End Class