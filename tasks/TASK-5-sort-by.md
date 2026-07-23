# TASK-5 — Кнопка "Сортировать по" (выпадающий список)

## Контекст проекта
- Язык: VB.NET, Windows Forms, .NET 8
- Файлы задачи: `Form1.vb`, `Form1.Designer.vb`
- Данные: `DataTable dataTable` → `DataGridView1`
- Зависимости:
  - **TASK-0**: должен существовать `toolStripMain`.
  - **TASK-1**: колонки `Status`, `IP`, `Name`, `MAC`, `Group`, `CreatedAt`, `ModifiedAt` должны присутствовать в `dataTable`.
- Текущий `DataGridView1` использует `dataTable` как `DataSource` → сортировка реализуется через `dataTable.DefaultView.Sort`.

---

## Цель задачи
Добавить в `toolStripMain` кнопку с выпадающим списком **"Сортировать по"**.  
Пункты меню: по имени, по IP, по MAC-адресу, по группе, по дате создания, по дате изменения.  
При повторном выборе того же пункта — переключать направление сортировки (ASC → DESC → ASC).

---

## Детальные шаги реализации

### Шаг 1 — Добавить `ToolStripDropDownButton` в `Form1.Designer.vb`

```vb
Me.tsbSortBy = New System.Windows.Forms.ToolStripDropDownButton()
Me.tsbSortByName = New System.Windows.Forms.ToolStripMenuItem()
Me.tsbSortByIp = New System.Windows.Forms.ToolStripMenuItem()
Me.tsbSortByMac = New System.Windows.Forms.ToolStripMenuItem()
Me.tsbSortByGroup = New System.Windows.Forms.ToolStripMenuItem()
Me.tsbSortByCreatedAt = New System.Windows.Forms.ToolStripMenuItem()
Me.tsbSortByModifiedAt = New System.Windows.Forms.ToolStripMenuItem()

' DropDownButton
Me.tsbSortBy.Name = "tsbSortBy"
Me.tsbSortBy.Text = "Сортировать по"
Me.tsbSortBy.DisplayStyle = ToolStripItemDisplayStyle.Text
Me.tsbSortBy.ShowDropDownArrow = True
Me.tsbSortBy.DropDownItems.AddRange(New ToolStripItem() {
    Me.tsbSortByName,
    Me.tsbSortByIp,
    Me.tsbSortByMac,
    Me.tsbSortByGroup,
    Me.tsbSortByCreatedAt,
    Me.tsbSortByModifiedAt
})

' Пункты меню
Me.tsbSortByName.Name = "tsbSortByName"
Me.tsbSortByName.Text = "По имени"
Me.tsbSortByName.Tag = "Name"

Me.tsbSortByIp.Name = "tsbSortByIp"
Me.tsbSortByIp.Text = "По IP"
Me.tsbSortByIp.Tag = "IP"

Me.tsbSortByMac.Name = "tsbSortByMac"
Me.tsbSortByMac.Text = "По MAC-адресу"
Me.tsbSortByMac.Tag = "MAC"

Me.tsbSortByGroup.Name = "tsbSortByGroup"
Me.tsbSortByGroup.Text = "По группе"
Me.tsbSortByGroup.Tag = "Group"

Me.tsbSortByCreatedAt.Name = "tsbSortByCreatedAt"
Me.tsbSortByCreatedAt.Text = "По дате создания"
Me.tsbSortByCreatedAt.Tag = "CreatedAt"

Me.tsbSortByModifiedAt.Name = "tsbSortByModifiedAt"
Me.tsbSortByModifiedAt.Text = "По дате изменения"
Me.tsbSortByModifiedAt.Tag = "ModifiedAt"
```

Добавить в `toolStripMain.Items`:
```vb
Me.toolStripMain.Items.AddRange(New ToolStripItem() {
    Me.tsbSave, Me.tsbRefreshOnline, Me.tsbSettings, Me.tsbAddByIp,
    New ToolStripSeparator(),
    Me.tsbSortBy
})
```

Объявить поля:
```vb
Friend WithEvents tsbSortBy As ToolStripDropDownButton
Friend WithEvents tsbSortByName As ToolStripMenuItem
Friend WithEvents tsbSortByIp As ToolStripMenuItem
Friend WithEvents tsbSortByMac As ToolStripMenuItem
Friend WithEvents tsbSortByGroup As ToolStripMenuItem
Friend WithEvents tsbSortByCreatedAt As ToolStripMenuItem
Friend WithEvents tsbSortByModifiedAt As ToolStripMenuItem
```

### Шаг 2 — Добавить состояние сортировки в `Form1.vb`

В начало класса `Form1` добавить поля:

```vb
Private _sortColumn As String = ""
Private _sortAscending As Boolean = True
```

