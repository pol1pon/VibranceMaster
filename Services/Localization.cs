using System;
using System.Collections.Generic;

namespace VibranceMaster.Services
{
    public static class Loc
    {
        private static string _currentLanguage = "ru";

        public static string CurrentLanguage
        {
            get { return _currentLanguage; }
        }

        public static void SetLanguage(string lang)
        {
            if (string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase))
            {
                _currentLanguage = "en";
            }
            else
            {
                _currentLanguage = "ru";
            }
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            Dictionary<string, string> dict = (_currentLanguage == "en") ? En : Ru;
            string value;
            if (dict.TryGetValue(key, out value))
            {
                return value;
            }
            if (En.TryGetValue(key, out value))
            {
                return value;
            }
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        private static readonly Dictionary<string, string> Ru = new Dictionary<string, string>
        {
            // Navigation & Shell
            { "NavProfiles", "Профили" },
            { "NavMonitors", "Мониторы" },
            { "NavSettings", "Настройки" },
            { "NavActiveBadge", "АКТИВНО" },

            { "TitleStatusActive", "● Активно" },
            { "TitleStatusPaused", "● Пауза" },
            { "TitleStatusTest", "● Тест 3с" },
            { "TitleStatusGame", "● {0}" },

            { "SidebarGamesHeader", "ИГРЫ И ПРЕСЕТЫ" },
            { "SidebarAddGame", "+ Добавить игру" },
            { "SidebarDisplaysHeader", "ПОДКЛЮЧЁННЫЕ ДИСПЛЕИ" },
            { "SidebarRefreshDisplays", "↻ Обновить дисплеи" },
            { "SidebarInfoHeader", "ИНФОРМАЦИЯ" },
            { "SidebarAppVersion", "Версия" },
            { "SidebarAppSize", "Размер" },
            { "SidebarAppSizeVal", "~216 КБ Автономный" },
            { "SidebarGpuTech", "GPU" },
            { "SidebarGitHub", "Репозиторий GitHub" },

            { "StatusRunningBg", "Работает в фоне" },
            { "StatusTrayActive", "Трей активен" },
            { "StatusStandalone", "~216 КБ Автономный" },

            // Profiles Tab
            { "ProfilesNoProfileTitle", "Профиль не выбран" },
            { "ProfilesNoProfileSub", "Нажмите «+ Добавить игру», чтобы создать профиль." },
            { "ProfilesStatusAuto", "● Активно (Автопереключение)" },
            { "ProfilesStatusDisabled", "○ Отключено" },
            { "ProfilesStatusPaused", "● Автопереключение на паузе" },
            { "ProfilesPresetPrefix", "Пресет: " },
            { "ProfilesTest3s", "▷ Тест 3с" },
            { "ProfilesTesting", "Тест..." },
            { "ProfilesTargetDisplays", "Целевые дисплеи" },
            { "ProfilesNoTargetDisplay", "Включите хотя бы один целевой дисплей выше, чтобы настроить калибровку цвета." },
            { "ProfilesPrimaryTag", " (Основной)" },
            { "ProfilesColorCalibration", "Калибровка цвета" },
            { "ProfilesVibranceLabel", "Насыщенность" },
            { "ProfilesVibranceSub", "NVAPI • ADL2 | Диапазон 50% – 100%" },
            { "ProfilesContrastLabel", "Контрастность" },
            { "ProfilesContrastSub", "Диапазон -50 .. +50" },
            { "ProfilesBrightnessLabel", "Яркость" },
            { "ProfilesBrightnessSub", "Диапазон -50 .. +50" },
            { "ProfilesGammaLabel", "Гамма" },
            { "ProfilesGammaSub", "Диапазон 0.50 .. 2.00" },
            { "ProfilesSavePreset", "Сохранить пресет" },
            { "ProfilesSaved", "Сохранено ✓" },
            { "ProfilesDuplicate", "Дублировать" },
            { "ProfilesDelete", "Удалить" },
            { "ProfilesExportPreset", "Экспорт пресета" },
            { "ProfilesImport", "↑ Импорт" },
            { "ProfilesAddExe", "+ .exe" },
            { "ProfilesEditTooltip", "Редактировать профиль" },
            { "ProfilesDeleteTooltip", "Удалить профиль" },

            // Monitors Tab
            { "MonitorsTitle", "Управление дисплеями" },
            { "MonitorsSubtitle", "Настройка базовых цветов рабочего стола для каждого монитора" },
            { "MonitorsConnectedBadge", "{0} монитор(ов) подключено" },
            { "MonitorsConnectedOne", "1 монитор подключён" },
            { "MonitorsResetAll", "Сбросить всё" },
            { "MonitorsDisplayPrefix", "Дисплей {0}" },
            { "MonitorsPrimaryBadge", "(Основной)" },
            { "MonitorsSecondaryBadge", "(Дополнительный)" },
            { "MonitorsMetaFormat", "GPU: {0}  |  Разрешение: {1}  |  Статус: {2}" },
            { "MonitorsStatusPrimary", "Активен (Основной дисплей)" },
            { "MonitorsStatusActive", "Активен" },
            { "MonitorsBaselineTitle", "Базовые цвета рабочего стола" },
            { "MonitorsBaselineSub", "Применяются, когда игровые профили неактивны" },
            { "MonitorsBaselineVibranceSub", "Базовое значение по умолчанию: 50%" },
            { "MonitorsEditBaseline", "✎ Редактировать" },
            { "MonitorsEnableCustom", "Свой профиль цвета" },
            { "MonitorsSaveBaseline", "Сохранить базу" },
            { "MonitorsRevertChanges", "Отменить" },
            { "MonitorsIdentify", "◉ Определить экран" },

            // Settings Tab
            { "SettingsTitle", "Настройки приложения" },
            { "SettingsSubtitle", "Автозапуск, поведение в трее, автопереключение и резервные копии" },
            { "SettingsServiceRunning", "Служба активна" },
            { "SettingsServicePaused", "Служба на паузе" },
            { "SettingsResetSettings", "Сбросить настройки" },

            { "SettingsSystemTitle", "Система и автозапуск" },
            { "SettingsLanguage", "Язык интерфейса" },
            { "SettingsLanguageSub", "Мгновенное переключение языка всего приложения" },
            { "SettingsStartWindows", "Запускать с Windows" },
            { "SettingsStartWindowsSub", "Автоматический запуск при входе в систему" },
            { "SettingsStartMinimized", "Запускать свёрнутым в трей" },
            { "SettingsStartMinimizedSub", "Сворачивать в трей при автозапуске с Windows" },
            { "SettingsCloseToTray", "Сворачивать в трей при закрытии" },
            { "SettingsCloseToTraySub", "Закрытие окна сворачивает приложение в трей вместо выхода" },

            { "SettingsAutoSwitchTitle", "Поведение автопереключения" },
            { "SettingsGameMonitorOnly", "Только монитор игры" },
            { "SettingsGameMonitorOnlySub", "Применять интенсивность только на дисплее с запущенной игрой" },
            { "SettingsRestoreOnExit", "Восстанавливать цвета при выходе" },
            { "SettingsRestoreOnExitSub", "Возвращать базовые цвета рабочего стола при выходе или Alt-Tab" },
            { "SettingsHookMethod", "Метод отслеживания" },
            { "SettingsHookMethodSub", "SetWinEventHook + QueryFullProcessImageName" },
            { "SettingsHookPriority", "Высокий приоритет (Native)" },

            { "SettingsDataTitle", "Данные и резервные копии" },
            { "SettingsExportAll", "↓ Экспорт (.json)" },
            { "SettingsImportBackup", "↑ Импорт (.json)" },
            { "SettingsOpenAppData", "Открыть папку AppData" },
            { "SettingsAutoSaveFooter", "Автосохранение активно в %AppData%\\VibranceMaster\\settings.json" },

            { "SettingsEnvTitle", "Среда и оборудование" },
            { "SettingsGpuBackend", "GPU Backend" },
            { "SettingsFramework", "Платформа" },
            { "SettingsFrameworkDesc", "Нативный C# / WPF (.NET 4.8) • Без внешних зависимостей" },

            // Process Picker Window
            { "PickerTitle", "Выбрать запущенное приложение" },
            { "PickerSubtitle", "Выберите окно игры или приложения для добавления профиля интенсивности:" },
            { "PickerSearchTooltip", "Фильтр по заголовку окна или имени процесса" },
            { "PickerRefresh", "Обновить" },
            { "PickerCancel", "Отмена" },
            { "PickerAdd", "Добавить профиль" },
            { "PickerBrowseExe", "Выбрать .exe..." },

            // Context Menu
            { "CtxRename", "Изменить название" },
            { "CtxDuplicate", "Дублировать" },
            { "CtxExport", "Экспортировать" },
            { "CtxDelete", "Удалить" },

            // Update Checker
            { "UpdateAvailableTitle", "Доступно обновление {0}" },
            { "UpdateAvailableSub", "Нажмите, чтобы открыть релизы на GitHub" },
            { "UpdateBadgeShort", "Обновление {0}" },

            // Tray Icon
            { "TrayOpen", "Открыть VibranceMaster" },
            { "TrayStatusDesktop", "Режим: Рабочий стол" },
            { "TrayProfiles", "Профили игр" },
            { "TrayAutoOn", "Автопереключение: Вкл" },
            { "TrayAutoOff", "Автопереключение: Выкл" },
            { "TrayRefresh", "Обновить мониторы" },
            { "TrayExit", "Выход" },
            { "TrayNoProfiles", "(Нет профилей)" },

            // Dialogs & Prompts
            { "DialogAddGameTitle", "Добавить игру" },
            { "DialogAddGamePrompt", "Выберите способ добавления:\n• Да — выбрать из запущенных окон\n• Нет — указать .exe файл вручную" },
            { "DialogEditProfileTitle", "Редактировать профиль" },
            { "DialogProfileName", "Название:" },
            { "DialogProcessName", "Процесс (.exe):" },
            { "DialogSave", "Сохранить" },
            { "DialogCancel", "Отмена" },
            { "DialogConfirmDeleteTitle", "Удалить профиль" },
            { "DialogConfirmDeleteMsg", "Удалить профиль «{0}»?" },
            { "DialogConfirmResetTitle", "Сброс настроек" },
            { "DialogConfirmResetMsg", "Сбросить настройки приложения к значениям по умолчанию?" },
            { "DialogExportSuccess", "Профили успешно экспортированы." },
            { "DialogImportSuccess", "Импортировано профилей: {0}." },
            { "DialogErrorTitle", "Ошибка" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            // Navigation & Shell
            { "NavProfiles", "Profiles" },
            { "NavMonitors", "Monitors" },
            { "NavSettings", "Settings" },
            { "NavActiveBadge", "ACTIVE" },

            { "TitleStatusActive", "● Active" },
            { "TitleStatusPaused", "● Paused" },
            { "TitleStatusTest", "● Test 3s" },
            { "TitleStatusGame", "● {0}" },

            { "SidebarGamesHeader", "GAMES & PRESETS" },
            { "SidebarAddGame", "+ Add Game" },
            { "SidebarDisplaysHeader", "CONNECTED DISPLAYS" },
            { "SidebarRefreshDisplays", "↻ Refresh Displays" },
            { "SidebarInfoHeader", "INFORMATION" },
            { "SidebarAppVersion", "App Version" },
            { "SidebarAppSize", "Size" },
            { "SidebarAppSizeVal", "~216 KB Standalone" },
            { "SidebarGpuTech", "GPU Tech" },
            { "SidebarGitHub", "GitHub Repository" },

            { "StatusRunningBg", "Running in background" },
            { "StatusTrayActive", "Tray icon active" },
            { "StatusStandalone", "~216 KB Standalone" },

            // Profiles Tab
            { "ProfilesNoProfileTitle", "No Profile Selected" },
            { "ProfilesNoProfileSub", "Click \"+ Add Game\" to create a profile." },
            { "ProfilesStatusAuto", "● Active (Auto-switching)" },
            { "ProfilesStatusDisabled", "○ Disabled" },
            { "ProfilesStatusPaused", "● Auto-switching paused" },
            { "ProfilesPresetPrefix", "Preset: " },
            { "ProfilesTest3s", "▷ Test 3s" },
            { "ProfilesTesting", "Testing..." },
            { "ProfilesTargetDisplays", "Target Displays" },
            { "ProfilesNoTargetDisplay", "Enable at least one target display above to configure color calibration." },
            { "ProfilesPrimaryTag", " (Primary)" },
            { "ProfilesColorCalibration", "Color Calibration" },
            { "ProfilesVibranceLabel", "Digital Vibrance / Saturation" },
            { "ProfilesVibranceSub", "NVAPI • ADL2 | Range 50% – 100%" },
            { "ProfilesContrastLabel", "Contrast" },
            { "ProfilesContrastSub", "Range -50 .. +50" },
            { "ProfilesBrightnessLabel", "Brightness" },
            { "ProfilesBrightnessSub", "Range -50 .. +50" },
            { "ProfilesGammaLabel", "Gamma" },
            { "ProfilesGammaSub", "Range 0.50 .. 2.00" },
            { "ProfilesSavePreset", "Save Preset" },
            { "ProfilesSaved", "Saved ✓" },
            { "ProfilesDuplicate", "Duplicate" },
            { "ProfilesDelete", "Delete" },
            { "ProfilesExportPreset", "Export Preset" },
            { "ProfilesImport", "↑ Import" },
            { "ProfilesAddExe", "+ .exe" },
            { "ProfilesEditTooltip", "Edit profile" },
            { "ProfilesDeleteTooltip", "Delete profile" },

            // Monitors Tab
            { "MonitorsTitle", "Display Management" },
            { "MonitorsSubtitle", "Configure baseline desktop colors for each monitor" },
            { "MonitorsConnectedBadge", "{0} Monitors Connected" },
            { "MonitorsConnectedOne", "1 Monitor Connected" },
            { "MonitorsResetAll", "Reset All to Default" },
            { "MonitorsDisplayPrefix", "Display {0}" },
            { "MonitorsPrimaryBadge", "(Primary)" },
            { "MonitorsSecondaryBadge", "(Secondary)" },
            { "MonitorsMetaFormat", "GPU: {0}  |  Resolution: {1}  |  Status: {2}" },
            { "MonitorsStatusPrimary", "Active (Primary Display)" },
            { "MonitorsStatusActive", "Active" },
            { "MonitorsBaselineTitle", "Baseline Desktop Colors" },
            { "MonitorsBaselineSub", "Applied when no game profiles are active" },
            { "MonitorsBaselineVibranceSub", "Default baseline is 50%" },
            { "MonitorsEditBaseline", "✎ Edit Baseline" },
            { "MonitorsEnableCustom", "Enable custom color" },
            { "MonitorsSaveBaseline", "Save Baseline" },
            { "MonitorsRevertChanges", "Revert Changes" },
            { "MonitorsIdentify", "◉ Identify Display" },

            // Settings Tab
            { "SettingsTitle", "Application Settings" },
            { "SettingsSubtitle", "Configure startup, tray behavior, auto-switching and backups" },
            { "SettingsServiceRunning", "Service Running" },
            { "SettingsServicePaused", "Service Paused" },
            { "SettingsResetSettings", "Reset Settings" },

            { "SettingsSystemTitle", "System & Startup" },
            { "SettingsLanguage", "Interface Language" },
            { "SettingsLanguageSub", "Switch the application language immediately" },
            { "SettingsStartWindows", "Start with Windows" },
            { "SettingsStartWindowsSub", "Automatically launch on system boot" },
            { "SettingsStartMinimized", "Start Minimized to System Tray" },
            { "SettingsStartMinimizedSub", "Launch silently in tray on Windows startup" },
            { "SettingsCloseToTray", "Close to System Tray" },
            { "SettingsCloseToTraySub", "Closing the window minimizes to tray instead of quitting" },

            { "SettingsAutoSwitchTitle", "Auto-Switching Behavior" },
            { "SettingsGameMonitorOnly", "Game Monitor Only" },
            { "SettingsGameMonitorOnlySub", "Only apply vibrance to the display running the game" },
            { "SettingsRestoreOnExit", "Restore Calibration on Exit" },
            { "SettingsRestoreOnExitSub", "Revert baseline desktop colors when game is closed or Alt-Tabbed" },
            { "SettingsHookMethod", "Detection Hook Method" },
            { "SettingsHookMethodSub", "SetWinEventHook + QueryFullProcessImageName" },
            { "SettingsHookPriority", "High Priority Native" },

            { "SettingsDataTitle", "Data & Backup Management" },
            { "SettingsExportAll", "↓ Export All Profiles (.json)" },
            { "SettingsImportBackup", "↑ Import Backup (.json)" },
            { "SettingsOpenAppData", "Open AppData Folder" },
            { "SettingsAutoSaveFooter", "Atomic auto-save is active to %AppData%\\VibranceMaster\\settings.json" },

            { "SettingsEnvTitle", "Environment & Hardware" },
            { "SettingsGpuBackend", "GPU Backend" },
            { "SettingsFramework", "Framework" },
            { "SettingsFrameworkDesc", "Native C# / WPF (.NET 4.8) • No external dependencies" },

            // Process Picker Window
            { "PickerTitle", "Select Running Application" },
            { "PickerSubtitle", "Choose a running game or application window to add a vibrance profile:" },
            { "PickerSearchTooltip", "Filter by window title or process name" },
            { "PickerRefresh", "Refresh" },
            { "PickerCancel", "Cancel" },
            { "PickerAdd", "Add Profile" },
            { "PickerBrowseExe", "Browse .exe..." },

            // Context Menu
            { "CtxRename", "Rename" },
            { "CtxDuplicate", "Duplicate" },
            { "CtxExport", "Export" },
            { "CtxDelete", "Delete" },

            // Update Checker
            { "UpdateAvailableTitle", "Update available: {0}" },
            { "UpdateAvailableSub", "Click to open GitHub Releases" },
            { "UpdateBadgeShort", "Update {0}" },

            // Tray Icon
            { "TrayOpen", "Open VibranceMaster" },
            { "TrayStatusDesktop", "Mode: Desktop" },
            { "TrayProfiles", "Game Profiles" },
            { "TrayAutoOn", "Auto-switching: On" },
            { "TrayAutoOff", "Auto-switching: Off" },
            { "TrayRefresh", "Refresh Displays" },
            { "TrayExit", "Exit" },
            { "TrayNoProfiles", "(No Profiles)" },

            // Dialogs & Prompts
            { "DialogAddGameTitle", "Add Game" },
            { "DialogAddGamePrompt", "Choose how to add:\n• Yes — pick from running windows\n• No — browse for .exe file" },
            { "DialogEditProfileTitle", "Edit Profile" },
            { "DialogProfileName", "Name:" },
            { "DialogProcessName", "Process (.exe):" },
            { "DialogSave", "Save" },
            { "DialogCancel", "Cancel" },
            { "DialogConfirmDeleteTitle", "Delete Profile" },
            { "DialogConfirmDeleteMsg", "Delete profile \"{0}\"?" },
            { "DialogConfirmResetTitle", "Reset Settings" },
            { "DialogConfirmResetMsg", "Reset application settings to default values?" },
            { "DialogExportSuccess", "Profiles exported successfully." },
            { "DialogImportSuccess", "Imported profiles: {0}." },
            { "DialogErrorTitle", "Error" }
        };
    }
}
