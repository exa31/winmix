using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using WinMix.Core;
using WinMix.Native;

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
    }
}
