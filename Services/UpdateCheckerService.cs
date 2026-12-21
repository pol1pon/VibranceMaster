using System;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;

namespace VibranceMaster.Services
{
    public static class UpdateCheckerService
    {
        public const string CurrentVersion = "1.1.2";
        public const string ReleasesUrl = "https://github.com/pol1pon/VibranceMaster/releases";
        private const string LatestReleaseApiUrl = "https://api.github.com/repos/pol1pon/VibranceMaster/releases/latest";

        public static void CheckForUpdatesAsync(Action<string, string> onUpdateAvailable)
        {
            if (onUpdateAvailable == null) return;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    // Enable TLS 1.2 on .NET Framework 4.8
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;

                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(LatestReleaseApiUrl);
                    req.Method = "GET";
                    req.UserAgent = "VibranceMaster/" + CurrentVersion;
                    req.Accept = "application/vnd.github.v3+json";
                    req.Timeout = 6000;
                    req.ReadWriteTimeout = 6000;

                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream stream = resp.GetResponseStream())
                    {
                        if (stream == null) return;
                        using (StreamReader reader = new StreamReader(stream))
                        {
                            string json = reader.ReadToEnd();
                            if (string.IsNullOrEmpty(json)) return;

                            Match tagMatch = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                            if (!tagMatch.Success) return;

                            string latestTag = tagMatch.Groups[1].Value.Trim();
                            if (string.IsNullOrEmpty(latestTag)) return;

                            string releaseUrl = ReleasesUrl;
                            Match urlMatch = Regex.Match(json, "\"html_url\"\\s*:\\s*\"([^\"]+)\"");
                            if (urlMatch.Success && !string.IsNullOrEmpty(urlMatch.Groups[1].Value))
                            {
                                releaseUrl = urlMatch.Groups[1].Value.Trim();
                            }

                            Version remoteVer = ParseVersionSafe(latestTag);
                            Version localVer = ParseVersionSafe(CurrentVersion);
                            if (remoteVer != null && localVer != null && remoteVer > localVer)
                            {
                                onUpdateAvailable(latestTag, releaseUrl);
                            }
                        }
                    }
                }
                catch
                {
                }
            });
        }

        private static Version ParseVersionSafe(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                s = s.Substring(1);
            }
            int dashIdx = s.IndexOf('-');
            if (dashIdx > 0)
            {
                s = s.Substring(0, dashIdx);
            }
            Version v;
            if (Version.TryParse(s, out v))
            {
                return v;
            }
            return null;
        }
    }
}
