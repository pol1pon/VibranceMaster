<p align="center">
  <img src="docs/screenshots/logo.png" alt="VibranceMaster Logo" width="96" height="96" />
</p>

<h1 align="center">VibranceMaster</h1>

<p align="center">
  Лёгкий нативный аналог <b>VibranceGUI</b> для Windows с поддержкой <b>NVIDIA (NVAPI)</b> и <b>AMD (ADL2)</b>, управлением <b>Контрастом, Яркостью и Гаммой</b>, несколькими пресетами на одну игру и современным тёмным интерфейсом.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11%20(x64)-0B1326?style=for-the-badge&logo=windows&logoColor=FF6B1A" alt="Windows" />
  <img src="https://img.shields.io/badge/GPU-NVIDIA%20%2B%20AMD-101A30?style=for-the-badge&color=FF6B1A" alt="NVIDIA + AMD" />
  <img src="https://img.shields.io/badge/Stack-C%23%20%2F%20WPF%20(.NET%204.8)-101A30?style=for-the-badge&color=38BDF8" alt="C# WPF" />
  <img src="https://img.shields.io/badge/Size-~162%20KB%20Standalone-101A30?style=for-the-badge&color=4ADE80" alt="162 KB" />
</p>

---

## ✨ Возможности

- **Универсальная поддержка GPU**:
  - **NVIDIA** — нативный `nvapi64.dll` (Digital Vibrance `50% – 100%`).
  - **AMD** — нативный `atiadlxx.dll` / ADL2 (Display Saturation `100 – 200`).
- **Расширенная настройка цвета по каждому монитору**:
  - **Насыщенность** (Digital Vibrance / Saturation)
  - **Контраст** (`-50 .. +50`)
  - **Яркость** (`-50 .. +50`)
  - **Гамма** (`0.50 .. 2.00`) с сохранением и восстановлением исходной калибровки при выходе
  - Удобные стеклянные ползунки **и ручной ввод точных чисел** с клавиатуры
- **Несколько профилей для одной игры**:
  - Создавайте сколько угодно пресетов под один и тот же `.exe` (например, *«CS2 — Яркий»* и *«CS2 — Тёмные карты»*).
  - Быстрое переключение между пресетами в 1 клик в окне или **прямо из системного трея**.
  - Кнопка **«Тест 3с»** для мгновенного предпросмотра настроек.
- **Мгновенное автопереключение**:
  - Работает через `SetWinEventHook` + `QueryFullProcessImageName` (корректно определяет игры под античитами с повышенными правами).
  - Режим **«Только монитор игры»** и **«По мониторам»**.
- **Сохранение, экспорт и импорт**:
  - Атомарное автосохранение в `%AppData%\VibranceMaster\settings.json`.
  - Экспорт и импорт отдельных профилей или полного бэкапа в `.json`.
- **Системный трей и автозапуск**:
  - Сворачивание в трей, запуск с Windows (`--minimized`) и автономный `.exe` (~162 КБ) без сторонних библиотек.

---

## 📸 Скриншоты

### Профили игр и настройка цвета
Управление пресетами, добавление игр по `.exe` или из списка запущенных окон, точная настройка Насыщенности, Контраста, Яркости и Гаммы, предпросмотр на 3 секунды и экспорт/импорт в `.json`:

<p align="center">
  <img src="docs/screenshots/tab_profiles.png" alt="Вкладка Игры — VibranceMaster" width="820" />
</p>

### Независимое управление мониторами
Отдельные базовые параметры рабочего стола для каждого подключённого дисплея с автоматическим определением GPU и разрешения:

<p align="center">
  <img src="docs/screenshots/tab_monitors.png" alt="Вкладка Мониторы — VibranceMaster" width="820" />
</p>

### Настройки, автозапуск и бэкап
Автозапуск с Windows, поведение при закрытии и Alt+Tab, а также экспорт/импорт всех профилей:

<p align="center">
  <img src="docs/screenshots/tab_settings.png" alt="Вкладка Настройки — VibranceMaster" width="820" />
</p>

---

## 🚀 Запуск и сборка

### Готовый запуск
Приложение собирается в один автономный файл `bin\Release\VibranceMaster.exe` (~162 КБ) и не требует установки .NET SDK или сторонних библиотек (используется встроенный в Windows 10/11 `.NET Framework 4.8`).

### Сборка из исходников
Клонируйте репозиторий и выполните в PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Готовый файл появится в `bin\Release\VibranceMaster.exe`.

---

## 📁 Структура проекта

```text
VibranceMaster/
├── Assets/
│   └── app.ico                    # Многоразмерная иконка (16–256 px)
├── Gpu/
│   ├── DisplayDevice.cs           # Модель дисплея и преобразование шкал NVIDIA/AMD
│   ├── NvidiaVibranceBackend.cs   # Нативный P/Invoke к nvapi64.dll
│   ├── AmdVibranceBackend.cs      # Нативный P/Invoke к atiadlxx.dll (ADL2)
│   ├── GammaRampController.cs     # Per-monitor Контраст / Яркость / Гамма (GDI32)
│   └── VibranceManager.cs         # Единый менеджер дисплеев
├── Models/
│   └── AppSettings.cs             # Профили, атомарное сохранение и экспорт/импорт JSON
├── Services/
│   ├── WindowMonitorService.cs    # Отслеживание активного окна и монитора игры
│   ├── TrayIconService.cs         # Системный трей и быстрое переключение пресетов
│   └── AutoStartService.cs        # Автозапуск с Windows (HKCU\...\Run)
├── UI/
│   ├── Theme.cs                   # Тёмно-синяя/оранжевая тема, стеклянные контролы и анимации
│   ├── MainWindow.cs              # Главное окно приложения
│   └── ProcessPickerWindow.cs     # Выбор запущенного окна в 1 клик
├── build.ps1                      # Сборка автономного .exe через встроенный csc.exe
├── generate_icon.ps1              # Генератор иконки app.ico
└── VibranceMaster.csproj          # Файл проекта C# / WPF
```
