using System;
using System.Collections.Generic;
using System.IO;
using WinMix.Core;
using WinMix.Native;
using Xunit;

namespace WinMix.Tests
{
    public sealed class CoreLogicTests
    {
        [Fact]
        public void ResolvesWhatsAppDesktopAndStoreUwp()
        {
            var id = AppIdentity.Resolve(
                @"C:\Program Files\WindowsApps\5319275A.WhatsAppDesktop_2.24\WhatsApp.exe",
                "WhatsApp",
                "",
                @"{0.0.0.00000000}.{abc}|#\Device\HarddiskVolume3\WindowsApps\5319275A.WhatsAppDesktop\WhatsApp.Root.exe",
                isSystemSounds: false,
                isCapturingMic: true);

            Assert.Equal("WhatsApp", id.DisplayName);
            Assert.True(id.IsCallApp);
            Assert.False(id.IsSystemSounds);
        }

        [Fact]
        public void ResolvesWhatsAppRootExe()
        {
            var id = AppIdentity.Resolve("WhatsApp.Root.exe", null, "", "", false, false);
            Assert.Equal("WhatsApp", id.DisplayName);
            Assert.True(id.IsCallApp);
        }

        [Fact]
        public void ChromeBecomesCallOnlyWhenCapturingMic()
        {
            var playback = AppIdentity.Resolve(
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                "Google Chrome",
                "",
                "",
                isSystemSounds: false,
                isCapturingMic: false);

            Assert.Equal("Google Chrome", playback.DisplayName);
            Assert.False(playback.IsCallApp);

            var waWebCall = AppIdentity.Resolve(
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                "Google Chrome",
                "",
                "",
                isSystemSounds: false,
                isCapturingMic: true);

            Assert.True(waWebCall.IsCallApp);
        }

        [Fact]
        public void AntiDuckingKeepsMediaAtFullVolumeDuringCall()
        {
            var ctrl = new DuckingController { AntiDuckingEnabled = true };
            float mult = ctrl.Step(isCallActive: true, dtSeconds: 0.05f);
            Assert.InRange(mult, 0.999f, 1.001f);
            Assert.InRange(ctrl.EffectiveVolume(0.8f, isCallApp: false), 0.799f, 0.801f);
        }

        [Fact]
        public void NormalDuckingTransitionsSmoothlyDownAndBackUp()
        {
            var ctrl = new DuckingController { AntiDuckingEnabled = false };
            float prev = ctrl.CurrentMultiplier;

            for (int i = 0; i < 10; i++)
            {
                float next = ctrl.Step(isCallActive: true, dtSeconds: 0.04f);
                Assert.True(next <= prev);
                prev = next;
            }

            Assert.InRange(ctrl.CurrentMultiplier, 0.24f, 0.26f);
            Assert.InRange(ctrl.EffectiveVolume(0.8f, isCallApp: false), 0.19f, 0.21f);
            Assert.InRange(ctrl.EffectiveVolume(0.8f, isCallApp: true), 0.799f, 0.801f);

            ctrl.AntiDuckingEnabled = true;
            for (int i = 0; i < 10; i++)
            {
                ctrl.Step(isCallActive: true, dtSeconds: 0.04f);
            }
            Assert.InRange(ctrl.CurrentMultiplier, 0.999f, 1.001f);
        }

        [Fact]
        public void LockRestoreDetectsUnexpectedWindowsDuckingDrop()
        {
            var ctrl = new DuckingController { AntiDuckingEnabled = true };
            Assert.True(ctrl.ShouldLockRestore(0.20f, 1.0f, isCallApp: false, isCallOrDuckActive: true));
            Assert.False(ctrl.ShouldLockRestore(0.20f, 1.0f, isCallApp: false, isCallOrDuckActive: false));
            Assert.False(ctrl.ShouldLockRestore(0.20f, 1.0f, isCallApp: true, isCallOrDuckActive: true));
        }

        [Fact]
        public void DbMeterScaleAndSmoothingWork()
        {
            Assert.Equal(0.0f, MeterMath.DbScale(0.0f));
            Assert.InRange(MeterMath.DbScale(1.0f), 0.999f, 1.001f);
            float mid = MeterMath.DbScale(0.1f);
            Assert.InRange(mid, 0.55f, 0.65f);
            Assert.InRange(MeterMath.SmoothMeter(0.9f, 0.0f), 0.65f, 0.75f);
        }

        [Fact]
        public void ConfigPersistenceRoundtripsCleanly()
        {
            string dir = Path.Combine(Path.GetTempPath(), $"winmix_test_{Guid.NewGuid():N}");
            string path = Path.Combine(dir, "config.json");

            try
            {
                var cfg = new WinMixConfig
                {
                    AntiDuckingEnabled = false,
                    IsClassicTheme = true,
                    OriginalWindowsDuckingPref = 1
                };
                cfg.SetAppGain("whatsapp", 0.9f);
                cfg.SetAppMute("spotify", true);
                cfg.SetAppOutput("spotify", "{0.0.0.00000000}.{ext-id}");
                cfg.SetAppOutput("chrome", "{0.0.0.00000000}.{temp-id}");
                cfg.SetAppOutput("chrome", null);
                cfg.SaveTo(path);

                var loaded = WinMixConfig.LoadFrom(path);
                Assert.False(loaded.AntiDuckingEnabled);
                Assert.True(loaded.IsClassicTheme);
                Assert.Equal(0.9f, loaded.GetAppGain("whatsapp") ?? -1.0f, precision: 3);
                Assert.True(loaded.GetAppMute("spotify") == true);
                Assert.Equal("{0.0.0.00000000}.{ext-id}", loaded.GetAppOutput("spotify"));
                Assert.Null(loaded.GetAppOutput("chrome"));
                Assert.Equal((uint?)1u, loaded.OriginalWindowsDuckingPref);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            }
        }

