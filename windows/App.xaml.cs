using System;
using System.IO;
using System.Threading;
using System.Windows;
using WinMix.Core;
using WinMix.Native;
using WinMix.UI;
using WinForms = System.Windows.Forms;

namespace WinMix
{
    public partial class App : Application
    {
        private Mutex? _singleInstanceMutex;
        private WasapiEngine? _engine;
        private WinMixConfig _config = new();
        private string _configPath = string.Empty;
        private MainViewModel? _viewModel;
        private MainWindow? _mainWindow;
        private WinForms.NotifyIcon? _trayIcon;
        private WinForms.ContextMenuStrip? _trayMenu;
        private WinForms.ToolStripMenuItem? _trayAntiDuckItem;
        private WinForms.ToolStripMenuItem? _trayMinimizeToTrayItem;
        private WinForms.ToolStripMenuItem? _trayThemeItem;
        private System.Drawing.Icon? _trayDrawingIcon;
        private Action<MixerSnapshot>? _snapshotHandler;
        private bool _isExiting;
        private bool _trayHintShown;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _singleInstanceMutex = new Mutex(true, "WinMixSingleInstanceMutex", out bool createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "WinMix sudah berjalan di System Tray.",
                    "WinMix",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                Shutdown();
                return;
            }

            _configPath = WinMixConfig.DefaultConfigPath();
            _config = WinMixConfig.LoadFrom(_configPath);

            _viewModel = new MainViewModel(_config.IsClassicTheme, _config.AntiDuckingEnabled);
            _engine = new WasapiEngine(_config, _configPath);
            _mainWindow = new MainWindow(
                _engine,
                _config,
                _configPath,
                _viewModel,
                onExitRequested: () => ExitCleanly(fromWindowClose: false),
                onWindowClosedExit: () => ExitCleanly(fromWindowClose: true),
                onHiddenToTray: NotifyHiddenToTray,
                onTrayPreferenceChanged: SyncTrayMenuState);
            MainWindow = _mainWindow;

            SessionEnding += (_, _) => ExitCleanly(fromWindowClose: false, interactive: false);
            SetupTrayIcon();

            _snapshotHandler = snap =>
            {
                if (_isExiting || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
                Dispatcher.BeginInvoke(() =>
                {
                    if (_isExiting) return;
                    _viewModel?.ApplySnapshot(snap);
                    SyncTrayMenuState();
                });
            };
            _engine.SnapshotUpdated += _snapshotHandler;

            _mainWindow.Show();
        }

