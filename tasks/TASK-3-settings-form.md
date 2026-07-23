# TASK-3 — Окно настроек и IP-диапазон

## Контекст проекта
- Язык: VB.NET, Windows Forms, .NET 8
- Файлы задачи: `Form1.vb`, `Form1.Designer.vb`, новые файлы `FormSettings.vb` и `FormSettings.Designer.vb`
- Зависимости:
  - **TASK-0** должна быть выполнена: должен существовать `toolStripMain As ToolStrip`.
- Настройки: `My.Settings` (пользовательские настройки приложения, сохраняются между запусками).
- Проект: `internal_IP_manager.vbproj`

---

## Цель задачи
Добавить кнопку **"Настройки"** в `toolStripMain`.  
При нажатии открывается модальное окно `FormSettings` с полем для ввода IP-диапазона.  
Диапазон сохраняется в `My.Settings.IpRange` и используется в TASK-4.

---

## Детальные шаги реализации

### Шаг 1 — Добавить пользовательскую настройку `IpRange`

В Visual Studio: **Project → Properties → Settings**.  
Добавить строковую настройку:

| Name | Type | Scope | Default Value |
|---|---|---|---|
| `IpRange` | `String` | User | `192.168.1.1-225` |

Это создаст запись в `My Project\Settings.settings` и сделает доступным `My.Settings.IpRange`.

### Шаг 2 — Создать форму `FormSettings.vb`

Создать новый файл `FormSettings.vb` (Windows Form):

```vb
Public Class FormSettings

    Public Property IpRange As String

    Private Sub FormSettings_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        txtIpRange.Text = IpRange
    End Sub

    Private Sub btnOk_Click(sender As Object, e As EventArgs) Handles btnOk.Click
        Dim value = txtIpRange.Text.Trim()
        If Not ValidateIpRange(value) Then
            MessageBox.Show(
                "Неверный формат диапазона." & Environment.NewLine &
                "Допустимый формат: A.B.C.S-E" & Environment.NewLine &
                "Пример: 192.168.1.1-225" & Environment.NewLine &
                "Условия: S и E — целые числа от 1 до 254, S < E.",
                "Ошибка ввода",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning)
            Return
        End If
        IpRange = value
        Me.DialogResult = DialogResult.OK
        Me.Close()
    End Sub

    Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        Me.DialogResult = DialogResult.Cancel
        Me.Close()
    End Sub

    ''' <summary>
    ''' Проверяет формат "A.B.C.S-E":
    ''' - первые три октета — числа 0..255
    ''' - S и E — числа 1..254, S < E
    ''' </summary>
    Friend Shared Function ValidateIpRange(value As String) As Boolean
        If String.IsNullOrWhiteSpace(value) Then Return False

        ' Ожидаемый формат: 3 октета, точка, диапазон последнего октета через дефис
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
```

### Шаг 3 — Создать `FormSettings.Designer.vb`

```vb
<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class FormSettings
    Inherits System.Windows.Forms.Form

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.lblIpRange = New System.Windows.Forms.Label()
        Me.txtIpRange = New System.Windows.Forms.TextBox()
        Me.btnOk = New System.Windows.Forms.Button()
        Me.btnCancel = New System.Windows.Forms.Button()
        Me.SuspendLayout()
        '
        'lblIpRange
        '
        Me.lblIpRange.Location = New System.Drawing.Point(12, 15)
        Me.lblIpRange.Name = "lblIpRange"
        Me.lblIpRange.Size = New System.Drawing.Size(120, 20)
        Me.lblIpRange.Text = "IP-диапазон:"
        '
        'txtIpRange
        '
        Me.txtIpRange.Location = New System.Drawing.Point(138, 12)
        Me.txtIpRange.Name = "txtIpRange"
        Me.txtIpRange.Size = New System.Drawing.Size(170, 23)
        Me.txtIpRange.TabIndex = 0
        '
        'btnOk
        '
        Me.btnOk.Location = New System.Drawing.Point(138, 50)
        Me.btnOk.Name = "btnOk"
        Me.btnOk.Size = New System.Drawing.Size(80, 27)
        Me.btnOk.TabIndex = 1
        Me.btnOk.Text = "OK"
        Me.btnOk.UseVisualStyleBackColor = True
        '
        'btnCancel
        '
        Me.btnCancel.Location = New System.Drawing.Point(228, 50)
        Me.btnCancel.Name = "btnCancel"
        Me.btnCancel.Size = New System.Drawing.Size(80, 27)
        Me.btnCancel.TabIndex = 2
        Me.btnCancel.Text = "Отмена"
        Me.btnCancel.UseVisualStyleBackColor = True
        '
        'FormSettings
        '
        Me.AcceptButton = Me.btnOk
        Me.CancelButton = Me.btnCancel
        Me.ClientSize = New System.Drawing.Size(330, 95)
        Me.Controls.Add(Me.lblIpRange)
        Me.Controls.Add(Me.txtIpRange)
        Me.Controls.Add(Me.btnOk)
        Me.Controls.Add(Me.btnCancel)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "FormSettings"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Настройки"
        Me.ResumeLayout(False)
        Me.PerformLayout()
    End Sub

    Friend WithEvents lblIpRange As Label
    Friend WithEvents txtIpRange As TextBox
    Friend WithEvents btnOk As Button
    Friend WithEvents btnCancel As Button
End Class
```

