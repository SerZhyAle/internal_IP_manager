# Техническое задание - IP Manager (обзор)

Реализовать набор UI и функциональных изменений для управления списком устройств.  
Проект: VB.NET · Windows Forms · .NET 8 · файл данных `ipnew.txt`

## Задачи (в порядке выполнения)

| # | Файл ТЗ | Суть | Оценка |
|---|---|---|---|
| 0 | [tasks/TASK-0-toolbar-and-layout.md](tasks/TASK-0-toolbar-and-layout.md) | Перенести кнопки в `ToolStrip`, таблица растягивается с окном | 1-2 ч |
| 1 | [tasks/TASK-1-status-column.md](tasks/TASK-1-status-column.md) | Первая колонка - цветовой индикатор статуса онлайн | 2-3 ч |
| 2 | [tasks/TASK-2-refresh-online.md](tasks/TASK-2-refresh-online.md) | Кнопка "Обновить онлайн" - async Ping всех устройств | 3-5 ч |
| 3 | [tasks/TASK-3-settings-form.md](tasks/TASK-3-settings-form.md) | Кнопка "Настройки" - форма с полем IP-диапазона | 2-4 ч |
| 4 | [tasks/TASK-4-add-by-ip.md](tasks/TASK-4-add-by-ip.md) | Кнопка "Добавить по IP" - добавить все IP из диапазона | 2-4 ч |
| 5 | [tasks/TASK-5-sort-by.md](tasks/TASK-5-sort-by.md) | Выпадающий список "Сортировать по" | 2-3 ч |

**Итого: ~12-21 ч**

## Порядок зависимостей

```
TASK-0 → TASK-1 → TASK-2
                → TASK-3 → TASK-4
TASK-0 → TASK-5
```

TASK-0 выполняется первой (создаёт `toolStripMain`).  
TASK-1 выполняется до TASK-2 (метод `SetDeviceStatus`).  
TASK-3 выполняется до TASK-4 (`My.Settings.IpRange`).  
TASK-5 независима от TASK-2, 3, 4.
