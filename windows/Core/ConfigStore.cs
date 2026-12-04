using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace WinMix.Core
{
    public sealed class WinMixConfig
    {
        public const int CurrentConfigVersion = 2;

        public int ConfigVersion { get; set; } = CurrentConfigVersion;
        public bool AntiDuckingEnabled { get; set; } = true;
        public bool IsClassicTheme { get; set; }
        public Dictionary<string, float> AppGains { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, bool> AppMutes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> AppOutputs { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public uint? OriginalWindowsDuckingPref { get; set; }
        public bool MinimizeToTrayOnClose { get; set; } = true;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        public static string DefaultConfigPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(appData))
            {
                appData = AppContext.BaseDirectory;
            }
            return Path.Combine(appData, "WinMix", "config.json");
        }

        public static WinMixConfig LoadFrom(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    var parsed = JsonSerializer.Deserialize<WinMixConfig>(json, JsonOptions);
                    if (parsed != null)
                    {
                        parsed.AppGains = new Dictionary<string, float>(parsed.AppGains ?? new(), StringComparer.OrdinalIgnoreCase);
                        parsed.AppMutes = new Dictionary<string, bool>(parsed.AppMutes ?? new(), StringComparer.OrdinalIgnoreCase);
                        parsed.AppOutputs = new Dictionary<string, string>(parsed.AppOutputs ?? new(), StringComparer.OrdinalIgnoreCase);
                        parsed.ConfigVersion = CurrentConfigVersion;
                        return parsed;
                    }
                }
            }
            catch
            {
                // Corrupt or unreadable config safely falls back to defaults
            }
            return new WinMixConfig { ConfigVersion = CurrentConfigVersion };
        }

        public void SaveTo(string path)
        {
            ConfigVersion = CurrentConfigVersion;
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(path, json);
        }

        public float? GetAppGain(string key) => AppGains.TryGetValue(key, out float g) ? Math.Clamp(g, 0.0f, 1.0f) : null;

        public void SetAppGain(string key, float gain) => AppGains[key] = Math.Clamp(gain, 0.0f, 1.0f);

        public bool? GetAppMute(string key) => AppMutes.TryGetValue(key, out bool m) ? m : null;

        public void SetAppMute(string key, bool muted) => AppMutes[key] = muted;

        public string? GetAppOutput(string key)
            => AppOutputs.TryGetValue(key, out string? ep) && !string.IsNullOrWhiteSpace(ep) ? ep : null;

        public void SetAppOutput(string key, string? endpointId)
        {
            if (string.IsNullOrWhiteSpace(endpointId))
            {
                AppOutputs.Remove(key);
            }
            else
            {
                AppOutputs[key] = endpointId.Trim();
            }
        }

        public bool CleanOrphanedOutputs(ISet<string> validEndpointIds)
        {
            if (AppOutputs.Count == 0 || validEndpointIds.Count == 0)
            {
                return false;
            }

            List<string>? toRemove = null;
            foreach (var kv in AppOutputs)
            {
                if (string.IsNullOrWhiteSpace(kv.Value) || !validEndpointIds.Contains(kv.Value))
                {
                    toRemove ??= new List<string>();
                    toRemove.Add(kv.Key);
                }
            }

            if (toRemove == null)
            {
                return false;
            }

            foreach (string key in toRemove)
            {
                AppOutputs.Remove(key);
            }
            return true;
        }
    }
}
