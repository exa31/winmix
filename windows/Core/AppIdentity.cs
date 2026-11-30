using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace WinMix.Core
{
    public sealed record AppIdentity(
        string Key,
        string DisplayName,
        bool IsCallApp,
        bool IsSystemSounds)
    {
        private static readonly string[] KnownCallKeywords =
        {
            "whatsapp",
            "whatsapp.root",
            "5319275a.whatsappdesktop",
            "discord",
            "discordptb",
            "discordcanary",
            "zoom",
            "cpthost",
            "teams",
            "ms-teams",
            "msteams",
            "skype",
            "skypeapp",
            "lync",
            "slack",
            "telegram",
            "unigram",
            "signal",
            "webex",
            "ciscowebex",
            "facetime",
            "linphone",
            "viber",
            "line"
        };

        private static readonly HashSet<string> BrowserStems = new(StringComparer.OrdinalIgnoreCase)
        {
            "chrome",
            "msedge",
            "firefox",
            "brave",
            "opera",
            "opera_gx",
            "vivaldi",
            "arc",
            "chromium"
        };

        private static readonly Dictionary<string, string> FriendlyNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["whatsapp"] = "WhatsApp",
            ["whatsapp.root"] = "WhatsApp",
            ["chrome"] = "Google Chrome",
            ["msedge"] = "Microsoft Edge",
            ["firefox"] = "Mozilla Firefox",
            ["brave"] = "Brave Browser",
            ["opera"] = "Opera",
            ["opera_gx"] = "Opera GX",
            ["vivaldi"] = "Vivaldi",
            ["spotify"] = "Spotify",
            ["applemusic"] = "Apple Music",
            ["itunes"] = "Apple Music",
            ["discord"] = "Discord",
            ["discordptb"] = "Discord",
            ["discordcanary"] = "Discord",
            ["zoom"] = "Zoom",
            ["cpthost"] = "Zoom",
            ["teams"] = "Microsoft Teams",
            ["ms-teams"] = "Microsoft Teams",
            ["msteams"] = "Microsoft Teams",
            ["telegram"] = "Telegram",
            ["unigram"] = "Telegram",
            ["slack"] = "Slack",
            ["skype"] = "Skype",
            ["skypeapp"] = "Skype",
            ["signal"] = "Signal",
            ["webex"] = "Webex",
            ["ciscowebex"] = "Webex",
            ["vlc"] = "VLC Media Player",
            ["obs64"] = "OBS Studio",
            ["obs32"] = "OBS Studio",
            ["steam"] = "Steam",
            ["steamwebhelper"] = "Steam",
            ["foobar2000"] = "foobar2000",
            ["wmplayer"] = "Windows Media Player"
        };

        public static string ExtractExeStem(string? exePathOrName)
        {
            if (string.IsNullOrWhiteSpace(exePathOrName))
            {
                return string.Empty;
            }
            string file = exePathOrName.Trim();
            int idx = file.LastIndexOfAny(new[] { '\\', '/' });
            if (idx >= 0 && idx + 1 < file.Length)
            {
                file = file.Substring(idx + 1);
            }
            if (file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                file = file.Substring(0, file.Length - 4);
            }
            return file.ToLowerInvariant();
        }

        private static bool ContainsCallKeyword(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string low = text.ToLowerInvariant();
            foreach (string kw in KnownCallKeywords)
            {
                if (low.Contains(kw, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static string CapitalizeWords(string raw)
        {
            string[] parts = raw.Split(new[] { '_', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i];
                if (p.Length > 0)
                {
                    parts[i] = char.ToUpper(p[0], CultureInfo.InvariantCulture) + p.Substring(1);
                }
            }
            return string.Join(" ", parts);
        }

        public static AppIdentity Resolve(
            string? exePath,
            string? fileDescription,
            string? sessionDisplayName,
            string? sessionIdentifier,
            bool isSystemSounds,
            bool isCapturingMic)
        {
            if (isSystemSounds)
            {
                return new AppIdentity(
                    "windows.system.sounds",
                    "System Sounds",
                    IsCallApp: false,
                    IsSystemSounds: true);
            }

            string stem = ExtractExeStem(exePath);
            string key = !string.IsNullOrEmpty(stem)
                ? stem
                : (!string.IsNullOrWhiteSpace(sessionIdentifier)
                    ? sessionIdentifier.Trim().ToLowerInvariant()
                    : "unknown.audio");

            bool combinedMatch = ContainsCallKeyword(stem)
                || ContainsCallKeyword(sessionIdentifier)
                || ContainsCallKeyword(sessionDisplayName);

            bool isCallApp = combinedMatch || (BrowserStems.Contains(stem) && isCapturingMic);

            string displayName;
            if (stem.Contains("whatsapp", StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrEmpty(sessionIdentifier) && sessionIdentifier.Contains("whatsapp", StringComparison.OrdinalIgnoreCase)))
            {
                displayName = "WhatsApp";
            }
            else if (FriendlyNames.TryGetValue(stem, out string? friendly))
            {
                displayName = friendly;
            }
            else if (!string.IsNullOrWhiteSpace(fileDescription))
            {
                displayName = fileDescription.Trim();
            }
            else if (!string.IsNullOrWhiteSpace(sessionDisplayName)
                && !sessionDisplayName.Contains('@')
                && !sessionDisplayName.StartsWith('%'))
            {
                displayName = sessionDisplayName.Trim();
            }
            else if (!string.IsNullOrEmpty(stem))
            {
                displayName = CapitalizeWords(stem);
            }
            else
            {
                displayName = Path.GetFileNameWithoutExtension(exePath ?? string.Empty);
                if (string.IsNullOrWhiteSpace(displayName))
                {
                    displayName = "Audio App";
                }
            }

            return new AppIdentity(key, displayName, isCallApp, IsSystemSounds: false);
        }
    }
}
