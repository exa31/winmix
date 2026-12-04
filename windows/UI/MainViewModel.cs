using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using WinMix.Core;
using WinMix.Native;

namespace WinMix.UI
{
    internal static class ThemePalette
    {
        public static readonly SolidColorBrush Win11WindowBg = Freeze(Color.FromRgb(28, 28, 30));
        public static readonly SolidColorBrush Win11HeaderBg = Freeze(Color.FromRgb(35, 35, 39));
        public static readonly SolidColorBrush Win11CardBg = Freeze(Color.FromRgb(38, 39, 43));
        public static readonly SolidColorBrush Win11Border = Freeze(Color.FromRgb(56, 58, 64));
        public static readonly SolidColorBrush Win11Blue = Freeze(Color.FromRgb(0, 120, 214));
        public static readonly SolidColorBrush Win11BlueBorder = Freeze(Color.FromArgb(110, 0, 120, 214));
        public static readonly SolidColorBrush Win11BlueSoft = Freeze(Color.FromArgb(34, 0, 120, 214));
        public static readonly SolidColorBrush Win11Text = Freeze(Color.FromRgb(242, 243, 245));
        public static readonly SolidColorBrush Win11SubText = Freeze(Color.FromRgb(158, 162, 170));
        public static readonly SolidColorBrush Win11PillBg = Freeze(Color.FromArgb(24, 255, 255, 255));
        public static readonly SolidColorBrush Win11ButtonBg = Freeze(Color.FromRgb(52, 54, 60));

        public static readonly SolidColorBrush ClassicWindowBg = Freeze(Color.FromRgb(240, 240, 240));
        public static readonly SolidColorBrush ClassicHeaderBg = Freeze(Color.FromRgb(230, 230, 232));
        public static readonly SolidColorBrush ClassicCardBg = Freeze(Color.FromRgb(250, 250, 252));
        public static readonly SolidColorBrush ClassicBorder = Freeze(Color.FromRgb(185, 188, 194));
        public static readonly SolidColorBrush ClassicText = Freeze(Color.FromRgb(24, 24, 28));
        public static readonly SolidColorBrush ClassicSubText = Freeze(Color.FromRgb(95, 98, 104));
        public static readonly SolidColorBrush ClassicPillBg = Freeze(Color.FromArgb(20, 0, 0, 0));
        public static readonly SolidColorBrush ClassicButtonBg = Freeze(Color.FromRgb(225, 227, 230));

        public static readonly SolidColorBrush GreenAccent = Freeze(Color.FromRgb(46, 204, 113));
        public static readonly SolidColorBrush GreenSoftBg = Freeze(Color.FromArgb(34, 46, 204, 113));
        public static readonly SolidColorBrush OrangeAccent = Freeze(Color.FromRgb(243, 156, 18));
        public static readonly SolidColorBrush OrangeSoftBg = Freeze(Color.FromArgb(34, 243, 156, 18));
        public static readonly SolidColorBrush RedAccent = Freeze(Color.FromRgb(230, 64, 51));
        public static readonly SolidColorBrush RedSoftBg = Freeze(Color.FromArgb(38, 230, 64, 51));
        public static readonly SolidColorBrush MutedGrey = Freeze(Color.FromRgb(135, 138, 144));

        // Crisp 24x24 vector geometries
        public static readonly Geometry SpeakerOnGeometry = FreezeGeo("M3,9 L3,15 L7,15 L12,20 L12,4 L7,9 Z M16.5,12 C16.5,10.23 15.48,8.71 14,7.97 L14,16.02 C15.48,15.29 16.5,13.77 16.5,12 Z M14,3.23 L14,5.29 C16.89,6.15 19,8.83 19,12 C19,15.17 16.89,17.85 14,18.71 L14,20.77 C18.01,19.86 21,16.28 21,12 C21,7.72 18.01,4.14 14,3.23 Z");
        public static readonly Geometry SpeakerMutedGeometry = FreezeGeo("M3,9 L3,15 L7,15 L12,20 L12,4 L7,9 Z");
        public static readonly Geometry MuteSlashGeometry = FreezeGeo("M16,9.5 L20.5,14.5 M20.5,9.5 L16,14.5");
        public static readonly Geometry HeadphonesGeometry = FreezeGeo("M12,3 C7.03,3 3,7.03 3,12 L3,19 C3,20.1 3.9,21 5,21 L8,21 L8,13 L5,13 L5,12 C5,8.13 8.13,5 12,5 C15.87,5 19,8.13 19,12 L19,13 L16,13 L16,21 L19,21 C20.1,21 21,20.1 21,19 L21,12 C21,7.03 16.97,3 12,3 Z");
        public static readonly Geometry MonitorGeometry = FreezeGeo("M21,3 L3,3 C1.9,3 1,3.9 1,5 L1,17 C1,18.1 1.9,19 3,19 L8,19 L8,21 L16,21 L16,19 L21,19 C22.1,19 23,18.1 23,17 L23,5 C23,3.9 22.1,3 21,3 Z M21,17 L3,17 L3,5 L21,5 Z");
        public static readonly Geometry ShieldGeometry = FreezeGeo("M12,2 L4,5.5 L4,11.2 C4,16.4 7.4,21.2 12,22.5 C16.6,21.2 20,16.4 20,11.2 L20,5.5 Z");

        private static SolidColorBrush Freeze(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static Geometry FreezeGeo(string pathData)
        {
            var g = Geometry.Parse(pathData);
            g.Freeze();
            return g;
        }
    }

    public sealed class OutputDeviceOptionVm
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public bool IsDefault { get; init; }
    }

