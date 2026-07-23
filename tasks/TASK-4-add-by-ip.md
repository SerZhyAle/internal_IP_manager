# TASK-4 — Кнопка "Добавить по IP" (сканирование сети)

## Контекст проекта
- Язык: VB.NET, Windows Forms, .NET 8
- Файлы задачи: `Form1.vb`, `Form1.Designer.vb`
- Данные хранятся в `DataTable dataTable`, отображаются в `DataGridView1`, сохраняются в `ipnew.txt`.
- Зависимости:
  - **TASK-0**: должен существовать `toolStripMain`.
  - **TASK-1**: в `dataTable` должна быть колонка `Status`; колонки `IP`, `Name`, `MAC`, `Group`, `CreatedAt`, `ModifiedAt` уже есть.
  - **TASK-2**: метод `PingHostAsync(ip)` уже реализован — переиспользуется здесь.
  - **TASK-3**: `AppSettings.Instance.IpRange` содержит строку диапазона; `FormSettings.ValidateIpRange()` доступна.
- Метод `ValidateIpRange` доступен как `FormSettings.ValidateIpRange(value)`.

---

## Цель задачи
Кнопка **"Добавить по IP"** сканирует сеть в заданном диапазоне:
1. Разобрать диапазон из `AppSettings.Instance.IpRange` (формат `A.B.C.S-E`).
2. **Параллельно пропинговать** все адреса диапазона (переиспользовать `PingHostAsync` из TASK-2).
3. В таблицу добавить **только те IP, которые ответили** (`status = "Online"`).
4. Адреса, уже присутствующие в таблице, — пропустить (дедубликация по колонке `IP`).
5. По завершении показать итог: найдено / добавлено / пропущено.

---

## Детальные шаги реализации

### Шаг 1 — Добавить кнопку в `Form1.Designer.vb`

```vb
Me.tsbAddByIp = New System.Windows.Forms.ToolStripButton()

Me.tsbAddByIp.Name        = "tsbAddByIp"
Me.tsbAddByIp.Text        = "Добавить по IP"
Me.tsbAddByIp.DisplayStyle = ToolStripItemDisplayStyle.Text
Me.tsbAddByIp.ToolTipText  = "Найти устройства в IP-диапазоне и добавить онлайн-узлы"
```

Добавить в `toolStripMain.Items` (после остальных кнопок):
```vb
Me.toolStripMain.Items.AddRange(New ToolStripItem() {
    Me.tsbSave, Me.tsbRefreshOnline, Me.tsbSettings, Me.tsbAddByIp
})
```

Объявить поле:
```vb
Friend WithEvents tsbAddByIp As ToolStripButton
```

### Шаг 2 — Вспомогательный метод `ParseIpRange()` в `Form1.vb`

Разбирает строку `"A.B.C.S-E"` и возвращает список IP-адресов для сканирования:

```vb
Private Function ParseIpRange(rangeStr As String) As List(Of String)
    Dim result As New List(Of String)
    If Not FormSettings.ValidateIpRange(rangeStr) Then Return result

    Dim pattern = "^(\d{1,3}\.\d{1,3}\.\d{1,3})\.(\d{1,3})-(\d{1,3})$"
    Dim m = Regex.Match(rangeStr.Trim(), pattern)
    If Not m.Success Then Return result

    Dim prefix     = m.Groups(1).Value
    Dim startOctet = Integer.Parse(m.Groups(2).Value)
    Dim endOctet   = Integer.Parse(m.Groups(3).Value)

    For i = startOctet To endOctet
        result.Add($"{prefix}.{i}")
    Next
    Return result
End Function
```

### Шаг 3 — Обработчик `tsbAddByIp_Click` (Async) в `Form1.vb`

Кнопка блокируется на время сканирования, после — показывает итог:

```vb
Private Async Sub tsbAddByIp_Click(sender As Object, e As EventArgs) Handles tsbAddByIp.Click
    Dim rangeStr = AppSettings.Instance.IpRange
    Dim ipList   = ParseIpRange(rangeStr)

    If ipList.Count = 0 Then
        MessageBox.Show(
            $"Не удалось разобрать диапазон: ""{rangeStr}""." & Environment.NewLine &
            "Проверьте настройки (кнопка ""Настройки"").",
            "Ошибка диапазона", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Return
    End If

    tsbAddByIp.Enabled = False
    tsbAddByIp.Text    = "Поиск..."
    Try
        Dim result = Await ScanNetworkAsync(ipList)
        MessageBox.Show(
            $"Найдено в сети: {result.Found}"          & Environment.NewLine &
            $"Добавлено: {result.Added}"               & Environment.NewLine &
            $"Пропущено (уже в таблице): {result.Skipped}",
            "Сканирование завершено", MessageBoxButtons.OK, MessageBoxIcon.Information)
    Finally
        tsbAddByIp.Enabled = True
        tsbAddByIp.Text    = "Добавить по IP"
    End Try
End Sub
```

### Шаг 4 — Метод `ScanNetworkAsync()` в `Form1.vb`

Переиспользует `PingHostAsync()` из TASK-2. Паттерн `SemaphoreSlim(20)` + `Task.WhenAll`.

```vb
Private Async Function ScanNetworkAsync(
    ipList As List(Of String)
) As Task(Of (Found As Integer, Added As Integer, Skipped As Integer))

    ' 1. Параллельный пинг
    Dim semaphore As New SemaphoreSlim(20)
    Dim onlineIps As New List(Of String)
    Dim lockObj   As New Object()

    Dim pingTasks = ipList.Select(Async Function(ip)
        Await semaphore.WaitAsync()
        Try
            If Await PingHostAsync(ip) = "Online" Then
                SyncLock lockObj
                    onlineIps.Add(ip)
                End SyncLock
            End If
        Finally
            semaphore.Release()
        End Try
    End Function).ToList()

    Await Task.WhenAll(pingTasks)

    ' 2. Добавить найденные устройства (UI-поток после Await)
    Dim existingIps As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    For Each row As DataRow In dataTable.Rows
        Dim ip = row("IP")?.ToString().Trim()
        If Not String.IsNullOrEmpty(ip) Then existingIps.Add(ip)
    Next

    Dim added  As Integer = 0
    Dim skipped As Integer = 0
    Dim now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")

    For Each ip In onlineIps
        If existingIps.Contains(ip) Then
            skipped += 1
        Else
            Dim newRow = dataTable.NewRow()
            newRow("Status")     = "Online"
            newRow("IP")         = ip
            newRow("Name")       = ""
            newRow("MAC")        = ""
            newRow("Group")      = ""
            newRow("CreatedAt")  = now
            newRow("ModifiedAt") = now
            dataTable.Rows.Add(newRow)
            existingIps.Add(ip)
            added += 1
        End If
    Next

    If added > 0 Then isDataModified = True
    Return (onlineIps.Count, added, skipped)
End Function
```

---

## UX-поведение кнопки во время сканирования

| Состояние | `tsbAddByIp.Text` | `tsbAddByIp.Enabled` |
|---|---|---|
| Ожидание нажатия | `"Добавить по IP"` | `True` |
| Идёт сканирование | `"Поиск..."` | `False` |
| Завершено / ошибка | `"Добавить по IP"` | `True` |

---

## Структура добавляемой строки

| Колонка | Значение |
|---|---|
| `Status` | `"Online"` (устройство ответило на пинг) |
| `IP` | Адрес из диапазона |
| `Name` / `MAC` / `Group` | `""` (пусто) |
| `CreatedAt` / `ModifiedAt` | `DateTime.Now` → `"yyyy-MM-dd HH:mm:ss"` |

---

## Файлы к изменению

| Файл | Что меняется |
|---|---|
| `Form1.Designer.vb` | Добавить `tsbAddByIp` (ToolStripButton), объявить поле |
| `Form1.vb` | `ParseIpRange()`, `tsbAddByIp_Click` (Async), `ScanNetworkAsync()` |

