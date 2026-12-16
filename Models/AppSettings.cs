using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace VibranceMaster.Models
{
    public enum GpuVendor
    {
        Unknown = 0,
        Nvidia = 1,
        Amd = 2,
        Simulated = 3
    }

    [DataContract]
    public class MonitorSetting
    {
        [DataMember]
        public string DeviceName { get; set; }

        [DataMember]
        public string FriendlyName { get; set; }

        [DataMember]
        public bool Enabled { get; set; }

        /// <summary>
        /// Normalized desktop vibrance level (0..100, where 0 = driver default, 100 = driver max).
        /// </summary>
        [DataMember]
        public int DesktopBoostPercent { get; set; }

        [DataMember]
        public int DesktopContrast { get; set; }

        [DataMember]
        public int DesktopBrightness { get; set; }

        [DataMember]
        public int DesktopGammaPercent { get; set; }

        public MonitorSetting()
        {
            DeviceName = string.Empty;
            FriendlyName = string.Empty;
            Enabled = true;
            DesktopBoostPercent = 0;
            DesktopContrast = 0;
            DesktopBrightness = 0;
            DesktopGammaPercent = 100;
        }
    }

    [DataContract]
    public class MonitorOverride
    {
        [DataMember]
        public string DeviceName { get; set; }

        [DataMember]
        public bool Enabled { get; set; }

        [DataMember]
        public int BoostPercent { get; set; }

        [DataMember]
        public int Contrast { get; set; }

        [DataMember]
        public int Brightness { get; set; }

        [DataMember]
        public int GammaPercent { get; set; }

        public MonitorOverride()
        {
            DeviceName = string.Empty;
            Enabled = true;
            BoostPercent = 100;
            Contrast = 0;
            Brightness = 0;
            GammaPercent = 100;
        }
    }

    [DataContract]
    public class GameProfile
    {
        [DataMember]
        public string Id { get; set; }

        [DataMember]
        public string Name { get; set; }

        /// <summary>
        /// Process name without .exe (e.g. "cs2", "VALORANT-Win64-Shipping").
        /// Multiple profiles can share the same ProcessName; only one enabled preset is active per process.
        /// </summary>
        [DataMember]
        public string ProcessName { get; set; }

        [DataMember]
        public string ExecutablePath { get; set; }

        [DataMember]
        public bool Enabled { get; set; }

        /// <summary>
        /// Normalized boost percent (0 = default, 100 = max vibrance/saturation).
        /// </summary>
        [DataMember]
        public int BoostPercent { get; set; }

        /// <summary>
        /// Contrast adjustment (-50..+50, default 0).
        /// </summary>
        [DataMember]
        public int Contrast { get; set; }

        /// <summary>
        /// Brightness adjustment (-50..+50, default 0).
        /// </summary>
        [DataMember]
        public int Brightness { get; set; }

        /// <summary>
        /// Gamma percent (50..200, default 100 = 1.00).
        /// </summary>
        [DataMember]
        public int GammaPercent { get; set; }

        [DataMember]
        public bool ApplyOnlyOnGameMonitor { get; set; }

        [DataMember]
        public bool UsePerMonitorOverrides { get; set; }

        [DataMember]
        public List<MonitorOverride> MonitorOverrides { get; set; }

        public GameProfile()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = string.Empty;
            ProcessName = string.Empty;
            ExecutablePath = string.Empty;
            Enabled = true;
            BoostPercent = 100;
            Contrast = 0;
            Brightness = 0;
            GammaPercent = 100;
            ApplyOnlyOnGameMonitor = true;
            UsePerMonitorOverrides = false;
            MonitorOverrides = new List<MonitorOverride>();
        }

        public string CleanProcessKey
        {
            get
            {
                string p = (ProcessName ?? string.Empty).Trim();
                if (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    p = p.Substring(0, p.Length - 4);
                }
                return p.ToLowerInvariant();
            }
        }

        public GameProfile Duplicate(string newName)
        {
            GameProfile copy = new GameProfile();
            copy.Name = newName;
            copy.ProcessName = ProcessName;
            copy.ExecutablePath = ExecutablePath;
            copy.Enabled = false;
            copy.BoostPercent = BoostPercent;
            copy.Contrast = Contrast;
            copy.Brightness = Brightness;
            copy.GammaPercent = GammaPercent;
            copy.ApplyOnlyOnGameMonitor = ApplyOnlyOnGameMonitor;
            copy.UsePerMonitorOverrides = UsePerMonitorOverrides;

            if (MonitorOverrides != null)
            {
                foreach (MonitorOverride ov in MonitorOverrides)
                {
                    MonitorOverride ovCopy = new MonitorOverride();
                    ovCopy.DeviceName = ov.DeviceName;
                    ovCopy.Enabled = ov.Enabled;
                    ovCopy.BoostPercent = ov.BoostPercent;
                    ovCopy.Contrast = ov.Contrast;
                    ovCopy.Brightness = ov.Brightness;
                    ovCopy.GammaPercent = ov.GammaPercent;
                    copy.MonitorOverrides.Add(ovCopy);
                }
            }
            return copy;
        }
    }

    [DataContract]
    public class AppSettings
    {
        [DataMember]
        public bool IsMonitoringEnabled { get; set; }

        [DataMember]
        public bool StartMinimized { get; set; }

        [DataMember]
        public bool MinimizeToTray { get; set; }

        [DataMember]
        public bool AutoStartWithWindows { get; set; }

        [DataMember]
        public bool RestoreDesktopOnExit { get; set; }

        [DataMember]
        public bool KeepVibranceOnAltTab { get; set; }

        [DataMember]
        public string Language { get; set; }

        [DataMember]
        public List<MonitorSetting> Monitors { get; set; }

        [DataMember]
        public List<GameProfile> Profiles { get; set; }

        public AppSettings()
        {
            IsMonitoringEnabled = true;
            StartMinimized = true;
            MinimizeToTray = true;
            AutoStartWithWindows = false;
            RestoreDesktopOnExit = true;
            KeepVibranceOnAltTab = false;
            Language = "ru";
            Monitors = new List<MonitorSetting>();
            Profiles = new List<GameProfile>();
        }

        public static string LastSaveError { get; private set; }

        public static string SettingsDirectory
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(appData, "VibranceMaster");
            }
        }

        public static string SettingsFilePath
        {
            get { return Path.Combine(SettingsDirectory, "settings.json"); }
        }

        /// <summary>
        /// Ensures that when a profile is activated, sibling profiles for the same process are deactivated.
        /// </summary>
        public void SetProfileEnabled(GameProfile target, bool enabled)
        {
            if (target == null) return;
            target.Enabled = enabled;

            if (enabled && !string.IsNullOrEmpty(target.CleanProcessKey))
            {
                string key = target.CleanProcessKey;
                foreach (GameProfile other in Profiles)
                {
                    if (other.Id != target.Id && other.CleanProcessKey == key)
                    {
                        other.Enabled = false;
                    }
                }
            }
        }

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        private static byte[] StripUtf8Bom(byte[] bytes)
        {
            if (bytes != null && bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                byte[] clean = new byte[bytes.Length - 3];
                Buffer.BlockCopy(bytes, 3, clean, 0, clean.Length);
                return clean;
            }
            return bytes;
        }

        public static AppSettings Load()
        {
            try
            {
                string path = SettingsFilePath;
                if (!File.Exists(path))
                {
                    // Migrate settings from legacy VibranceControl folder if present
                    string legacyPath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "VibranceControl",
                        "settings.json");
                    if (File.Exists(legacyPath))
                    {
                        path = legacyPath;
                    }
                }

                if (File.Exists(path))
                {
                    byte[] bytes = StripUtf8Bom(File.ReadAllBytes(path));
                    using (MemoryStream ms = new MemoryStream(bytes))
                    {
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
                        AppSettings loaded = serializer.ReadObject(ms) as AppSettings;
                        if (loaded != null)
                        {
                            NormalizeLoaded(loaded);
                            if (!string.Equals(path, SettingsFilePath, StringComparison.OrdinalIgnoreCase))
                            {
                                loaded.Save();
                            }
                            return loaded;
                        }
                    }
                }
            }
            catch
            {
            }

            AppSettings def = CreateDefault();
            def.Save();
            return def;
        }

        private static void NormalizeLoaded(AppSettings loaded)
        {
            if (string.IsNullOrEmpty(loaded.Language)) loaded.Language = "ru";
            if (loaded.Monitors == null) loaded.Monitors = new List<MonitorSetting>();
            if (loaded.Profiles == null) loaded.Profiles = new List<GameProfile>();
            foreach (MonitorSetting m in loaded.Monitors)
            {
                if (m.DesktopGammaPercent < 50 || m.DesktopGammaPercent > 200) m.DesktopGammaPercent = 100;
            }
            foreach (GameProfile p in loaded.Profiles)
            {
                if (string.IsNullOrEmpty(p.Id)) p.Id = Guid.NewGuid().ToString("N");
                if (p.GammaPercent < 50 || p.GammaPercent > 200) p.GammaPercent = 100;
                if (p.MonitorOverrides == null) p.MonitorOverrides = new List<MonitorOverride>();
                foreach (MonitorOverride ov in p.MonitorOverrides)
                {
                    if (ov.GammaPercent < 50 || ov.GammaPercent > 200) ov.GammaPercent = 100;
                }
            }
        }

        public bool Save()
        {
            try
            {
                if (!Directory.Exists(SettingsDirectory))
                {
                    Directory.CreateDirectory(SettingsDirectory);
                }

                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
                string json;
                using (MemoryStream ms = new MemoryStream())
                {
                    serializer.WriteObject(ms, this);
                    json = Encoding.UTF8.GetString(ms.ToArray());
                }

                string targetPath = SettingsFilePath;
                string tempPath = targetPath + ".tmp";
                File.WriteAllText(tempPath, json, Utf8NoBom);

                if (File.Exists(targetPath))
                {
                    File.Copy(tempPath, targetPath, true);
                    File.Delete(tempPath);
                }
                else
                {
                    File.Move(tempPath, targetPath);
                }

                LastSaveError = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                LastSaveError = ex.Message;
                return false;
            }
        }

        public static bool ExportSingleProfile(GameProfile profile, string filePath)
        {
            if (profile == null || string.IsNullOrEmpty(filePath)) return false;
            try
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(GameProfile));
                using (MemoryStream ms = new MemoryStream())
                {
                    serializer.WriteObject(ms, profile);
                    File.WriteAllText(filePath, Encoding.UTF8.GetString(ms.ToArray()), Utf8NoBom);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool ExportAllProfiles(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return false;
            try
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
                using (MemoryStream ms = new MemoryStream())
                {
                    serializer.WriteObject(ms, this);
                    File.WriteAllText(filePath, Encoding.UTF8.GetString(ms.ToArray()), Utf8NoBom);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Imports either a single GameProfile JSON file or a full AppSettings backup JSON file.
        /// </summary>
        public static List<GameProfile> ImportProfilesFromFile(string filePath)
        {
            List<GameProfile> imported = new List<GameProfile>();
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return imported;

            byte[] bytes = StripUtf8Bom(File.ReadAllBytes(filePath));

            // Try full AppSettings first (has "Profiles" array)
            try
            {
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppSettings));
                    AppSettings full = ser.ReadObject(ms) as AppSettings;
                    if (full != null && full.Profiles != null && full.Profiles.Count > 0)
                    {
                        NormalizeLoaded(full);
                        foreach (GameProfile p in full.Profiles)
                        {
                            p.Id = Guid.NewGuid().ToString("N");
                            imported.Add(p);
                        }
                        return imported;
                    }
                }
            }
            catch
            {
            }

            // Try single GameProfile
            try
            {
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(GameProfile));
                    GameProfile single = ser.ReadObject(ms) as GameProfile;
                    if (single != null && (!string.IsNullOrEmpty(single.ProcessName) || !string.IsNullOrEmpty(single.Name)))
                    {
                        single.Id = Guid.NewGuid().ToString("N");
                        if (single.GammaPercent < 50 || single.GammaPercent > 200) single.GammaPercent = 100;
                        if (single.MonitorOverrides == null) single.MonitorOverrides = new List<MonitorOverride>();
                        imported.Add(single);
                    }
                }
            }
            catch
            {
            }

            return imported;
        }

        private static AppSettings CreateDefault()
        {
            AppSettings settings = new AppSettings();
            settings.Profiles.Add(new GameProfile
            {
                Name = "CS2 — Яркий",
                ProcessName = "cs2",
                Enabled = true,
                BoostPercent = 100,
                Contrast = 6,
                Brightness = 4,
                GammaPercent = 110,
                ApplyOnlyOnGameMonitor = true
            });
            settings.Profiles.Add(new GameProfile
            {
                Name = "CS2 — Тёмные карты",
                ProcessName = "cs2",
                Enabled = false,
                BoostPercent = 90,
                Contrast = 12,
                Brightness = 10,
                GammaPercent = 125,
                ApplyOnlyOnGameMonitor = true
            });
            settings.Profiles.Add(new GameProfile
            {
                Name = "VALORANT",
                ProcessName = "VALORANT-Win64-Shipping",
                Enabled = false,
                BoostPercent = 80,
                Contrast = 5,
                Brightness = 0,
                GammaPercent = 105,
                ApplyOnlyOnGameMonitor = true
            });
            return settings;
        }
    }
}