    public abstract class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return false;
            }
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
            return true;
        }

        protected void Raise([CallerMemberName] string? propName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
    }

    public sealed class DeviceStripVm : ObservableObject
    {
        private string _name = string.Empty;
        private bool _isDefault;
        private double _masterGain = 1.0;
        private bool _isMuted;
        private double _level;
        private double _peakHold;
        private bool _isClassic;
        private DateTime _lastUserEditUtc = DateTime.MinValue;

        public string Id { get; }

        public string Name
        {
            get => _name;
            private set
            {
                if (SetField(ref _name, value))
                {
                    Raise(nameof(DeviceIconGeometry));
                    Raise(nameof(ToolTipText));
                }
            }
        }

        public bool IsDefault
        {
            get => _isDefault;
            private set
            {
                if (SetField(ref _isDefault, value))
                {
                    Raise(nameof(RoleLabel));
                    Raise(nameof(RoleForeground));
                    Raise(nameof(RoleBackground));
                    Raise(nameof(SwitchPillLabel));
                    Raise(nameof(SwitchPillBackground));
                    Raise(nameof(SwitchPillForeground));
                    Raise(nameof(CardBorder));
                    Raise(nameof(DeviceIconBrush));
                    Raise(nameof(ToolTipText));
                }
            }
        }

        public double MasterGain
        {
            get => _masterGain;
            private set
            {
                if (SetField(ref _masterGain, value))
                {
                    Raise(nameof(VolumePercentText));
                }
            }
        }

        public bool IsMuted
        {
            get => _isMuted;
            private set
            {
                if (SetField(ref _isMuted, value))
                {
                    Raise(nameof(DeviceIconBrush));
                    Raise(nameof(MuteGlyphGeometry));
                    Raise(nameof(MuteSlashVisibility));
                    Raise(nameof(MuteGlyphBrush));
                    Raise(nameof(MuteButtonBg));
                    Raise(nameof(PercentTextBrush));
                    Raise(nameof(MuteToolTip));
                }
            }
        }

        public double Level { get => _level; private set => SetField(ref _level, value); }
        public double PeakHold { get => _peakHold; private set => SetField(ref _peakHold, value); }

        public bool IsClassic
        {
            get => _isClassic;
            set
            {
                if (SetField(ref _isClassic, value))
                {
                    RaiseThemeProperties();
                }
            }
        }

        public string VolumePercentText => $"{(int)Math.Round(MasterGain * 100.0)}";
        public string RoleLabel => IsDefault ? "Sistem" : "Eksternal";
        public string SwitchPillLabel => IsDefault ? "Utama" : "Ganti";
        public string ToolTipText => IsDefault
            ? $"{Name}\nMaster Sistem • Sinkron dengan tombol volume keyboard\nKlik bagian atas untuk mengganti speaker utama Windows"
            : $"{Name}\nMaster Eksternal • Independen\nKlik bagian atas untuk jadikan speaker utama atau kelola";
        public string MuteToolTip => IsMuted ? $"Unmute {Name}" : $"Mute {Name}";

        public Brush CardBackground => IsClassic ? ThemePalette.ClassicCardBg : ThemePalette.Win11CardBg;
        public Brush CardBorder => IsClassic
            ? ThemePalette.ClassicBorder
            : (IsDefault ? ThemePalette.Win11BlueBorder : ThemePalette.Win11Border);
        public CornerRadius CardCornerRadius => new(IsClassic ? 2 : 8);
        public Brush PrimaryTextBrush => IsClassic ? ThemePalette.ClassicText : ThemePalette.Win11Text;
        public Brush SubTextBrush => IsClassic ? ThemePalette.ClassicSubText : ThemePalette.Win11SubText;
        public Brush PillBackground => IsClassic ? ThemePalette.ClassicPillBg : ThemePalette.Win11PillBg;
        public Brush PercentTextBrush => IsMuted ? ThemePalette.MutedGrey : PrimaryTextBrush;

        public Brush RoleForeground => IsDefault
            ? (IsClassic ? ThemePalette.ClassicText : ThemePalette.Win11Blue)
            : ThemePalette.OrangeAccent;

        public Brush RoleBackground => IsDefault ? ThemePalette.Win11BlueSoft : ThemePalette.OrangeSoftBg;
        public Brush SwitchPillBackground => IsDefault && !IsClassic ? ThemePalette.Win11BlueSoft : PillBackground;
        public Brush SwitchPillForeground => IsDefault && !IsClassic ? ThemePalette.Win11Blue : PrimaryTextBrush;

        public Brush DeviceIconBrush => IsMuted
            ? ThemePalette.MutedGrey
            : (IsClassic ? ThemePalette.ClassicText : (IsDefault ? ThemePalette.Win11Blue : ThemePalette.OrangeAccent));

        public Geometry DeviceIconGeometry => IconForDeviceName(Name);

        internal static Geometry IconForDeviceName(string deviceName)
        {
            string low = deviceName.ToLowerInvariant();
            if (low.Contains("headphone") || low.Contains("headset") || low.Contains("airpod") || low.Contains("buds") || low.Contains("ear"))
                return ThemePalette.HeadphonesGeometry;
            if (low.Contains("hdmi") || low.Contains("display") || low.Contains("monitor") || low.Contains("tv"))
                return ThemePalette.MonitorGeometry;
            return ThemePalette.SpeakerOnGeometry;
        }

        public Geometry MuteGlyphGeometry => IsMuted ? ThemePalette.SpeakerMutedGeometry : ThemePalette.SpeakerOnGeometry;
        public Geometry MuteSlashGeometry => ThemePalette.MuteSlashGeometry;
        public Visibility MuteSlashVisibility => IsMuted ? Visibility.Visible : Visibility.Collapsed;
        public Brush MuteGlyphBrush => IsMuted ? ThemePalette.RedAccent : PrimaryTextBrush;
        public Brush MuteButtonBg => IsMuted ? ThemePalette.RedSoftBg : Brushes.Transparent;

        public DeviceStripVm(AudioEndpointInfo info, bool isClassic)
        {
            Id = info.Id;
            _isClassic = isClassic;
            ApplySnapshot(info);
        }

        public void MarkUserGainEdit(double gain)
        {
            _lastUserEditUtc = DateTime.UtcNow;
            MasterGain = Math.Clamp(gain, 0.0, 1.0);
        }

        public void ApplySnapshot(AudioEndpointInfo info)
        {
            Name = info.Name;
            IsDefault = info.IsDefault;
            if ((DateTime.UtcNow - _lastUserEditUtc).TotalMilliseconds > 400)
            {
                MasterGain = info.MasterGain;
            }
            IsMuted = info.IsMuted;
            Level = info.Level;
            PeakHold = info.PeakHold;
        }

        private void RaiseThemeProperties()
        {
            Raise(nameof(CardBackground));
            Raise(nameof(CardBorder));
            Raise(nameof(CardCornerRadius));
            Raise(nameof(PrimaryTextBrush));
            Raise(nameof(SubTextBrush));
            Raise(nameof(PillBackground));
            Raise(nameof(PercentTextBrush));
            Raise(nameof(RoleForeground));
            Raise(nameof(SwitchPillBackground));
            Raise(nameof(SwitchPillForeground));
            Raise(nameof(DeviceIconBrush));
            Raise(nameof(MuteGlyphBrush));
        }
    }

    public sealed class AppStripVm : ObservableObject
    {
        private string _displayName = string.Empty;
        private string _exePath = string.Empty;
        private string _endpointId = string.Empty;
        private string _endpointName = string.Empty;
        private string? _customOutputEndpointId;
        private string? _resolvedCustomOutputName;
        private bool _isNotFollowingDefault;
        private string _defaultOutputName = "Speakers";
        private double _userGain = 1.0;
        private double _effectiveGain = 1.0;
        private bool _muted;
        private double _level;
        private double _peakHold;
        private bool _isCallApp;
        private bool _isDucked;
        private bool _isSystemSounds;
        private bool _antiDuckingEnabled = true;
        private bool _isClassic;
        private ImageSource? _appIcon;
        private DateTime _lastUserEditUtc = DateTime.MinValue;
        private DateTime _lastOutputEditUtc = DateTime.MinValue;

        public string GroupId { get; }
        public string SessionKey { get; }
        public string EndpointId => _endpointId;
        public string ActualEndpointName => _endpointName;
        public string? CustomOutputEndpointId => _customOutputEndpointId;
        public bool HasCustomOutput => !IsSystemSounds && !string.IsNullOrWhiteSpace(_customOutputEndpointId);
        public bool IsNotFollowingDefault => !IsSystemSounds && _isNotFollowingDefault;
        public bool ShowsNonDefaultWarning => !IsSystemSounds && !HasCustomOutput && _isNotFollowingDefault;

        public string DisplayName
        {
            get => _displayName;
            private set
            {
                if (SetField(ref _displayName, value))
                {
                    Raise(nameof(MonogramText));
                    Raise(nameof(MuteToolTip));
                }
            }
        }

        public ImageSource? AppIcon
        {
            get => _appIcon;
            private set
            {
                if (SetField(ref _appIcon, value))
                {
                    Raise(nameof(IconImageVisibility));
                    Raise(nameof(FallbackIconVisibility));
                }
            }
        }

        public double UserGain
        {
            get => _userGain;
            private set
            {
                if (SetField(ref _userGain, value))
                {
                    Raise(nameof(VolumePercentText));
                }
            }
        }

        public double EffectiveGain
        {
            get => _effectiveGain;
            private set
            {
                if (SetField(ref _effectiveGain, value))
                {
                    Raise(nameof(VolumePercentText));
                }
            }
        }

        public bool Muted
        {
            get => _muted;
            private set
            {
                if (SetField(ref _muted, value))
                {
                    Raise(nameof(MuteGlyphGeometry));
                    Raise(nameof(MuteSlashVisibility));
                    Raise(nameof(MuteGlyphBrush));
                    Raise(nameof(MuteButtonBg));
                    Raise(nameof(PercentTextBrush));
                    Raise(nameof(MuteToolTip));
                }
            }
        }

        public double Level { get => _level; private set => SetField(ref _level, value); }
        public double PeakHold { get => _peakHold; private set => SetField(ref _peakHold, value); }

        public bool IsCallApp
        {
            get => _isCallApp;
            private set
            {
                if (SetField(ref _isCallApp, value))
                {
                    RaiseStatusProperties();
                }
            }
        }

        public bool IsDucked
        {
            get => _isDucked;
            private set
            {
                if (SetField(ref _isDucked, value))
                {
                    RaiseStatusProperties();
                }
            }
        }

        public bool IsSystemSounds
        {
            get => _isSystemSounds;
            private set
            {
                if (SetField(ref _isSystemSounds, value))
                {
                    Raise(nameof(MonogramText));
                    Raise(nameof(MonogramBackground));
                    RaiseOutputProperties();
                }
            }
        }

        public bool IsClassic
        {
            get => _isClassic;
            set
            {
                if (SetField(ref _isClassic, value))
                {
                    RaiseThemeProperties();
                }
            }
        }

        public Visibility IconImageVisibility => AppIcon != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility FallbackIconVisibility => AppIcon == null ? Visibility.Visible : Visibility.Collapsed;

        public string MonogramText
        {
            get
            {
                if (IsSystemSounds) return "SYS";
                string trimmed = DisplayName.Trim();
                return trimmed.Length >= 2 ? trimmed.Substring(0, 2).ToUpperInvariant() : trimmed.ToUpperInvariant();
            }
        }

        public Brush MonogramBackground => IsSystemSounds
            ? FreezeSimple(Color.FromRgb(80, 96, 118))
            : (IsCallApp ? ThemePalette.GreenAccent : ThemePalette.Win11Blue);

        public Visibility CallBadgeVisibility => IsCallApp ? Visibility.Visible : Visibility.Collapsed;
        public Visibility DuckedBadgeVisibility => (!IsCallApp && IsDucked) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility SafeHintVisibility => (!IsCallApp && !IsDucked && _antiDuckingEnabled) ? Visibility.Visible : Visibility.Collapsed;

        public Visibility OutputButtonVisibility => !IsSystemSounds ? Visibility.Visible : Visibility.Collapsed;
        public Visibility SystemOutputLabelVisibility => IsSystemSounds ? Visibility.Visible : Visibility.Collapsed;

        public string OutputSelectorLabel
        {
            get
            {
                if (IsSystemSounds) return "Ikuti Sistem";
                if (HasCustomOutput) return ShortenDeviceName(_resolvedCustomOutputName ?? _endpointName);
                if (ShowsNonDefaultWarning) return ShortenDeviceName(_endpointName);
                return "Default";
            }
        }

        public Geometry OutputIconGeometry => HasCustomOutput
            ? DeviceStripVm.IconForDeviceName(_resolvedCustomOutputName ?? _endpointName)
            : (ShowsNonDefaultWarning
                ? DeviceStripVm.IconForDeviceName(_endpointName)
                : ThemePalette.SpeakerOnGeometry);

        public Brush OutputPillBackground => HasCustomOutput && !IsSystemSounds
            ? (IsClassic ? ThemePalette.ClassicPillBg : ThemePalette.Win11BlueSoft)
            : (ShowsNonDefaultWarning
                ? ThemePalette.OrangeSoftBg
                : PillBackground);

        public Brush OutputPillForeground => IsSystemSounds
            ? SubTextBrush
            : (HasCustomOutput
                ? (IsClassic ? ThemePalette.ClassicText : ThemePalette.Win11Blue)
                : (ShowsNonDefaultWarning
                    ? ThemePalette.OrangeAccent
                    : PrimaryTextBrush));

        public Brush OutputPillBorder => HasCustomOutput && !IsSystemSounds && !IsClassic
            ? ThemePalette.Win11BlueBorder
            : (ShowsNonDefaultWarning
                ? ThemePalette.OrangeAccent
                : Brushes.Transparent);

        public string OutputToolTip
        {
            get
            {
                if (IsSystemSounds)
                {
                    return $"System Sounds selalu mengikuti speaker utama ({_defaultOutputName})";
                }
                if (HasCustomOutput)
                {
                    string devName = _resolvedCustomOutputName ?? _endpointName;
                    return $"Output Khusus: {devName}\nKlik untuk ganti speaker atau kembalikan ke Default";
                }
                if (ShowsNonDefaultWarning)
                {
                    return $"Tidak mengikuti Default ({_defaultOutputName})\nSedang keluar di: {_endpointName}\nKlik untuk pindahkan ke Default atau pilih speaker lain";
                }
                return $"Output: Default ({_defaultOutputName})\nKlik untuk pilih speaker khusus untuk {DisplayName}";
            }
        }

        private static string ShortenDeviceName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Device";
            int paren = name.IndexOf('(');
            string first = (paren > 0 ? name.Substring(0, paren) : name).Trim();
            if (string.IsNullOrEmpty(first)) first = name.Trim();
            return first.Length > 10 ? first.Substring(0, 9) + "…" : first;
        }

        public string VolumePercentText
        {
            get
            {
                int u = (int)Math.Round(UserGain * 100.0);
                if (IsDucked)
                {
                    int eff = (int)Math.Round(EffectiveGain * 100.0);
                    return $"{u} -> {eff}%";
                }
                return $"{u}";
            }
        }

        public string MuteToolTip => Muted ? $"Unmute {DisplayName}" : $"Mute {DisplayName}";

        public Brush CardBackground => IsClassic ? ThemePalette.ClassicCardBg : ThemePalette.Win11CardBg;
        public Brush CardBorder => IsDucked
            ? ThemePalette.OrangeAccent
            : (IsCallApp ? ThemePalette.GreenAccent : (IsClassic ? ThemePalette.ClassicBorder : ThemePalette.Win11Border));
        public CornerRadius CardCornerRadius => new(IsClassic ? 2 : 8);
        public Brush PrimaryTextBrush => IsClassic ? ThemePalette.ClassicText : ThemePalette.Win11Text;
        public Brush SubTextBrush => IsClassic ? ThemePalette.ClassicSubText : ThemePalette.Win11SubText;
        public Brush PillBackground => IsClassic ? ThemePalette.ClassicPillBg : ThemePalette.Win11PillBg;
        public Brush PercentTextBrush => Muted ? ThemePalette.MutedGrey : (IsDucked ? ThemePalette.OrangeAccent : PrimaryTextBrush);

        public Geometry MuteGlyphGeometry => Muted ? ThemePalette.SpeakerMutedGeometry : ThemePalette.SpeakerOnGeometry;
        public Geometry MuteSlashGeometry => ThemePalette.MuteSlashGeometry;
        public Visibility MuteSlashVisibility => Muted ? Visibility.Visible : Visibility.Collapsed;
        public Brush MuteGlyphBrush => Muted ? ThemePalette.RedAccent : PrimaryTextBrush;
        public Brush MuteButtonBg => Muted ? ThemePalette.RedSoftBg : Brushes.Transparent;

        public AppStripVm(
            AudioSessionInfo info,
            IReadOnlyDictionary<string, string> endpointNamesById,
            string defaultOutputName,
            bool antiDuckingEnabled,
            bool isClassic)
        {
            SessionKey = info.Key;
            GroupId = $"{info.EndpointId}::{info.Key}";
            _antiDuckingEnabled = antiDuckingEnabled;
            _isClassic = isClassic;
            ApplySnapshot(info, endpointNamesById, defaultOutputName, antiDuckingEnabled);
        }

        public void MarkUserGainEdit(double gain)
        {
            _lastUserEditUtc = DateTime.UtcNow;
            UserGain = Math.Clamp(gain, 0.0, 1.0);
        }

        public void MarkUserOutputEdit(string? customEndpointId, string endpointDisplayName)
        {
            _lastOutputEditUtc = DateTime.UtcNow;
            _customOutputEndpointId = string.IsNullOrWhiteSpace(customEndpointId) ? null : customEndpointId.Trim();
            _resolvedCustomOutputName = _customOutputEndpointId != null ? endpointDisplayName : null;
            if (_customOutputEndpointId == null)
            {
                _isNotFollowingDefault = false;
            }
            RaiseOutputProperties();
        }

        public void ApplySnapshot(
            AudioSessionInfo info,
            IReadOnlyDictionary<string, string> endpointNamesById,
            string defaultOutputName,
            bool antiDuckingEnabled)
        {
            DisplayName = info.DisplayName;
            _endpointId = info.EndpointId;
            if (!string.Equals(_exePath, info.ExePath, StringComparison.OrdinalIgnoreCase))
            {
                _exePath = info.ExePath;
                AppIcon = ProcessMetadata.GetAppIcon(_exePath);
            }

            bool outputMetaChanged = false;
            if (!string.Equals(_endpointName, info.EndpointName, StringComparison.Ordinal))
            {
                _endpointName = info.EndpointName;
                outputMetaChanged = true;
            }
            if (!string.Equals(_defaultOutputName, defaultOutputName, StringComparison.Ordinal))
            {
                _defaultOutputName = defaultOutputName;
                outputMetaChanged = true;
            }

            bool customDeviceUnplugged = _customOutputEndpointId != null
                && !endpointNamesById.ContainsKey(_customOutputEndpointId);

            if (customDeviceUnplugged || (DateTime.UtcNow - _lastOutputEditUtc).TotalMilliseconds > 600)
            {
                string? nextCustom = string.IsNullOrWhiteSpace(info.CustomOutputEndpointId) ? null : info.CustomOutputEndpointId;
                string? nextCustomName = nextCustom != null && endpointNamesById.TryGetValue(nextCustom, out string? n)
                    ? n
                    : null;

                if (!string.Equals(_customOutputEndpointId, nextCustom, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(_resolvedCustomOutputName, nextCustomName, StringComparison.Ordinal))
                {
                    _customOutputEndpointId = nextCustom;
                    _resolvedCustomOutputName = nextCustomName;
                    outputMetaChanged = true;
                }

                if (_isNotFollowingDefault != info.IsNotFollowingDefault)
                {
                    _isNotFollowingDefault = info.IsNotFollowingDefault;
                    outputMetaChanged = true;
                }
            }

            if (outputMetaChanged)
            {
                RaiseOutputProperties();
            }

            if ((DateTime.UtcNow - _lastUserEditUtc).TotalMilliseconds > 400)
            {
                UserGain = info.UserGain;
            }
            EffectiveGain = info.EffectiveGain;
            Muted = info.Muted;
            Level = info.Level;
            PeakHold = info.PeakHold;
            IsCallApp = info.IsCallApp;
            IsDucked = info.IsDucked;
            IsSystemSounds = info.IsSystemSounds;

            if (_antiDuckingEnabled != antiDuckingEnabled)
            {
                _antiDuckingEnabled = antiDuckingEnabled;
                RaiseStatusProperties();
            }
        }

        private void RaiseOutputProperties()
        {
            Raise(nameof(ActualEndpointName));
            Raise(nameof(HasCustomOutput));
            Raise(nameof(IsNotFollowingDefault));
            Raise(nameof(ShowsNonDefaultWarning));
            Raise(nameof(OutputButtonVisibility));
            Raise(nameof(SystemOutputLabelVisibility));
            Raise(nameof(OutputSelectorLabel));
            Raise(nameof(OutputIconGeometry));
            Raise(nameof(OutputPillBackground));
            Raise(nameof(OutputPillForeground));
            Raise(nameof(OutputPillBorder));
            Raise(nameof(OutputToolTip));
        }

        private void RaiseStatusProperties()
        {
            Raise(nameof(CardBorder));
            Raise(nameof(MonogramBackground));
            Raise(nameof(CallBadgeVisibility));
            Raise(nameof(DuckedBadgeVisibility));
            Raise(nameof(SafeHintVisibility));
            Raise(nameof(PercentTextBrush));
            Raise(nameof(VolumePercentText));
        }

        private void RaiseThemeProperties()
        {
            Raise(nameof(CardBackground));
            Raise(nameof(CardBorder));
            Raise(nameof(CardCornerRadius));
            Raise(nameof(PrimaryTextBrush));
            Raise(nameof(SubTextBrush));
            Raise(nameof(PillBackground));
            Raise(nameof(OutputPillBackground));
            Raise(nameof(OutputPillForeground));
            Raise(nameof(OutputPillBorder));
            Raise(nameof(PercentTextBrush));
            Raise(nameof(MuteGlyphBrush));
        }

        private static SolidColorBrush FreezeSimple(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }

    public sealed class MainViewModel : ObservableObject
    {
        private bool _isClassicTheme;
        private bool _antiDuckingEnabled = true;
        private bool _isCallActive;
        private bool _isTestingDucking;
        private string? _activeCallApp;
        private uint? _windowsDuckingPref;
        private bool _needsAudioServiceReload;
        private bool _audioServiceReloaded;
        private bool _isBluetoothHfpActive;
        private string? _bluetoothHfpDeviceName;
        private int _optOutOkCount;
        private int _optOutFailCount;
        private int? _lastOptOutHResult;
        private string? _errorMessage;
        private string _defaultOutputName = "Speakers";
        private long _lastDeviceTopologyVersion = -1;
        private List<OutputDeviceOptionVm> _availableOutputDevices = new();

        public event Action? DeviceTopologyChanged;

        public ObservableCollection<DeviceStripVm> MasterDevices { get; } = new();
        public ObservableCollection<AppStripVm> AppSessions { get; } = new();
        public IReadOnlyList<OutputDeviceOptionVm> AvailableOutputDevices => _availableOutputDevices;
        public string DefaultOutputName { get => _defaultOutputName; private set => SetField(ref _defaultOutputName, value); }

        public bool IsClassicTheme
        {
            get => _isClassicTheme;
            set
            {
                if (SetField(ref _isClassicTheme, value))
                {
                    foreach (var d in MasterDevices) d.IsClassic = value;
                    foreach (var a in AppSessions) a.IsClassic = value;
                    RaiseThemeProperties();
                }
            }
        }

        public bool AntiDuckingEnabled
        {
            get => _antiDuckingEnabled;
            private set
            {
                if (SetField(ref _antiDuckingEnabled, value))
                {
                    RaiseAntiDuckProperties();
                }
            }
        }

        public bool IsCallActive
        {
            get => _isCallActive;
            private set
            {
                if (SetField(ref _isCallActive, value))
                {
                    RaiseAntiDuckProperties();
                }
            }
        }

        public bool IsTestingDucking
        {
            get => _isTestingDucking;
            private set
            {
                if (SetField(ref _isTestingDucking, value))
                {
                    RaiseAntiDuckProperties();
                    Raise(nameof(TestButtonText));
                    Raise(nameof(TestButtonBrush));
                }
            }
        }

        public string? ActiveCallApp
        {
            get => _activeCallApp;
            private set
            {
                if (SetField(ref _activeCallApp, value))
                {
                    Raise(nameof(ActiveCallAppDisplay));
                }
            }
        }

        public uint? WindowsDuckingPref
        {
            get => _windowsDuckingPref;
            private set
            {
                if (SetField(ref _windowsDuckingPref, value))
                {
                    Raise(nameof(FooterStatusText));
                    Raise(nameof(FooterToolTip));
                }
            }
        }

        public bool NeedsAudioServiceReload
        {
            get => _needsAudioServiceReload;
            private set
            {
                if (SetField(ref _needsAudioServiceReload, value))
                {
                    Raise(nameof(NeedsReloadBannerVisibility));
                    Raise(nameof(ReloadBannerText));
                    Raise(nameof(FooterToolTip));
                }
            }
        }

        public bool AudioServiceReloaded
        {
            get => _audioServiceReloaded;
            private set
            {
                if (SetField(ref _audioServiceReloaded, value))
                {
                    Raise(nameof(FooterStatusText));
                    Raise(nameof(FooterToolTip));
                }
            }
        }

        public bool IsBluetoothHfpActive
        {
            get => _isBluetoothHfpActive;
            private set
            {
                if (SetField(ref _isBluetoothHfpActive, value))
                {
                    Raise(nameof(BluetoothHfpBannerVisibility));
                    Raise(nameof(BluetoothHfpBannerText));
                }
            }
        }

        public string? BluetoothHfpDeviceName
        {
            get => _bluetoothHfpDeviceName;
            private set
            {
                if (SetField(ref _bluetoothHfpDeviceName, value))
                {
                    Raise(nameof(BluetoothHfpBannerText));
                }
            }
        }

        public int OptOutOkCount
        {
            get => _optOutOkCount;
            private set
            {
                if (SetField(ref _optOutOkCount, value))
                {
                    Raise(nameof(FooterStatusText));
                    Raise(nameof(FooterToolTip));
                }
            }
        }

        public int OptOutFailCount
        {
            get => _optOutFailCount;
            private set
            {
                if (SetField(ref _optOutFailCount, value))
                {
                    Raise(nameof(NeedsReloadBannerVisibility));
                    Raise(nameof(ReloadBannerText));
                    Raise(nameof(FooterStatusText));
                    Raise(nameof(FooterToolTip));
                }
            }
        }

        public int? LastOptOutHResult
        {
            get => _lastOptOutHResult;
            private set
            {
                if (SetField(ref _lastOptOutHResult, value))
                {
                    Raise(nameof(ReloadBannerText));
                    Raise(nameof(FooterToolTip));
                }
            }
        }

        public string? ErrorMessage
        {
            get => _errorMessage;
            private set
            {
                if (SetField(ref _errorMessage, value))
                {
                    Raise(nameof(ErrorBannerVisibility));
                    Raise(nameof(StatusDotBrush));
                }
            }
        }

        public string DevicesSectionTitle => MasterDevices.Count > 1 ? "Master Devices" : "Device";
        public Visibility EmptyStateVisibility => AppSessions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        public Visibility CallBannerVisibility => (IsCallActive || IsTestingDucking) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NeedsReloadBannerVisibility =>
            (!AudioServiceReloaded && (NeedsAudioServiceReload || (AntiDuckingEnabled && OptOutFailCount > 0)))
            ? Visibility.Visible
            : Visibility.Collapsed;
        public Visibility BluetoothHfpBannerVisibility => IsBluetoothHfpActive ? Visibility.Visible : Visibility.Collapsed;
        public Visibility ErrorBannerVisibility => string.IsNullOrEmpty(ErrorMessage) ? Visibility.Collapsed : Visibility.Visible;

        public string ReloadBannerText => !AntiDuckingEnabled
            ? "Mode Ducking Normal dikembalikan di Registry — klik 'Terapkan Live' (atau Apply di Tab Communications) agar Windows Audio langsung memakainya."
            : (OptOutFailCount > 0 && LastOptOutHResult.HasValue
                ? $"Windows menolak opt-out lintas app (0x{LastOptOutHResult.Value:X8}) — klik 'Terapkan Live' untuk reload Windows Audio agar Do Nothing langsung aktif."
                : "Registry Do Nothing sudah disetel — klik 'Terapkan Live' (atau tombol Apply di Tab Communications) agar Windows Audio langsung memakainya.");

        public string BluetoothHfpBannerText => string.IsNullOrWhiteSpace(BluetoothHfpDeviceName)
            ? "Bluetooth Hands-Free aktif — jika suara musik mengecil/mono saat call, ubah Mic WhatsApp ke Mic Laptop."
            : $"Bluetooth Hands-Free aktif ({BluetoothHfpDeviceName}) — agar musik tetap stereo 100%, ubah Mic WhatsApp ke Mic Laptop.";

        public string ActiveCallAppDisplay => string.IsNullOrWhiteSpace(ActiveCallApp) ? string.Empty : $"•  {ActiveCallApp}";

        public string AntiDuckHeaderButtonText
        {
            get
            {
                if (IsCallActive || IsTestingDucking)
                {
                    return AntiDuckingEnabled ? "Telp: Musik 100%" : "Telp: Musik Redup 25%";
                }
                return AntiDuckingEnabled ? "Anti-Duck: AKTIF (100%)" : "Ducking: NORMAL (25%)";
            }
        }

        public string AntiDuckToolTip => AntiDuckingEnabled
            ? "Bypass Ducking Aktif: Saat panggilan WhatsApp/Zoom/Discord, volume musik TETAP 100% kencang.\nKlik untuk mengubah ke mode Ducking Normal (25%)."
            : "Ducking Normal: Saat panggilan aktif, volume musik otomatis turun ke 25%.\nKlik untuk mengaktifkan Anti-Ducking (tetap 100%).";

        public Brush AntiDuckAccentBrush => AntiDuckingEnabled ? ThemePalette.GreenAccent : ThemePalette.OrangeAccent;
        public Brush AntiDuckBgBrush => AntiDuckingEnabled ? ThemePalette.GreenSoftBg : ThemePalette.OrangeSoftBg;
        public Brush CallBannerBgBrush => AntiDuckingEnabled
            ? FreezeAlpha(46, 204, 113, 24)
            : FreezeAlpha(243, 156, 18, 24);

        public string CallBannerDescription => AntiDuckingEnabled
            ? "Mode Anti-Duck: Musik dipertahankan kencang 100% (Bypass Windows & WhatsApp)"
            : "Mode Ducking: Musik otomatis diredupkan ke 25% agar suara telepon jelas";

        public string CallBannerActionLabel => AntiDuckingEnabled ? "Ubah ke Redup (25%)" : "Bypass (Tetap 100%)";

        public string ThemeButtonLabel => IsClassicTheme ? "Classic (SndVol)" : "Windows 11";
        public string TestButtonText => IsTestingDucking ? "Stop Test" : "Simulasi Call";
        public Brush TestButtonBrush => IsTestingDucking ? ThemePalette.OrangeAccent : PrimaryTextBrush;

        public Brush WindowBgBrush => IsClassicTheme ? ThemePalette.ClassicWindowBg : ThemePalette.Win11WindowBg;
        public Brush HeaderBgBrush => IsClassicTheme ? ThemePalette.ClassicHeaderBg : ThemePalette.Win11HeaderBg;
        public Brush PrimaryTextBrush => IsClassicTheme ? ThemePalette.ClassicText : ThemePalette.Win11Text;
        public Brush SubTextBrush => IsClassicTheme ? ThemePalette.ClassicSubText : ThemePalette.Win11SubText;
        public Brush SectionTitleBrush => IsClassicTheme ? ThemePalette.ClassicText : ThemePalette.Win11Blue;
        public Brush ButtonBgBrush => IsClassicTheme ? ThemePalette.ClassicButtonBg : ThemePalette.Win11ButtonBg;
        public Brush ButtonBorderBrush => IsClassicTheme ? ThemePalette.ClassicBorder : ThemePalette.Win11Border;
        public Brush StatusDotBrush => string.IsNullOrEmpty(ErrorMessage) ? ThemePalette.GreenAccent : ThemePalette.RedAccent;

        public string FooterStatusText
        {
            get
            {
                string reg = WindowsDuckingPref switch
                {
                    3 => AudioServiceReloaded ? " • AudioSrv: Synced" : " • Reg: Do Nothing",
                    1 => " • Reg: -80%",
                    2 => " • Reg: -50%",
                    0 => " • Reg: Mute",
                    _ => ""
                };
                string opt = (OptOutOkCount + OptOutFailCount) > 0
                    ? (OptOutFailCount > 0 ? $" • OptOut: {OptOutOkCount} OK/{OptOutFailCount} Ditolak" : $" • OptOut: {OptOutOkCount} OK")
                    : "";
                string plural = AppSessions.Count == 1 ? "" : "s";
                return $"WASAPI • {AppSessions.Count} app{plural}{reg}{opt}";
            }
        }

        public string FooterToolTip =>
            $"Registry UserDuckingPreference: {(WindowsDuckingPref?.ToString() ?? "Unknown")} (3 = Do Nothing)\n" +
            $"AudioSrv Reloaded: {(AudioServiceReloaded ? "Ya (Aktif Live)" : "Belum di sesi ini")}\n" +
            $"Session SetDuckingPreference(true): {OptOutOkCount} OK, {OptOutFailCount} Ditolak" +
            (LastOptOutHResult.HasValue ? $" (Last HR: 0x{LastOptOutHResult.Value:X8})" : "");

        public MainViewModel(bool isClassicTheme, bool antiDuckingEnabled)
        {
            _isClassicTheme = isClassicTheme;
            _antiDuckingEnabled = antiDuckingEnabled;
        }

        public void ApplySnapshot(MixerSnapshot snap)
        {
            AntiDuckingEnabled = snap.AntiDuckingEnabled;
            IsCallActive = snap.IsCallActive;
            IsTestingDucking = snap.IsTestingDucking;
            ActiveCallApp = snap.ActiveCallApp;
            WindowsDuckingPref = snap.WindowsDuckingPref;
            NeedsAudioServiceReload = snap.NeedsAudioServiceReload;
            AudioServiceReloaded = snap.AudioServiceReloaded;
            IsBluetoothHfpActive = snap.IsBluetoothHfpActive;
            BluetoothHfpDeviceName = snap.BluetoothHfpDeviceName;
            OptOutOkCount = snap.OptOutOkCount;
            OptOutFailCount = snap.OptOutFailCount;
            LastOptOutHResult = snap.LastOptOutHResult;
            ErrorMessage = snap.ErrorMessage;

            var options = new List<OutputDeviceOptionVm>(snap.Endpoints.Count);
            var endpointNamesById = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string defName = snap.Endpoints.Count > 0 ? snap.Endpoints[0].Name : "Speakers";

            foreach (var ep in snap.Endpoints)
            {
                endpointNamesById[ep.Id] = ep.Name;
                if (ep.IsDefault)
                {
                    defName = ep.Name;
                }
                options.Add(new OutputDeviceOptionVm
                {
                    Id = ep.Id,
                    Name = ep.Name,
                    IsDefault = ep.IsDefault
                });
            }

            _availableOutputDevices = options;
            Raise(nameof(AvailableOutputDevices));
            DefaultOutputName = defName;

            if (_lastDeviceTopologyVersion != snap.DeviceTopologyVersion)
            {
                bool hadPrevious = _lastDeviceTopologyVersion >= 0;
                _lastDeviceTopologyVersion = snap.DeviceTopologyVersion;
                if (hadPrevious)
                {
                    DeviceTopologyChanged?.Invoke();
                }
            }

            var inUse = EndpointSelector.SelectInUseEndpoints(snap.Endpoints, snap.Sessions);
            ReconcileEndpoints(inUse);
            ReconcileSessions(snap.Sessions, endpointNamesById, defName);
        }

        private void ReconcileEndpoints(IReadOnlyList<AudioEndpointInfo> incoming)
        {
            bool structuralChange = MasterDevices.Count != incoming.Count;
            if (!structuralChange)
            {
                for (int i = 0; i < incoming.Count; i++)
                {
                    if (!string.Equals(MasterDevices[i].Id, incoming[i].Id, StringComparison.OrdinalIgnoreCase))
                    {
                        structuralChange = true;
                        break;
                    }
                }
            }

            if (structuralChange)
            {
                var existing = new Dictionary<string, DeviceStripVm>(StringComparer.OrdinalIgnoreCase);
                foreach (var vm in MasterDevices) existing[vm.Id] = vm;

                MasterDevices.Clear();
                foreach (var ep in incoming)
                {
                    if (existing.TryGetValue(ep.Id, out var reused))
                    {
                        reused.IsClassic = IsClassicTheme;
                        reused.ApplySnapshot(ep);
                        MasterDevices.Add(reused);
                    }
                    else
                    {
                        MasterDevices.Add(new DeviceStripVm(ep, IsClassicTheme));
                    }
                }
                Raise(nameof(DevicesSectionTitle));
            }
            else
            {
                for (int i = 0; i < incoming.Count; i++)
                {
                    MasterDevices[i].ApplySnapshot(incoming[i]);
                }
            }
        }

        private void ReconcileSessions(
            IReadOnlyList<AudioSessionInfo> incoming,
            IReadOnlyDictionary<string, string> endpointNamesById,
            string defaultOutputName)
        {
            bool structuralChange = AppSessions.Count != incoming.Count;
            if (!structuralChange)
            {
                for (int i = 0; i < incoming.Count; i++)
                {
                    string gId = $"{incoming[i].EndpointId}::{incoming[i].Key}";
                    if (!string.Equals(AppSessions[i].GroupId, gId, StringComparison.OrdinalIgnoreCase))
                    {
                        structuralChange = true;
                        break;
                    }
                }
            }

            if (structuralChange)
            {
                var existing = new Dictionary<string, AppStripVm>(StringComparer.OrdinalIgnoreCase);
                foreach (var vm in AppSessions) existing[vm.GroupId] = vm;

                AppSessions.Clear();
                foreach (var info in incoming)
                {
                    string gId = $"{info.EndpointId}::{info.Key}";
                    if (existing.TryGetValue(gId, out var reused))
                    {
                        reused.IsClassic = IsClassicTheme;
                        reused.ApplySnapshot(info, endpointNamesById, defaultOutputName, AntiDuckingEnabled);
                        AppSessions.Add(reused);
                    }
                    else
                    {
                        AppSessions.Add(new AppStripVm(info, endpointNamesById, defaultOutputName, AntiDuckingEnabled, IsClassicTheme));
                    }
                }
                Raise(nameof(EmptyStateVisibility));
                Raise(nameof(FooterStatusText));
            }
            else
            {
                for (int i = 0; i < incoming.Count; i++)
                {
                    AppSessions[i].ApplySnapshot(incoming[i], endpointNamesById, defaultOutputName, AntiDuckingEnabled);
                }
            }
        }

        private void RaiseAntiDuckProperties()
        {
            Raise(nameof(CallBannerVisibility));
            Raise(nameof(NeedsReloadBannerVisibility));
            Raise(nameof(ReloadBannerText));
            Raise(nameof(AntiDuckHeaderButtonText));
            Raise(nameof(AntiDuckToolTip));
            Raise(nameof(AntiDuckAccentBrush));
            Raise(nameof(AntiDuckBgBrush));
            Raise(nameof(CallBannerBgBrush));
            Raise(nameof(CallBannerDescription));
            Raise(nameof(CallBannerActionLabel));
        }

        private void RaiseThemeProperties()
        {
            Raise(nameof(ThemeButtonLabel));
            Raise(nameof(TestButtonBrush));
            Raise(nameof(WindowBgBrush));
            Raise(nameof(HeaderBgBrush));
            Raise(nameof(PrimaryTextBrush));
            Raise(nameof(SubTextBrush));
            Raise(nameof(SectionTitleBrush));
            Raise(nameof(ButtonBgBrush));
            Raise(nameof(ButtonBorderBrush));
        }

        private static SolidColorBrush FreezeAlpha(byte r, byte g, byte b, byte a)
        {
            var br = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            br.Freeze();
            return br;
        }
    }
}