---

## Не входит в эту задачу
- Определение имени хоста (DNS resolve) — отдельная задача.
- Определение MAC-адреса — отдельная задача.
- Прогресс-бар (процент сканирования) — отдельная задача.

---

## Критерии приёмки

- [ ] Кнопка блокируется на время сканирования, текст меняется на `"Поиск..."`.
- [ ] После сканирования показывается диалог с тремя счётчиками: найдено / добавлено / пропущено.
- [ ] В таблицу добавляются **только** IP-адреса, ответившие на ICMP-ping.
- [ ] Новые строки имеют `Status = "Online"`, корректные `CreatedAt` и `ModifiedAt`.
- [ ] IP, уже присутствующие в таблице, не дублируются.
- [ ] Проект собирается без ошибок.

---

## Детальные шаги реализации

### Шаг 1 — Добавить кнопку в `Form1.Designer.vb`

```vb
Me.tsbAddByIp = New System.Windows.Forms.ToolStripButton()

Me.tsbAddByIp.Name = "tsbAddByIp"
Me.tsbAddByIp.Text = "Добавить по IP"
Me.tsbAddByIp.DisplayStyle = ToolStripItemDisplayStyle.Text
Me.tsbAddByIp.ToolTipText = "Добавить все устройства из IP-диапазона"
```

Добавить в `toolStripMain.Items` (после остальных кнопок):
```vb
Me.toolStripMain.Items.AddRange(New ToolStripItem() {
    Me.tsbSave, Me.tsbRefreshOnline, Me.tsbSettings, Me.tsbAddByIp
})
```

Объявить поле:
```vb
Friend WithEvents tsbAddByIp As ToolStripButton
```

### Шаг 2 — Добавить вспомогательный метод `ParseIpRange()` в `Form1.vb`

Метод разбирает строку вида `"A.B.C.S-E"` и возвращает список IP-адресов:

```vb
''' <summary>
''' Разбирает строку "A.B.C.S-E" и возвращает список всех IP от A.B.C.S до A.B.C.E включительно.
''' Возвращает пустой список при ошибке формата.
''' </summary>
Private Function ParseIpRange(rangeStr As String) As List(Of String)
    Dim result As New List(Of String)
    If Not FormSettings.ValidateIpRange(rangeStr) Then Return result

    Dim pattern = "^(\d{1,3}\.\d{1,3}\.\d{1,3})\.(\d{1,3})-(\d{1,3})$"
    Dim m = System.Text.RegularExpressions.Regex.Match(rangeStr.Trim(), pattern)
    If Not m.Success Then Return result

    Dim prefix = m.Groups(1).Value          ' "192.168.1"
    Dim startOctet = Integer.Parse(m.Groups(2).Value)
    Dim endOctet = Integer.Parse(m.Groups(3).Value)

    For i = startOctet To endOctet
        result.Add($"{prefix}.{i}")
    Next
    Return result
End Function
```

### Шаг 3 — Добавить обработчик `tsbAddByIp_Click` в `Form1.vb`

