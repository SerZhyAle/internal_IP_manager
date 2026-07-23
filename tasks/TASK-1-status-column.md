# TASK-1 — Первая колонка: индикатор статуса "онлайн"

## Контекст проекта
- Язык: VB.NET, Windows Forms, .NET 8
- Файлы задачи: `Form1.vb`
- Данные: CSV-файл `ipnew.txt`. Таблица загружается в `DataTable dataTable`, отображается в `DataGridView1`.
- Текущие колонки формируются динамически из заголовков CSV. Предполагаемые колонки: `IP`, `Name`, `MAC`, `Group`, `CreatedAt`, `ModifiedAt`.
- Колонки строятся в методе `ConfigureDataGridView()`.

---

## Цель задачи
Добавить в **CSV-файл и модель данных** поле `Status`.  
Отображать первую колонку `DataGridView1` с цветовым индикатором по значению `Status`:

| Значение Status | Цвет фона | HEX | Описание |
|---|---|---|---|
| `""` / `"NeverFound"` | Белый | `#FFFFFF` | Устройство ни разу не проверялось |
| `"Online"` | Зелёный | `#28A745` | Устройство доступно |
| `"Offline"` | Серый | `#6C757D` | Устройство недоступно |

---

## Детальные шаги реализации

### Шаг 1 — Добавить колонку `Status` в CSV

Открыть `ipnew.txt` и убедиться, что в заголовочной строке есть поле `Status`.  
Если поля нет — добавить его **первым** в строку заголовков и добавить пустое значение во все существующие строки данных.

Пример строки заголовков после изменения:
```
"Status","IP","Name","MAC","Group","CreatedAt","ModifiedAt"
```

### Шаг 2 — Гарантировать наличие колонки `Status` при загрузке (`Form1.vb`)

В методе `LoadCsvFile()`, после построения колонок из CSV, добавить проверку:
```vb
If Not dataTable.Columns.Contains("Status") Then
    dataTable.Columns.Add("Status", GetType(String))
    ' Заполнить существующие строки значением по умолчанию
    For Each row As DataRow In dataTable.Rows
        row("Status") = "NeverFound"
    Next
End If
```

> Это страховка на случай старого файла без колонки `Status`.

### Шаг 3 — Разместить колонку `Status` первой в `ConfigureDataGridView()`

В методе `ConfigureDataGridView()` изменить порядок построения колонок:  
Сначала явно добавить колонку `Status`, затем остальные.

```vb
Private Sub ConfigureDataGridView()
    DataGridView1.AutoGenerateColumns = False
    DataGridView1.Columns.Clear()

    ' Первой — колонка статуса
    If dataTable.Columns.Contains("Status") Then
        Dim colStatus As New DataGridViewTextBoxColumn With {
            .DataPropertyName = "Status",
            .HeaderText = "●",
            .Name = "colStatus",
            .Width = 28,
            .ReadOnly = True
        }
        DataGridView1.Columns.Add(colStatus)
    End If

    ' Остальные колонки (пропускаем Status — уже добавлена)
    For Each column As DataColumn In dataTable.Columns
        If column.ColumnName = "Status" Then Continue For
        Dim col As New DataGridViewTextBoxColumn With {
            .DataPropertyName = column.ColumnName,
            .HeaderText = column.ColumnName,
            .Name = column.ColumnName
        }
        DataGridView1.Columns.Add(col)
    Next

    DataGridView1.DataSource = dataTable
    DataGridView1.AllowUserToAddRows = True
    DataGridView1.AllowUserToDeleteRows = True
    DataGridView1.EditMode = DataGridViewEditMode.EditOnEnter
    DataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
End Sub
```

### Шаг 4 — Добавить вспомогательную функцию `GetStatusColor()`

В `Form1.vb` добавить функцию:

```vb
Private Function GetStatusColor(status As String) As Color
    Select Case status?.Trim().ToLower()
        Case "online"
            Return ColorTranslator.FromHtml("#28A745")
        Case "offline"
            Return ColorTranslator.FromHtml("#6C757D")
        Case Else  ' "neverfound", "", Nothing
            Return Color.White
    End Select
End Function
```

### Шаг 5 — Подписаться на событие `CellFormatting` для покраски ячейки

В `Form1.vb` добавить обработчик:

```vb
Private Sub DataGridView1_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs) _
    Handles DataGridView1.CellFormatting

    ' Красим только первую колонку (colStatus)
    If e.ColumnIndex <> DataGridView1.Columns("colStatus").Index Then Return
    If e.RowIndex < 0 Then Return

    Dim row As DataRow = dataTable.Rows(e.RowIndex)
    Dim status As String = row("Status")?.ToString()

    e.CellStyle.BackColor = GetStatusColor(status)
    e.CellStyle.SelectionBackColor = GetStatusColor(status)
    e.Value = ""           ' Текст не отображается — только цвет
    e.FormattingApplied = True
End Sub
```

### Шаг 6 — Вспомогательный метод `SetDeviceStatus()` (публичный, для использования в TASK-2)

Добавить метод, который другие части программы будут вызывать для обновления статуса:

```vb
Friend Sub SetDeviceStatus(ipAddress As String, status As String)
    Dim rows = dataTable.Select($"IP = '{ipAddress}'")
    If rows.Length = 0 Then Return

    rows(0)("Status") = status
    rows(0)("ModifiedAt") = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
    DataGridView1.Refresh()
End Sub
```

---

## Файлы к изменению

| Файл | Что меняется |
|---|---|
| `ipnew.txt` | Добавить колонку `Status` первой в заголовок и пустые значения в строки |
| `Form1.vb` | `LoadCsvFile()` — проверка наличия колонки; `ConfigureDataGridView()` — порядок колонок; новые методы `GetStatusColor`, `SetDeviceStatus`; новый обработчик `CellFormatting` |

---

## Зависимости
- Зависит от TASK-0 (наличие `toolStripMain`), но может быть выполнена независимо.
- TASK-2 использует метод `SetDeviceStatus()`, поэтому эту задачу нужно завершить **до** TASK-2.

---

## Критерии приёмки

- [ ] Первая колонка таблицы отображается с шириной ~28px и заголовком `●`.
- [ ] Устройства с `Status = ""` или `"NeverFound"` — белый фон ячейки.
- [ ] Устройства с `Status = "Online"` — зелёный фон (`#28A745`).
- [ ] Устройства с `Status = "Offline"` — серый фон (`#6C757D`).
- [ ] Цвет сохраняется при выделении строки (не перекрывается синим selection-цветом).
- [ ] Загрузка старого `ipnew.txt` без колонки `Status` не вызывает ошибок.
- [ ] Проект собирается без ошибок.

---

## Оценка трудозатрат
**2–3 часа** (изменения в структуре данных + логика покраски + тест с реальным файлом).
