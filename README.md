<p align="center">
  <img src="docs/screenshots/logo.png" alt="VibranceMaster Logo" width="96" height="96" />
</p>

<h1 align="center">VibranceMaster</h1>

<p align="center">
  Лёгкий нативный аналог <b>VibranceGUI</b> для Windows 10/11 с поддержкой <b>NVIDIA (NVAPI)</b> и <b>AMD (ADL2)</b>, независимым управлением <b>Контрастом, Яркостью и Гаммой</b> на каждый монитор, динамическими профилями и строгим тёмным интерфейсом в стиле Windows 11 Fluent UI.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Version-v1.1.1-0F1117?style=for-the-badge&color=FF6B1A" alt="v1.1.1" />
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11%20(x64)-0F1117?style=for-the-badge&logo=windows&logoColor=FF6B1A" alt="Windows" />
  <img src="https://img.shields.io/badge/GPU-NVIDIA%20%2B%20AMD-101A30?style=for-the-badge&color=FF6B1A" alt="NVIDIA + AMD" />
  <img src="https://img.shields.io/badge/Stack-C%23%20%2F%20WPF%20(.NET%204.8)-101A30?style=for-the-badge&color=38BDF8" alt="C# WPF" />
  <img src="https://img.shields.io/badge/Size-~256%20KB%20Standalone-101A30?style=for-the-badge&color=34D399" alt="256 KB" />
</p>

---

## ✨ Возможности

- **Windows 11 Fluent Dark UI**:
  - Нативное оформление без рамок (`WindowChrome`) с корректной поддержкой Per-Monitor V2 DPI, сглаженным DirectWrite-шрифтом и плавными анимациями переходов.
  - Антиалиасинг скруглённых карточек, интерактивные ползунки с плавной подсветкой, унифицированные векторные тумблеры и контекстное меню пресетов (ПКМ) в едином тёмном стиле.
- **Универсальная поддержка GPU**:
  - **NVIDIA** — нативный `nvapi64.dll` (Digital Vibrance `50% – 100%`).
  - **AMD** — нативный `atiadlxx.dll` / ADL2 (Display Saturation `100 – 200`).
- **Динамическая калибровка для каждого монитора**:
  - **Насыщенность** (Digital Vibrance / Saturation), **Контраст** (`-50 .. +50`), **Яркость** (`-50 .. +50`), **Гамма** (`0.50 .. 2.00`) с восстановлением исходной калибровки при выходе.
  - Включение нескольких целевых дисплеев в одном профиле автоматически создаёт независимые карточки калибровки для каждого экрана.
  - Кнопка **«Определить экран»** во вкладке «Мониторы» подсвечивает номера дисплеев поверх экрана.
- **Несколько пресетов на одну игру**:
  - Создавайте сколько угодно пресетов под один `.exe`, переименовывайте, дублируйте, экспортируйте и удаляйте через тёмное контекстное меню (ПКМ) или переключайте прямо из системного трея.
  - Кнопка **«Тест 3с»** для мгновенного предпросмотра настроек.
- **Русский и английский язык интерфейса**:
  - Мгновенное переключение между **Русским** (по умолчанию) и **English** в настройках без перезапуска.
- **Мгновенное автопереключение и трей**:
  - Работает через `SetWinEventHook` + `QueryFullProcessImageName` (корректно определяет игры под античитами с повышенными правами).
  - Тёмное Fluent-меню системного трея, тихий автозапуск с Windows (`--minimized`) и пробуждение уже запущенного окна из трея при повторном запуске `.exe`.
  - Автоматическая проверка обновлений релизов на GitHub.

---

## 📸 Скриншоты

### Профили игр и калибровка цвета
Управление пресетами, выбор целевых дисплеев с независимыми карточками калибровки, добавление игр по `.exe` или из списка запущенных окон и предпросмотр на 3 секунды:

<p align="center">
  <img src="docs/screenshots/tab_profiles.png?raw=true&v=1.1.1" alt="Вкладка Профили — VibranceMaster" width="820" />
</p>

### Независимое управление мониторами
Отдельные базовые параметры рабочего стола для каждого подключённого дисплея с автоматическим определением GPU, разрешения, частоты обновления и кнопкой определения экрана:

<p align="center">
  <img src="docs/screenshots/tab_monitors.png?raw=true&v=1.1.1" alt="Вкладка Мониторы — VibranceMaster" width="820" />
</p>

### Настройки, язык, автозапуск и бэкап
Выбор языка (`Русский` / `English`), автозапуск с Windows, поведение при закрытии и Alt+Tab, а также экспорт/импорт всех профилей в `.json`:

<p align="center">
  <img src="docs/screenshots/tab_settings.png?raw=true&v=1.1.1" alt="Вкладка Настройки — VibranceMaster" width="820" />
</p>

---

## 📁 Структура проекта

```text
VibranceMaster/
├── Assets/
│   ├── app.ico                    # Многоразмерная иконка (16–256 px)
│   └── app.manifest               # Манифест Per-Monitor V2 DPI Awareness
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
│   ├── TrayIconService.cs         # Тёмное Fluent-меню системного трея
│   ├── AutoStartService.cs        # Автозапуск с Windows (HKCU\...\Run)
│   ├── Localization.cs            # Локализация интерфейса (RU / EN)
│   └── UpdateCheckerService.cs    # Проверка обновлений релизов GitHub
├── UI/
│   ├── Theme.cs                   # Fluent Dark палитра, векторные контролы и анимации
│   ├── MainWindow.cs              # Главное окно приложения
│   └── ProcessPickerWindow.cs     # Выбор запущенного окна или .exe файла
├── build.ps1                      # Сборка автономного .exe через встроенный csc.exe
├── generate_icon.ps1              # Генератор иконки app.ico
└── VibranceMaster.csproj          # Файл проекта C# / WPF
```

---

<p align="center">
  <sub>🤖 Проект создан с использованием искусственного интеллекта.</sub>
</p>