```vb
Private Sub tsbAddByIp_Click(sender As Object, e As EventArgs) Handles tsbAddByIp.Click
    Dim rangeStr = My.Settings.IpRange
    Dim ipList = ParseIpRange(rangeStr)

    If ipList.Count = 0 Then
        MessageBox.Show(
            $"Не удалось разобрать диапазон: ""{rangeStr}""." & Environment.NewLine &
            "Проверьте настройки (кнопка ""Настройки"").",
            "Ошибка диапазона",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning)
        Return
    End If

    ' Предупреждение при большом числе записей
    Const warnThreshold = 1024
    If ipList.Count > warnThreshold Then
        Dim confirm = MessageBox.Show(
            $"Диапазон содержит {ipList.Count} адресов. Продолжить?",
            "Подтверждение",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question)
        If confirm <> DialogResult.Yes Then Return
    End If

    ' Собрать множество уже существующих IP для быстрой проверки дубликатов
    Dim existingIps As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    For Each row As DataRow In dataTable.Rows
        Dim ip = row("IP")?.ToString().Trim()
        If Not String.IsNullOrEmpty(ip) Then
            existingIps.Add(ip)
        End If
    Next

    Dim addedCount = 0
    Dim skippedCount = 0
    Dim now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")

    For Each ip In ipList
        If existingIps.Contains(ip) Then
            skippedCount += 1
            Debug.WriteLine($"[AddByIp] Пропущен дубликат: {ip}")
            Continue For
        End If

        ' Добавить строку с дефолтными значениями
        Dim newRow = dataTable.NewRow()
        newRow("Status") = "NeverFound"
        newRow("IP") = ip
        newRow("Name") = ""
        newRow("MAC") = ""
        newRow("Group") = ""
        newRow("CreatedAt") = now
        newRow("ModifiedAt") = now
        dataTable.Rows.Add(newRow)

        existingIps.Add(ip)   ' предотвратить дубликаты внутри одного прохода
        addedCount += 1
    Next

    If addedCount > 0 Then
        isDataModified = True
    End If

    MessageBox.Show(
        $"Добавлено: {addedCount}" & Environment.NewLine &
        $"Пропущено (дубликаты): {skippedCount}",
        "Готово",
        MessageBoxButtons.OK,
        MessageBoxIcon.Information)
End Sub
```

---

## Поведение при крайних случаях

| Ситуация | Ожидаемое поведение |
|---|---|
| `My.Settings.IpRange` некорректный | Показать сообщение с предложением открыть настройки |
| Все IP из диапазона уже в таблице | Добавлено: 0, Пропущено: N — показать итоговое сообщение |
| Таблица не содержит колонок `IP`, `Name`, `MAC`, `Group`, `CreatedAt`, `ModifiedAt` | Выбросит исключение `ArgumentException` — необходимо убедиться, что TASK-1 выполнена |
| `ipnew.txt` не существует при запуске | Уже обрабатывается в существующем `LoadCsvFile()` |
| Диапазон > 1024 адресов | Показывается предупреждение с запросом подтверждения перед добавлением |

---

## Структура добавляемой строки

Для каждого нового IP добавляется строка `DataRow` со следующими значениями:

| Колонка | Значение при добавлении |
|---|---|
| `Status` | `"NeverFound"` |
| `IP` | Значение из диапазона, например `"192.168.1.5"` |
| `Name` | `""` (пусто) |
| `MAC` | `""` (пусто) |
| `Group` | `""` (пусто) |
| `CreatedAt` | `DateTime.Now` в формате `"yyyy-MM-dd HH:mm:ss"` |
| `ModifiedAt` | `DateTime.Now` в формате `"yyyy-MM-dd HH:mm:ss"` |

---

## Файлы к изменению

| Файл | Что меняется |
|---|---|
| `Form1.Designer.vb` | Добавить `tsbAddByIp` в `toolStripMain` |
| `Form1.vb` | Методы `tsbAddByIp_Click`, `ParseIpRange` |

---

## Критерии приёмки

- [ ] Кнопка "Добавить по IP" видна в `toolStripMain`.
- [ ] После нажатия строки добавляются в конец таблицы.
- [ ] IP-адреса перебираются от начального до конечного значения диапазона включительно.
- [ ] IP, уже присутствующие в таблице, пропускаются (нет дубликатов по полю `IP`).
- [ ] `isDataModified = True` если хотя бы одна строка добавлена (при закрытии предложит сохранить).
- [ ] Показывается итоговое сообщение с количеством добавленных и пропущенных.
- [ ] При некорректном диапазоне показывается понятное сообщение об ошибке.
- [ ] Диапазон > 1024 — запрос подтверждения перед добавлением.
- [ ] Проект собирается без ошибок.

---

## Оценка трудозатрат
**2–4 часа** (реализация парсера, проверка дубликатов, тестирование с реальным файлом).
