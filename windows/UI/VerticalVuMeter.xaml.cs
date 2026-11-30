using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WinMix.UI
{
    public partial class VerticalVuMeter : UserControl
    {
        private const int SegmentCount = 16;
        private readonly Rectangle[] _leds = new Rectangle[SegmentCount];

        private static readonly SolidColorBrush UnlitBrush = Freeze(new SolidColorBrush(Color.FromRgb(45, 47, 50)));
        private static readonly SolidColorBrush RedLedBrush = Freeze(new SolidColorBrush(Color.FromRgb(242, 51, 51)));
        private static readonly SolidColorBrush YellowLedBrush = Freeze(new SolidColorBrush(Color.FromRgb(248, 204, 38)));
        private static readonly SolidColorBrush GreenLedBrush = Freeze(new SolidColorBrush(Color.FromRgb(46, 216, 90)));

        public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
            nameof(Level), typeof(double), typeof(VerticalVuMeter),
            new PropertyMetadata(0.0, OnVisualChanged));

        public static readonly DependencyProperty PeakHoldProperty = DependencyProperty.Register(
            nameof(PeakHold), typeof(double), typeof(VerticalVuMeter),
            new PropertyMetadata(0.0, OnVisualChanged));

        public static readonly DependencyProperty IsClassicProperty = DependencyProperty.Register(
            nameof(IsClassic), typeof(bool), typeof(VerticalVuMeter),
            new PropertyMetadata(false, OnVisualChanged));

        public static readonly DependencyProperty IsMutedProperty = DependencyProperty.Register(
            nameof(IsMuted), typeof(bool), typeof(VerticalVuMeter),
            new PropertyMetadata(false, OnVisualChanged));

        public double Level
        {
            get => (double)GetValue(LevelProperty);
            set => SetValue(LevelProperty, value);
        }

        public double PeakHold
        {
            get => (double)GetValue(PeakHoldProperty);
            set => SetValue(PeakHoldProperty, value);
        }

        public bool IsClassic
        {
            get => (bool)GetValue(IsClassicProperty);
            set => SetValue(IsClassicProperty, value);
        }

        public bool IsMuted
        {
            get => (bool)GetValue(IsMutedProperty);
            set => SetValue(IsMutedProperty, value);
        }

        public VerticalVuMeter()
        {
            InitializeComponent();
            BuildClassicLeds();
            SizeChanged += (_, _) => Redraw();
        }

        private void BuildClassicLeds()
        {
            LedGrid.Children.Clear();
            // UniformGrid populates top-to-bottom, so index 15 (top red) comes first
            for (int i = SegmentCount - 1; i >= 0; i--)
            {
                var led = new Rectangle
                {
                    Margin = new Thickness(0, 0.7, 0, 0.7),
                    RadiusX = 1,
                    RadiusY = 1,
                    Fill = UnlitBrush
                };
                _leds[i] = led;
                LedGrid.Children.Add(led);
            }
        }

        private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is VerticalVuMeter meter)
            {
                meter.Redraw();
            }
        }

        private void Redraw()
        {
            double effLevel = IsMuted ? 0.0 : Math.Clamp(Level, 0.0, 1.0);
            double effPeak = IsMuted ? 0.0 : Math.Clamp(PeakHold, 0.0, 1.0);
            double h = ActualHeight > 1 ? ActualHeight : Height;

            if (IsClassic)
            {
                ModernPanel.Visibility = Visibility.Collapsed;
                ClassicPanel.Visibility = Visibility.Visible;

                for (int idx = 0; idx < SegmentCount; idx++)
                {
                    double threshold = (double)idx / SegmentCount;
                    bool isLit = effLevel > threshold + 0.01;
                    bool isPeakSeg = effPeak > 0.02 && Math.Abs(effPeak - threshold) < (1.0 / SegmentCount);

                    if (isLit || isPeakSeg)
                    {
                        _leds[idx].Fill = idx >= 14 ? RedLedBrush : (idx >= 11 ? YellowLedBrush : GreenLedBrush);
                    }
                    else
                    {
                        _leds[idx].Fill = UnlitBrush;
                    }
                }
            }
            else
            {
                ClassicPanel.Visibility = Visibility.Collapsed;
                ModernPanel.Visibility = Visibility.Visible;

                ModernFill.Height = effLevel > 0.005 ? Math.Max(3.0, effLevel * h) : 0.0;
                if (effPeak > 0.03)
                {
                    ModernPeak.Visibility = Visibility.Visible;
                    double bottomMargin = Math.Clamp(effPeak * h, 0.0, Math.Max(0.0, h - 2.0));
                    ModernPeak.Margin = new Thickness(1, 0, 1, bottomMargin);
                }
                else
                {
                    ModernPeak.Visibility = Visibility.Collapsed;
                }
            }
        }

        private static SolidColorBrush Freeze(SolidColorBrush brush)
        {
            brush.Freeze();
            return brush;
        }
    }
}