### Шаг 3 — Реализовать общий обработчик сортировки в `Form1.vb`

Все семь пунктов меню ведут к одному методу через `Tag`:

```vb
Private Sub SortMenuItem_Click(sender As Object, e As EventArgs) _
    Handles tsbSortByName.Click, tsbSortByIp.Click, tsbSortByMac.Click,
            tsbSortByGroup.Click, tsbSortByCreatedAt.Click, tsbSortByModifiedAt.Click

    Dim menuItem = TryCast(sender, ToolStripMenuItem)
    If menuItem Is Nothing Then Return

    Dim column = menuItem.Tag?.ToString()
    If String.IsNullOrEmpty(column) Then Return

    ' Если та же колонка — переключить направление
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

    ' Проверить, что колонка существует в dataTable
    If Not dataTable.Columns.Contains(_sortColumn) Then Return

    Dim direction = If(_sortAscending, "ASC", "DESC")
    dataTable.DefaultView.Sort = $"{_sortColumn} {direction}"

    ' Обновить заголовок кнопки, чтобы показать активную сортировку
    Dim dirSymbol = If(_sortAscending, "▲", "▼")
    tsbSortBy.Text = $"Сортировка: {_sortColumn} {dirSymbol}"

    ' Убрать отметку у всех пунктов, поставить у активного
    For Each item As ToolStripMenuItem In tsbSortBy.DropDownItems.OfType(Of ToolStripMenuItem)()
        item.Checked = (item.Tag?.ToString() = _sortColumn)
    Next
End Sub
```

### Шаг 4 — Сбросить заголовок кнопки при загрузке

В `Form1_Load` после `LoadCsvFile()` и `ConfigureDataGridView()` добавить:

```vb
tsbSortBy.Text = "Сортировать по"
```

---

## Поведение сортировки по типу данных

| Колонка | Тип данных в `dataTable` | Ожидаемая сортировка |
|---|---|---|
| `Name` | `String` | Лексикографическая |
| `IP` | `String` | Лексикографическая (⚠️ не числовая, см. ниже) |
| `MAC` | `String` | Лексикографическая |
| `Group` | `String` | Лексикографическая |
| `CreatedAt` | `String` ("yyyy-MM-dd HH:mm:ss") | Лексикографическая = хронологическая при таком формате |
| `ModifiedAt` | `String` ("yyyy-MM-dd HH:mm:ss") | Лексикографическая = хронологическая при таком формате |

> ⚠️ **IP-сортировка**: при типе данных `String` сортировка `192.168.1.10` < `192.168.1.2` (лексикографически).  
> Если требуется числовая сортировка по IP — необходимо добавить вспомогательную колонку `IpSortKey` типа `Int64` (вычисляется один раз при загрузке/добавлении) и сортировать по ней.  
> **По умолчанию реализовать лексикографическую сортировку**, числовую вынести как дополнительное улучшение (v2).

---

## Поведение при крайних случаях

| Ситуация | Ожидаемое поведение |
|---|---|
| Таблица пустая | Сортировка применяется без ошибок (просто нет строк) |
| Колонка с выбранным именем отсутствует в `dataTable` | Метод `ApplySort` возвращается без действия |
| Повторный выбор той же колонки | Переключает ASC → DESC, заголовок кнопки меняет символ ▲/▼ |
| Добавление новых строк после сортировки | `DefaultView.Sort` сохраняется, новые строки встают на нужную позицию автоматически |

---

## Файлы к изменению

| Файл | Что меняется |
|---|---|
| `Form1.Designer.vb` | Добавить `tsbSortBy` и 6 `ToolStripMenuItem` в `toolStripMain` |
| `Form1.vb` | Поля `_sortColumn`, `_sortAscending`; методы `SortMenuItem_Click`, `ApplySort`; сброс заголовка в `Form1_Load` |

---

## Критерии приёмки

- [ ] Кнопка "Сортировать по" с выпадающим списком отображается в `toolStripMain`.
- [ ] Выпадающий список содержит 6 пунктов: По имени, По IP, По MAC-адресу, По группе, По дате создания, По дате изменения.
- [ ] При выборе любого пункта таблица сортируется по соответствующей колонке по возрастанию (ASC).
- [ ] При повторном выборе того же пункта — сортировка меняется на DESC; третий клик — снова ASC.
- [ ] Заголовок кнопки отображает активную колонку и символ ▲/▼.
- [ ] Активный пункт меню отмечен галочкой (`Checked = True`).
- [ ] Строки, добавленные кнопкой "Добавить по IP" (TASK-4), автоматически встают на правильную позицию.
- [ ] Проект собирается без ошибок.

---

## Оценка трудозатрат
**2–3 часа** (добавление контролов, реализация логики, тестирование).