        [Fact]
        public void CleanOrphanedOutputsRemovesDisconnectedDevicesAndKeepsActive()
        {
            var cfg = new WinMixConfig();
            cfg.SetAppOutput("spotify", "ep_headset");
            cfg.SetAppOutput("whatsapp", "ep_bt_gone");

            var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ep_speaker", "ep_headset" };
            bool changed = cfg.CleanOrphanedOutputs(active);

            Assert.True(changed);
            Assert.Equal("ep_headset", cfg.GetAppOutput("spotify"));
            Assert.Null(cfg.GetAppOutput("whatsapp"));
            Assert.False(cfg.CleanOrphanedOutputs(active));
        }

        [Fact]
        public void EndpointSelectorKeepsDefaultAndSecondaryInUseDevices()
        {
            var all = new List<AudioEndpointInfo>
            {
                new() { Id = "ep_int", Name = "Realtek Speakers", IsDefault = true },
                new() { Id = "ep_ext", Name = "Bluetooth Headphones", IsDefault = false },
                new() { Id = "ep_hdmi", Name = "Monitor HDMI", IsDefault = false }
            };
            var sessions = new List<AudioSessionInfo>
            {
                new() { Key = "spotify", EndpointId = "ep_int" },
                new() { Key = "whatsapp", EndpointId = "ep_ext" },
                new() { Key = "vlc", EndpointId = "ep_int", CustomOutputEndpointId = "ep_hdmi" }
            };

            var selected = EndpointSelector.SelectInUseEndpoints(all, sessions);
            Assert.Equal(3, selected.Count);
            Assert.Equal("ep_int", selected[0].Id);
            Assert.Equal("ep_ext", selected[1].Id);
            Assert.Equal("ep_hdmi", selected[2].Id);
        }

        [Fact]
        public void AudioRouterPacksAndUnpacksRenderDeviceIdCleanly()
        {
            const string endpointId = "{0.0.0.00000000}.{11111111-2222-3333-4444-555555555555}";
            string packed = AudioRouter.PackRenderDeviceId(endpointId);

            Assert.StartsWith(@"\\?\SWD#MMDEVAPI#", packed, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(endpointId, AudioRouter.UnpackRenderDeviceId(packed));
            Assert.Null(AudioRouter.UnpackRenderDeviceId("   "));
        }

        [Fact]
        public void DetectsBluetoothHandsFreeProfileNames()
        {
            Assert.True(DuckingController.IsBluetoothHandsFreeDeviceName("Headset (AirPods Pro Hands-Free AG Audio)"));
            Assert.True(DuckingController.IsBluetoothHandsFreeDeviceName("WH-1000XM5 (Hands-Free)"));
            Assert.True(DuckingController.IsBluetoothHandsFreeDeviceName("Bluetooth Device (HFP)"));
            Assert.False(DuckingController.IsBluetoothHandsFreeDeviceName("Headphones (Sony WH-1000XM5 Stereo)"));
            Assert.False(DuckingController.IsBluetoothHandsFreeDeviceName("Speakers (Realtek High Definition Audio)"));
            Assert.False(DuckingController.IsBluetoothHandsFreeDeviceName(null));
        }

        [Fact]
        public void ConfigDefaultsMinimizeToTrayAndPersistsUserToggle()
        {
            string dir = Path.Combine(Path.GetTempPath(), $"winmix_tray_{Guid.NewGuid():N}");
            string path = Path.Combine(dir, "config.json");

            try
            {
                Directory.CreateDirectory(dir);
                var fresh = new WinMixConfig();
                Assert.True(fresh.MinimizeToTrayOnClose);

                fresh.MinimizeToTrayOnClose = false;
                fresh.OriginalWindowsDuckingPref = 1;
                fresh.SaveTo(path);

                var reloaded = WinMixConfig.LoadFrom(path);
                Assert.Equal(WinMixConfig.CurrentConfigVersion, reloaded.ConfigVersion);
                Assert.False(reloaded.MinimizeToTrayOnClose);
                Assert.Equal((uint?)1u, reloaded.OriginalWindowsDuckingPref);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            }
        }

        [Fact]
        public void EndpointSelectorDropsUnpluggedDevicesImmediately()
        {
            var initial = new List<AudioEndpointInfo>
            {
                new() { Id = "ep_spk", Name = "Speakers", IsDefault = true },
                new() { Id = "ep_usb", Name = "USB Headset", IsDefault = false }
            };
            var sessionsBefore = new List<AudioSessionInfo>
            {
                new() { Key = "spotify", EndpointId = "ep_usb", IsNotFollowingDefault = true }
            };

            var beforeSelected = EndpointSelector.SelectInUseEndpoints(initial, sessionsBefore);
            Assert.Equal(2, beforeSelected.Count);

            // Simulate USB Headset unplugged — no longer present in active endpoints
            var afterUnplug = new List<AudioEndpointInfo>
            {
                new() { Id = "ep_spk", Name = "Speakers", IsDefault = true }
            };
            var afterSelected = EndpointSelector.SelectInUseEndpoints(afterUnplug, sessionsBefore);
            Assert.Single(afterSelected);
            Assert.Equal("ep_spk", afterSelected[0].Id);
        }
    }
}