### Шаг 4 — Добавить кнопку в `Form1.Designer.vb`

```vb
Me.tsbSettings = New System.Windows.Forms.ToolStripButton()

Me.tsbSettings.Name = "tsbSettings"
Me.tsbSettings.Text = "Настройки"
Me.tsbSettings.DisplayStyle = ToolStripItemDisplayStyle.Text
Me.tsbSettings.ToolTipText = "Настройки программы"
```

Добавить в `toolStripMain.Items`:
```vb
Me.toolStripMain.Items.AddRange(New ToolStripItem() {Me.tsbSave, Me.tsbRefreshOnline, Me.tsbSettings})
```

Объявить поле:
```vb
Friend WithEvents tsbSettings As ToolStripButton
```

### Шаг 5 — Добавить обработчик в `Form1.vb`

```vb
Private Sub tsbSettings_Click(sender As Object, e As EventArgs) Handles tsbSettings.Click
    Using dlg As New FormSettings()
        dlg.IpRange = My.Settings.IpRange
        If dlg.ShowDialog(Me) = DialogResult.OK Then
            My.Settings.IpRange = dlg.IpRange
            My.Settings.Save()
        End If
    End Using
End Sub
```

---

## Правила валидации диапазона (полная спецификация)

Метод `FormSettings.ValidateIpRange(value As String) As Boolean`:

- Формат: `A.B.C.S-E`
  - `A`, `B`, `C` — октеты 0..255
  - `S` — начальное значение последнего октета, 1..254
  - `E` — конечное значение последнего октета, 1..254
  - Обязательно: `S < E`
- Примеры валидных значений: `192.168.1.1-225`, `10.0.0.50-100`
- Примеры невалидных: `192.168.1.225-1` (S > E), `192.168.1.0-256` (E > 254), `192.168.1`, `192.168.1.abc-def`

---

## Файлы к изменению / созданию

| Файл | Действие |
|---|---|
| `My Project\Settings.settings` | Добавить настройку `IpRange = "192.168.1.1-225"` |
| `FormSettings.vb` | Создать новый файл |
| `FormSettings.Designer.vb` | Создать новый файл |
| `Form1.Designer.vb` | Добавить `tsbSettings` в `toolStripMain` |
| `Form1.vb` | Добавить обработчик `tsbSettings_Click` |

---

## Критерии приёмки

- [ ] Кнопка "Настройки" отображается в `toolStripMain`.
- [ ] При нажатии открывается модальное окно `FormSettings`.
- [ ] Поле `txtIpRange` заполнено текущим значением из `My.Settings.IpRange`.
- [ ] По умолчанию (первый запуск) отображается `192.168.1.1-225`.
- [ ] Нажатие OK с корректным диапазоном — сохраняет значение и закрывает окно.
- [ ] Нажатие OK с некорректным диапазоном — показывает сообщение об ошибке, окно не закрывается.
- [ ] Нажатие "Отмена" — закрывает окно без сохранения.
- [ ] После сохранения новое значение используется при следующем вызове "Добавить по IP" (TASK-4).
- [ ] Значение сохраняется между перезапусками программы.
- [ ] Проект собирается без ошибок.

---

## Оценка трудозатрат
**2–4 часа** (создание формы, валидация, интеграция с My.Settings).
