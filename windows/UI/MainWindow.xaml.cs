using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using WinMix.Core;
using WinMix.Native;
using WinShapes = System.Windows.Shapes;

namespace WinMix.UI
{
    public partial class MainWindow : Window
    {
        private readonly WasapiEngine _engine;
        private readonly WinMixConfig _config;
        private readonly string _configPath;
        private readonly MainViewModel _vm;
        private bool _allowClose;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public MainWindow(WasapiEngine engine, WinMixConfig config, string configPath, MainViewModel viewModel)
        {
            InitializeComponent();
            _engine = engine;
            _config = config;
            _configPath = configPath;
            _vm = viewModel;
            DataContext = _vm;

            try
            {
                var uri = new Uri("pack://application:,,,/Assets/winmix.ico");
                Icon = System.Windows.Media.Imaging.BitmapFrame.Create(uri);
            }
            catch { }

            SourceInitialized += (_, _) => ApplyWindowChromeTheme();
            _vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.IsClassicTheme))
                {
                    ApplyWindowChromeTheme();
                }
            };
        }

        public void ForceClose()
        {
            _allowClose = true;
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_allowClose && _config.MinimizeToTrayOnClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }

        private void ApplyWindowChromeTheme()
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            int dark = _vm.IsClassicTheme ? 0 : 1;
            // DWMWA_USE_IMMERSIVE_DARK_MODE (20 on Win11/Win10 20H1+, 19 on older Win10)
            if (DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)) != 0)
            {
                _ = DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));
            }
        }

        private void OnToggleAntiDuckClick(object sender, RoutedEventArgs e)
        {
            _engine.SetAntiDucking(!_vm.AntiDuckingEnabled);
        }

        private void OnToggleThemeClick(object sender, RoutedEventArgs e)
        {
            _vm.IsClassicTheme = !_vm.IsClassicTheme;
            _config.IsClassicTheme = _vm.IsClassicTheme;
            try { _config.SaveTo(_configPath); } catch { }
        }

        private void OnToggleTestCallClick(object sender, RoutedEventArgs e)
        {
            _engine.SetTestingDucking(!_vm.IsTestingDucking);
        }

        private void OnOpenRoutingClick(object sender, RoutedEventArgs e)
        {
            _engine.OpenWindowsSoundRouting();
        }

        private void OnReloadAudioServiceClick(object sender, RoutedEventArgs e)
        {
            _engine.ReloadWindowsAudioService();
        }

        private void OnOpenCommunicationsClick(object sender, RoutedEventArgs e)
        {
            _engine.OpenCommunicationsPanel();
        }

        private void OnOpenSoundSettingsClick(object sender, RoutedEventArgs e)
        {
            _engine.OpenWindowsSoundSettings();
        }

        private void OnWindowsAudioMenuClick(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement el)
            {
                return;
            }

            ContextMenu menu = CreateThemedContextMenu(el);
            menu.Placement = PlacementMode.Top;

            AddMenuHeader(menu, "Pengaturan & Perbaikan Ducking Windows");
            AddMenuAction(menu, "⚡ Terapkan Live (Reload Windows Audio)", _vm.AudioServiceReloaded, () =>
                _engine.ReloadWindowsAudioService());
            AddMenuAction(menu, "🎛️ Buka Tab Communications (mmsys.cpl,,2)", false, () =>
                _engine.OpenCommunicationsPanel());

            menu.Items.Add(CreateSeparator());
            AddMenuAction(menu, "🔊 App Volume & Device Preferences", false, () =>
                _engine.OpenWindowsSoundRouting());
            AddMenuAction(menu, "🛠️ Windows Sound Devices (Matikan Enhancements)", false, () =>
                _engine.OpenWindowsSoundSettings());

            menu.IsOpen = true;
        }

        private void OnDeviceFaderUserChanged(object? sender, double value)
        {
            if (sender is FrameworkElement el && el.DataContext is DeviceStripVm dev)
            {
                dev.MarkUserGainEdit(value);
                _engine.SetEndpointVolume(dev.Id, (float)value);
            }
        }

        private void OnDeviceMuteClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement el && el.DataContext is DeviceStripVm dev)
            {
                _engine.SetEndpointMute(dev.Id, !dev.IsMuted);
            }
        }

        private void OnAppFaderUserChanged(object? sender, double value)
        {
            if (sender is FrameworkElement el && el.DataContext is AppStripVm app)
            {
                app.MarkUserGainEdit(value);
                _engine.SetAppVolume(app.SessionKey, (float)value);
            }
        }

        private void OnAppMuteClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement el && el.DataContext is AppStripVm app)
            {
                _engine.SetAppMute(app.SessionKey, !app.Muted);
            }
        }

        private void OnDeviceHeaderClick(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement el || el.DataContext is not DeviceStripVm dev)
            {
                return;
            }

            ContextMenu menu = CreateThemedContextMenu(el);

            if (!dev.IsDefault)
            {
                AddMenuAction(menu, "★ Jadikan Output Sistem", false, () =>
                    _engine.SetDefaultSystemEndpoint(dev.Id));

                AddMenuAction(menu, "Kembalikan App di Device Ini ke Default", false, () =>
                {
                    foreach (var app in _vm.AppSessions)
                    {
                        if (!app.IsSystemSounds
                            && string.Equals(app.CustomOutputEndpointId, dev.Id, StringComparison.OrdinalIgnoreCase))
                        {
                            app.MarkUserOutputEdit(null, _vm.DefaultOutputName);
                            _engine.SetAppOutputEndpoint(app.SessionKey, null);
                        }
                    }
                });

                menu.Items.Add(CreateSeparator());
            }

            AddMenuHeader(menu, "Pilih Output Utama Windows");

            foreach (var opt in _vm.AvailableOutputDevices)
            {
                string epId = opt.Id;
                AddMenuAction(menu, opt.Name, opt.IsDefault, () =>
                    _engine.SetDefaultSystemEndpoint(epId));
            }

            menu.Items.Add(CreateSeparator());
            AddMenuAction(menu, "Buka Windows Sound Settings...", false, () =>
                _engine.OpenWindowsSoundRouting());

            menu.IsOpen = true;
        }

        private void OnAppOutputClick(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement el || el.DataContext is not AppStripVm app || app.IsSystemSounds)
            {
                return;
            }

            ContextMenu menu = CreateThemedContextMenu(el);

            if (app.HasCustomOutput && !string.IsNullOrWhiteSpace(app.CustomOutputEndpointId))
            {
                string customEpId = app.CustomOutputEndpointId;
                AddMenuAction(menu, "★ Jadikan Output Sistem", false, () =>
                    _engine.SetDefaultSystemEndpoint(customEpId));
                menu.Items.Add(CreateSeparator());
            }

            AddMenuAction(menu, $"Default ({_vm.DefaultOutputName})", !app.HasCustomOutput, () =>
            {
                app.MarkUserOutputEdit(null, _vm.DefaultOutputName);
                _engine.SetAppOutputEndpoint(app.SessionKey, null);
            });

            if (_vm.AvailableOutputDevices.Count > 0)
            {
                menu.Items.Add(CreateSeparator());
                foreach (var opt in _vm.AvailableOutputDevices)
                {
                    string epId = opt.Id;
                    string epName = opt.Name;
                    string label = opt.IsDefault ? $"{epName} (Sistem)" : epName;
                    bool isSelected = app.HasCustomOutput
                        && string.Equals(app.CustomOutputEndpointId, epId, StringComparison.OrdinalIgnoreCase);

                    AddMenuAction(menu, label, isSelected, () =>
                    {
                        app.MarkUserOutputEdit(epId, epName);
                        _engine.SetAppOutputEndpoint(app.SessionKey, epId);
                    });
                }
            }

            menu.Items.Add(CreateSeparator());
            AddMenuAction(menu, "Buka Windows Sound Settings...", false, () =>
                _engine.OpenWindowsSoundRouting());

            menu.IsOpen = true;
        }

        private ContextMenu CreateThemedContextMenu(FrameworkElement target)
        {
            var menu = new ContextMenu
            {
                PlacementTarget = target,
                Placement = PlacementMode.Bottom,
                Background = _vm.IsClassicTheme ? ThemePalette.ClassicCardBg : ThemePalette.Win11CardBg,
                BorderBrush = _vm.IsClassicTheme ? ThemePalette.ClassicBorder : ThemePalette.Win11Border,
                Foreground = _vm.IsClassicTheme ? ThemePalette.ClassicText : ThemePalette.Win11Text
            };

            if (TryFindResource("ThemedContextMenuStyle") is Style menuStyle)
            {
                menu.Style = menuStyle;
            }
            return menu;
        }

        private void AddMenuHeader(ContextMenu menu, string text)
        {
            var item = new MenuItem
            {
                Header = text,
                IsEnabled = false,
                Foreground = _vm.SubTextBrush
            };
            if (TryFindResource("ThemedMenuItemStyle") is Style itemStyle)
            {
                item.Style = itemStyle;
            }
            menu.Items.Add(item);
        }

        private void AddMenuAction(ContextMenu menu, string text, bool isChecked, Action onClick)
        {
            var item = new MenuItem
            {
                Header = text,
                Foreground = _vm.PrimaryTextBrush
            };
            if (isChecked)
            {
                item.Icon = new WinShapes.Path
                {
                    Data = Geometry.Parse("M2,6.5 L5,9.5 L10.5,3"),
                    Stroke = ThemePalette.Win11Blue,
                    StrokeThickness = 1.8,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round,
                    Width = 11,
                    Height = 11,
                    Stretch = Stretch.Uniform
                };
                item.FontWeight = FontWeights.SemiBold;
            }
            if (TryFindResource("ThemedMenuItemStyle") is Style itemStyle)
            {
                item.Style = itemStyle;
            }
            item.Click += (_, _) => onClick();
            menu.Items.Add(item);
        }

        private Separator CreateSeparator()
        {
            var sep = new Separator
            {
                Background = _vm.ButtonBorderBrush
            };
            if (TryFindResource("ThemedSeparatorStyle") is Style sepStyle)
            {
                sep.Style = sepStyle;
            }
            return sep;
        }
    }
}
