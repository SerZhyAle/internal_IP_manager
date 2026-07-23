# TASK-0 — Перемещение панели кнопок и адаптивная таблица

## Контекст проекта
- Язык: VB.NET, Windows Forms, .NET 8
- Файлы задачи: `Form1.Designer.vb`, `Form1.vb`
- Текущее состояние:
  - `DataGridView1` — `Dock = DockStyle.Top`, размер 800×400, прибит к верху формы.
  - `btnSave` — одиночная кнопка, расположена вручную по координатам `(12, 406)`, ниже таблицы.
  - Форма: `ClientSize = (800, 450)`, `Name = "Form1"`, `Text = "IP Editor"`.

---

## Цель задачи
Переместить все кнопки управления **над** таблицей в единую панель инструментов (`ToolStrip`).  
Настроить `DataGridView1` так, чтобы он растягивался вместе с окном по ширине и высоте.

---

## Детальные шаги реализации

### Шаг 1 — Добавить `ToolStrip` в `Form1.Designer.vb`

Добавить контрол `ToolStrip` с именем `toolStripMain`:

```vb
Me.toolStripMain = New System.Windows.Forms.ToolStrip()
```

Свойства:
- `Name = "toolStripMain"`
- `Dock = DockStyle.Top`
- `Location = New Point(0, 0)`
- `TabIndex = 2`

Перенести существующую кнопку `btnSave` из отдельного `Button` в `ToolStripButton`:
- Старый `btnSave` (тип `System.Windows.Forms.Button`) — **удалить** из `InitializeComponent` и из поля `Friend WithEvents btnSave As Button`.
- Добавить `ToolStripButton` с именем `tsbSave`:
  - `Text = "Сохранить"`
  - `Name = "tsbSave"`
  - `DisplayStyle = ToolStripItemDisplayStyle.Text`

Добавить `tsbSave` в `toolStripMain.Items`.

Обновить декларацию полей в конце `Form1.Designer.vb`:
```vb
Friend WithEvents toolStripMain As ToolStrip
Friend WithEvents tsbSave As ToolStripButton
```

> ⚠️ Удалить строку `Friend WithEvents btnSave As Button` — она будет заменена на `tsbSave`.

### Шаг 2 — Настроить `DataGridView1` в `Form1.Designer.vb`

Изменить свойства `DataGridView1`:
- Убрать `Dock = DockStyle.Top`.
- Задать:
  ```vb
  Me.DataGridView1.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
  Me.DataGridView1.Location = New System.Drawing.Point(0, toolStripMain.Height)
  Me.DataGridView1.Size = New System.Drawing.Size(800, 421)
  ```
  > Высота: `ClientSize.Height − toolStripMain.Height` = 450 − 29 ≈ 421.

### Шаг 3 — Порядок добавления контролов на форму

В `Me.Controls.Add(...)` порядок важен (первый добавленный = нижний слой):
```vb
Me.Controls.Add(Me.DataGridView1)
Me.Controls.Add(Me.toolStripMain)
```
`ToolStrip` с `Dock = Top` автоматически займёт верхнюю полосу.

### Шаг 4 — Обновить обработчик события в `Form1.vb`

Заменить строку подписки на событие `btnSave.Click` → `tsbSave.Click`:
```vb
' Было:
Private Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click

' Стало:
Private Sub tsbSave_Click(sender As Object, e As EventArgs) Handles tsbSave.Click
```

---

## Файлы к изменению

| Файл | Что меняется |
|---|---|
| `Form1.Designer.vb` | Добавить `ToolStrip`, удалить старый `Button`, изменить Anchor/Dock у `DataGridView1` |
| `Form1.vb` | Переименовать обработчик `btnSave_Click` → `tsbSave_Click` |

---

## Не входит в эту задачу
- Добавление новых кнопок (`btnRefreshOnline`, `btnSettings` и др.) — это TASK-2, TASK-3 и т.д.
- Логика сохранения — не меняется.

---

## Критерии приёмки

- [ ] `ToolStrip` отображается вверху формы, кнопка "Сохранить" находится в нём.
- [ ] `DataGridView1` начинается сразу под `ToolStrip` и занимает всё оставшееся пространство.
- [ ] При ручном изменении размера окна таблица растягивается вправо и вниз без пустых областей.
- [ ] Кнопка "Сохранить" работает (вызывает `SaveCsvFile()`).
- [ ] Проект собирается без ошибок.

---

## Оценка трудозатрат
**1–2 часа** (изменения только в Designer.vb и одна строка в Form1.vb).
