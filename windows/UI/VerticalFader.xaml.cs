using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WinMix.UI
{
    public partial class VerticalFader : UserControl
    {
        private const double TrackTop = 8.0;
        private const double TrackHeight = 100.0;
        private bool _isDragging;

        private static readonly SolidColorBrush Win11Blue = Freeze(new SolidColorBrush(Color.FromRgb(0, 120, 212)));
        private static readonly SolidColorBrush ClassicBlue = Freeze(new SolidColorBrush(Color.FromRgb(0, 102, 204)));
        private static readonly SolidColorBrush MutedGrey = Freeze(new SolidColorBrush(Color.FromRgb(125, 128, 134)));
        private static readonly SolidColorBrush Win11Track = Freeze(new SolidColorBrush(Color.FromRgb(64, 66, 72)));
        private static readonly SolidColorBrush ClassicTrack = Freeze(new SolidColorBrush(Color.FromRgb(185, 188, 192)));

        public static readonly DependencyProperty VolumeProperty = DependencyProperty.Register(
            nameof(Volume), typeof(double), typeof(VerticalFader),
            new PropertyMetadata(1.0, OnVisualChanged));

        public static readonly DependencyProperty IsClassicProperty = DependencyProperty.Register(
            nameof(IsClassic), typeof(bool), typeof(VerticalFader),
            new PropertyMetadata(false, OnVisualChanged));

        public static readonly DependencyProperty IsMutedProperty = DependencyProperty.Register(
            nameof(IsMuted), typeof(bool), typeof(VerticalFader),
            new PropertyMetadata(false, OnVisualChanged));

        public event EventHandler<double>? UserChanged;

        public double Volume
        {
            get => (double)GetValue(VolumeProperty);
            set => SetValue(VolumeProperty, value);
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

        public VerticalFader()
        {
            InitializeComponent();
            MouseLeftButtonDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseLeftButtonUp += OnMouseUp;
            MouseWheel += OnMouseWheel;
            LostMouseCapture += (_, _) => _isDragging = false;
            Redraw();
        }

        private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is VerticalFader fader && !fader._isDragging)
            {
                fader.Redraw();
            }
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            _isDragging = true;
            CaptureMouse();
            ApplyPointerY(e.GetPosition(FaderCanvas).Y);
            e.Handled = true;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_isDragging && e.LeftButton == MouseButtonState.Pressed)
            {
                ApplyPointerY(e.GetPosition(FaderCanvas).Y);
            }
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                ReleaseMouseCapture();
                ApplyPointerY(e.GetPosition(FaderCanvas).Y);
                e.Handled = true;
            }
        }

        private void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            double step = (e.Delta / 120.0) * 0.04;
            double next = Math.Clamp(Volume + step, 0.0, 1.0);
            SetCurrentValue(VolumeProperty, next);
            Redraw();
            UserChanged?.Invoke(this, next);
            e.Handled = true;
        }

        private void ApplyPointerY(double y)
        {
            double trackBottom = TrackTop + TrackHeight;
            double norm = Math.Clamp((trackBottom - y) / TrackHeight, 0.0, 1.0);
            SetCurrentValue(VolumeProperty, norm);
            Redraw();
            UserChanged?.Invoke(this, norm);
        }

        private void Redraw()
        {
            double val = Math.Clamp(Volume, 0.0, 1.0);
            double fillH = val * TrackHeight;
            double thumbY = TrackTop + (1.0 - val) * TrackHeight;

            TrackBg.Background = IsClassic ? ClassicTrack : Win11Track;
            TrackBg.CornerRadius = new CornerRadius(IsClassic ? 1 : 2.5);

            SolidColorBrush accent = IsMuted ? MutedGrey : (IsClassic ? ClassicBlue : Win11Blue);
            ActiveFill.Background = accent;
            ActiveFill.CornerRadius = new CornerRadius(IsClassic ? 1 : 2.5);
            ActiveFill.Height = fillH;
            Canvas.SetTop(ActiveFill, TrackTop + TrackHeight - fillH);

            ThumbKnob.CornerRadius = new CornerRadius(IsClassic ? 2 : 3);
            ThumbNotch.Fill = accent;
            Canvas.SetTop(ThumbKnob, thumbY - (ThumbKnob.Height * 0.5));
        }

        private static SolidColorBrush Freeze(SolidColorBrush brush)
        {
            brush.Freeze();
            return brush;
        }
    }
}