        private void SetupTrayIcon()
        {
            _trayDrawingIcon = LoadEmbeddedTrayIcon();

            var menu = new WinForms.ContextMenuStrip();
            _trayMenu = menu;
            var openItem = new WinForms.ToolStripMenuItem("Buka WinMix");
            if (openItem.Font != null)
            {
                openItem.Font = new System.Drawing.Font(openItem.Font, System.Drawing.FontStyle.Bold);
            }
            openItem.Click += (_, _) => ShowMainWindow();

            _trayAntiDuckItem = new WinForms.ToolStripMenuItem("Anti-Ducking WA/Call (Bypass 100%)")
            {
                Checked = _config.AntiDuckingEnabled,
                CheckOnClick = false
            };
            _trayAntiDuckItem.Click += (_, _) =>
            {
                bool next = !(_viewModel?.AntiDuckingEnabled ?? _config.AntiDuckingEnabled);
                _engine?.SetAntiDucking(next);
            };

            _trayThemeItem = new WinForms.ToolStripMenuItem(GetThemeMenuText(_config.IsClassicTheme));
            _trayThemeItem.Click += (_, _) =>
            {
                if (_viewModel != null)
                {
                    _viewModel.IsClassicTheme = !_viewModel.IsClassicTheme;
                    _config.IsClassicTheme = _viewModel.IsClassicTheme;
                    try { _config.SaveTo(_configPath); } catch { }
                    SyncTrayMenuState();
                }
            };

            _trayMinimizeToTrayItem = new WinForms.ToolStripMenuItem("Tetap jalan di Tray saat klik X")
            {
                Checked = _config.MinimizeToTrayOnClose,
                CheckOnClick = false
            };
            _trayMinimizeToTrayItem.Click += (_, _) =>
            {
                _config.MinimizeToTrayOnClose = !_config.MinimizeToTrayOnClose;
                try { _config.SaveTo(_configPath); } catch { }
                SyncTrayMenuState();
            };

            var quitItem = new WinForms.ToolStripMenuItem("Keluar dari WinMix");
            quitItem.Click += (_, _) => Dispatcher.BeginInvoke(() => ExitCleanly(fromWindowClose: false, interactive: true));

            menu.Items.Add(openItem);
            menu.Items.Add(_trayAntiDuckItem);
            menu.Items.Add(_trayThemeItem);
            menu.Items.Add(_trayMinimizeToTrayItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(quitItem);

            _trayIcon = new WinForms.NotifyIcon
            {
                Text = "WinMix - Volume Mixer & Anti-Ducking WhatsApp",
                Icon = _trayDrawingIcon ?? System.Drawing.SystemIcons.Application,
                ContextMenuStrip = menu,
                Visible = true
            };
            _trayIcon.MouseClick += (_, args) =>
            {
                if (args.Button == WinForms.MouseButtons.Left)
                {
                    ShowMainWindow();
                }
            };
        }

        private void ShowMainWindow()
        {
            if (_mainWindow == null) return;
            if (!_mainWindow.IsVisible)
            {
                _mainWindow.Show();
            }
            if (_mainWindow.WindowState == WindowState.Minimized)
            {
                _mainWindow.WindowState = WindowState.Normal;
            }
            _mainWindow.Activate();
        }

        private void SyncTrayMenuState()
        {
            if (_viewModel == null) return;
            if (_trayAntiDuckItem != null)
            {
                _trayAntiDuckItem.Checked = _viewModel.AntiDuckingEnabled;
            }
            if (_trayThemeItem != null)
            {
                _trayThemeItem.Text = GetThemeMenuText(_viewModel.IsClassicTheme);
            }
            if (_trayMinimizeToTrayItem != null)
            {
                _trayMinimizeToTrayItem.Checked = _config.MinimizeToTrayOnClose;
            }
        }

        private void NotifyHiddenToTray()
        {
            if (_trayIcon == null || _trayHintShown)
            {
                return;
            }
            _trayHintShown = true;
            try
            {
                _trayIcon.ShowBalloonTip(
                    3000,
                    "WinMix masih berjalan di System Tray",
                    "Klik ikon WinMix untuk membuka, atau klik kanan → Keluar untuk mematikan sepenuhnya.",
                    WinForms.ToolTipIcon.Info);
            }
            catch { }
        }

        private static string GetThemeMenuText(bool isClassic)
            => isClassic ? "Ganti ke Tema Windows 11" : "Ganti ke Tema Classic SndVol";

        private static System.Drawing.Icon? LoadEmbeddedTrayIcon()
        {
            try
            {
                var info = GetResourceStream(new Uri("pack://application:,,,/Assets/winmix.ico"));
                if (info?.Stream != null)
                {
                    using Stream s = info.Stream;
                    return new System.Drawing.Icon(s, WinForms.SystemInformation.SmallIconSize);
                }
            }
            catch { }

            try
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    return System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                }
            }
            catch { }

            return null;
        }

        private void ExitCleanly(bool fromWindowClose, bool interactive = true)
        {
            if (_isExiting)
            {
                return;
            }
            _isExiting = true;

            bool needsAudioReloadAfterRestore = _engine?.NeedsAudioServiceReloadOnExit ?? false;

            if (_engine != null && _snapshotHandler != null)
            {
                _engine.SnapshotUpdated -= _snapshotHandler;
                _snapshotHandler = null;
            }

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.ContextMenuStrip = null;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            _trayMenu?.Dispose();
            _trayMenu = null;
            _trayDrawingIcon?.Dispose();
            _trayDrawingIcon = null;

            _engine?.Dispose();
            _engine = null;

            if (interactive && needsAudioReloadAfterRestore)
            {
                var answer = MessageBox.Show(
                    "Setting ducking Windows sudah dikembalikan ke normal di Registry.\n\n" +
                    "Karena sebelumnya Windows Audio (Audiosrv) di-reload untuk Anti-Duck, ingin me-reload Windows Audio sekarang agar kembali normal seketika tanpa restart PC?",
                    "WinMix — Kembalikan Audio Windows",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (answer == MessageBoxResult.Yes)
                {
                    _ = RegistryDuckingGuard.ReloadAudioService();
                }
            }

            if (!fromWindowClose)
            {
                _mainWindow?.ForceClose();
            }

            if (_singleInstanceMutex != null)
            {
                try { _singleInstanceMutex.ReleaseMutex(); } catch { }
                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
            }

            Shutdown(0);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.ContextMenuStrip = null;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            _trayMenu?.Dispose();
            _trayMenu = null;
            _trayDrawingIcon?.Dispose();
            _trayDrawingIcon = null;
            _engine?.Dispose();
            _engine = null;
            if (_singleInstanceMutex != null)
            {
                try { _singleInstanceMutex.ReleaseMutex(); } catch { }
                _singleInstanceMutex.Dispose();
                _singleInstanceMutex = null;
            }
            base.OnExit(e);
        }
    }
}
