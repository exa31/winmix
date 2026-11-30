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
        private WinForms.ToolStripMenuItem? _trayAntiDuckItem;
        private WinForms.ToolStripMenuItem? _trayThemeItem;
        private System.Drawing.Icon? _trayDrawingIcon;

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
            _mainWindow = new MainWindow(_engine, _config, _configPath, _viewModel);
            MainWindow = _mainWindow;

            SetupTrayIcon();

            _engine.SnapshotUpdated += snap =>
            {
                if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
                Dispatcher.BeginInvoke(() =>
                {
                    _viewModel?.ApplySnapshot(snap);
                    SyncTrayMenuState();
                });
            };

            _mainWindow.Show();
        }

        private void SetupTrayIcon()
        {
            _trayDrawingIcon = LoadEmbeddedTrayIcon();

            var menu = new WinForms.ContextMenuStrip();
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

            var quitItem = new WinForms.ToolStripMenuItem("Keluar dari WinMix");
            quitItem.Click += (_, _) => ExitCleanly();

            menu.Items.Add(openItem);
            menu.Items.Add(_trayAntiDuckItem);
            menu.Items.Add(_trayThemeItem);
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
                    return new System.Drawing.Icon(s);
                }
            }
            catch { }
            return null;
        }

        private void ExitCleanly()
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            _trayDrawingIcon?.Dispose();
            _trayDrawingIcon = null;

            _engine?.Dispose();
            _engine = null;

            _mainWindow?.ForceClose();
            Shutdown();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            _trayDrawingIcon?.Dispose();
            _engine?.Dispose();
            _singleInstanceMutex?.Dispose();
            base.OnExit(e);
        }
    }
}
