using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("RU Campus Windows Theme")]
[assembly: AssemblyDescription("Apply the University of Rajshahi campus theme on Windows 10 and Windows 11.")]
[assembly: AssemblyCompany("Salim Hosen Shohan")]
[assembly: AssemblyProduct("RU Campus Windows Theme")]
[assembly: AssemblyVersion("1.5.0.3")]
[assembly: AssemblyFileVersion("1.5.0.3")]

namespace RUCampusTheme
{
    internal sealed class WallpaperItem
    {
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public string Title { get; set; }
        public string ResolutionText { get; set; }
        public string Category { get; set; }
        public BitmapImage Thumbnail { get; set; }
        public Border CardBorder { get; set; }
    }

    internal sealed class IntervalOption
    {
        public string Label { get; set; }
        public int Milliseconds { get; set; }
        public bool IsSlideshowEnabled { get; set; }
        public override string ToString() { return Label; }
    }

    internal sealed class ModeOption
    {
        public string Label { get; set; }
        public string AppMode { get; set; }
        public string SystemMode { get; set; }
        public override string ToString() { return Label; }
    }

    public sealed class MainWindow : Window
    {
        private const string ThemeDisplayName = "RU Campus Windows Theme";
        private const string ThemeGuid = "{5DFEA501-14C8-467A-8FBC-CC9C0475411B}";
        private const string ThemeFolderName = "RU Campus";
        private const string ThemeFileName = "RU_Campus.theme";
        private const string RemoteManifestUrl = "https://raw.githubusercontent.com/salimshohan/ru-campus-windows-theme/main/wallpapers.json";

        private readonly string _baseDir;
        private readonly string _bundledWallpapersDir;
        private readonly string _localThemeDir;
        private readonly string _localWallpapersDir;
        private readonly List<WallpaperItem> _allWallpapers = new List<WallpaperItem>();
        private readonly List<WallpaperItem> _filteredWallpapers = new List<WallpaperItem>();
        private WallpaperItem _selectedWallpaper;
        private int _currentIndex;
        private string _activeNav = "Home";
        private string _activeCategory = "Campus Gallery";
        private string _searchQuery = "";

        private Image _heroImageA;
        private Image _heroImageB;
        private bool _showLayerA = true;
        private TextBlock _heroTitleText;
        private TextBlock _heroResText;
        private StackPanel _dotsPanel;
        private UniformGrid _cardGrid;
        private Border _heroSection;
        private StackPanel _categoryBar;
        private Border _settingsPanel;
        private Border _aboutPanel;
        private ScrollViewer _mainScroll;

        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Button> _catButtons = new Dictionary<string, Button>();

        private ComboBox _intervalCombo;
        private ComboBox _modeCombo;
        private CheckBox _shuffleCheck;
        private CheckBox _autoColorCheck;
        private Button _applyButton;
        private TextBox _searchBox;
        private Border _toastOverlay;
        private TextBlock _toastTitle;
        private TextBlock _toastSub;
        private DispatcherTimer _toastTimer;
        private DispatcherTimer _slideshowTimer;
        private bool _isPlaying = true;
        private int _syncRunning;

        // Midnight Navy & Cyan-Violet theme matching the demo design
        private static readonly Brush WindowBgBrush = CreateWindowBg();
        private static readonly Brush SidebarBgBrush = CreateSidebarBg();
        private static readonly Brush ApplyBtnGradient = CreateApplyGradient();
        private static readonly Brush ActivePillGradient = CreateActivePillGradient();
        private static readonly Brush AccentLineGradient = CreateAccentLineGradient();
        private static readonly Brush TitleBarBrush = Freeze(new SolidColorBrush(Color.FromRgb(6, 16, 38)));
        private static readonly Brush CardBgBrush = Freeze(new SolidColorBrush(Color.FromRgb(13, 30, 62)));
        private static readonly Brush CardBorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(36, 70, 128)));
        private static readonly Brush CardHoverBorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(56, 189, 248)));
        private static readonly Brush PillBgBrush = Freeze(new SolidColorBrush(Color.FromArgb(190, 16, 36, 74)));
        private static readonly Brush PillBorderBrush = Freeze(new SolidColorBrush(Color.FromArgb(150, 56, 110, 185)));
        private static readonly Brush GlassDarkBrush = Freeze(new SolidColorBrush(Color.FromArgb(170, 8, 22, 50)));
        private static readonly Brush WhiteBrush = Freeze(new SolidColorBrush(Color.FromRgb(248, 250, 252)));
        private static readonly Brush MutedBrush = Freeze(new SolidColorBrush(Color.FromRgb(176, 196, 226)));
        private static readonly Brush SkyBrush = Freeze(new SolidColorBrush(Color.FromRgb(56, 189, 248)));
        private static readonly Brush TransparentBrush = Freeze(new SolidColorBrush(Colors.Transparent));
        private static readonly Brush ToastSuccessBg = Freeze(new SolidColorBrush(Color.FromArgb(245, 10, 32, 68)));
        private static readonly Brush ToastErrorBg = Freeze(new SolidColorBrush(Color.FromArgb(245, 95, 22, 32)));

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        private const int SPI_SETDESKWALLPAPER = 0x0014;
        private const int SPIF_UPDATEINIFILE = 0x01;
        private const int SPIF_SENDCHANGE = 0x02;

        private static Brush CreateWindowBg()
        {
            LinearGradientBrush g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(7, 20, 46), 0.0));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(12, 34, 74), 0.55));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(6, 16, 36), 1.0));
            return Freeze(g);
        }

        private static Brush CreateSidebarBg()
        {
            LinearGradientBrush g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(10, 38, 96), 0.0));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(8, 28, 72), 0.6));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(5, 19, 52), 1.0));
            return Freeze(g);
        }

        private static Brush CreateApplyGradient()
        {
            LinearGradientBrush g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(56, 189, 248), 0.0));   // #38BDF8
            g.GradientStops.Add(new GradientStop(Color.FromRgb(59, 130, 246), 0.5));   // #3B82F6
            g.GradientStops.Add(new GradientStop(Color.FromRgb(124, 58, 237), 1.0));   // #7C3AED
            return Freeze(g);
        }

        private static Brush CreateActivePillGradient()
        {
            LinearGradientBrush g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(14, 165, 233), 0.0));   // #0EA5E9
            g.GradientStops.Add(new GradientStop(Color.FromRgb(37, 99, 235), 1.0));    // #2563EB
            return Freeze(g);
        }

        private static Brush CreateAccentLineGradient()
        {
            LinearGradientBrush g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(56, 189, 248), 0.0));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(124, 58, 237), 1.0));
            return Freeze(g);
        }

        private static T Freeze<T>(T freezable) where T : Freezable
        {
            freezable.Freeze();
            return freezable;
        }

        private static DropShadowEffect GlowShadow(Color color, double blur, double opacity)
        {
            return Freeze(new DropShadowEffect
            {
                Color = color,
                BlurRadius = blur,
                ShadowDepth = 0,
                Opacity = opacity
            });
        }

        private static UIElement CreateFaIcon(string pathData, double size, Brush fill)
        {
            System.Windows.Shapes.Path p = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(pathData),
                Fill = fill,
                Stretch = Stretch.Uniform,
                Width = size,
                Height = size,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            return p;
        }

        // Font Awesome 6 Free Solid vector path data
        private const string FaHome = "M575.8 255.5c0 18-15 32.1-32 32.1l-32 0 .7 160.2c0 2.7-.2 5.4-.5 8.1l0 16.2c0 22.1-17.9 40-40 40l-16 0c-1.1 0-2.2 0-3.3-.1c-1.4 .1-2.8 .1-4.2 .1L416 512l-24 0c-22.1 0-40-17.9-40-40l0-24 0-64c0-17.7-14.3-32-32-32l-64 0c-17.7 0-32 14.3-32 32l0 64 0 24c0 22.1-17.9 40-40 40l-24 0-31.9 0c-1.5 0-3-.1-4.5-.2c-1.2 .1-2.4 .2-3.6 .2l-16 0c-22.1 0-40-17.9-40-40l0-112c0-.9 0-1.9 .1-2.8l0-69.7-32 0c-18 0-32-14-32-32.1c0-9 3-17 10-24L266.4 8c7-7 15-8 22-8s15 2 21 7L564.8 231.5c8 7 12 15 11 24z";
        private const string FaPalette = "M512 256c0 .9 0 1.8 0 2.7c-.4 36.5-33.6 61.3-70.1 61.3L344 320c-26.5 0-48 21.5-48 48c0 3.4 .4 6.7 1 9.9c2.1 10.2 6.5 20 10.8 29.9c6.1 13.8 12.1 27.5 12.1 42c0 31.8-21.6 60.7-53.4 62c-3.5 .1-7 .2-10.6 .2C114.6 512 0 397.4 0 256S114.6 0 256 0S512 114.6 512 256zM128 288a32 32 0 1 0 -64 0 32 32 0 1 0 64 0zm0-96a32 32 0 1 0 0-64 32 32 0 1 0 0 64zM288 96a32 32 0 1 0 -64 0 32 32 0 1 0 64 0zm96 96a32 32 0 1 0 0-64 32 32 0 1 0 0 64z";
        private const string FaImage = "M0 96C0 60.7 28.7 32 64 32l384 0c35.3 0 64 28.7 64 64l0 320c0 35.3-28.7 64-64 64L64 480c-35.3 0-64-28.7-64-64L0 96zM323.8 202.5c-4.5-6.6-11.9-10.5-19.8-10.5s-15.4 3.9-19.8 10.5l-87 127.6L170.7 297c-4.6-5.7-11.5-9-18.7-9s-14.2 3.3-18.7 9l-64 80c-5.8 7.2-6.9 17.1-2.9 25.4s12.4 13.6 21.6 13.6l96 0 32 0 208 0c8.9 0 17.1-4.9 21.2-12.8s3.6-17.4-1.4-24.7l-120-176zM112 192a48 48 0 1 0 0-96 48 48 0 1 0 0 96z";
        private const string FaGear = "M495.9 166.6c3.2 8.7 .5 18.4-6.4 24.6l-43.3 39.4c1.1 8.3 1.7 16.8 1.7 25.4s-.6 17.1-1.7 25.4l43.3 39.4c6.9 6.2 9.6 15.9 6.4 24.6c-4.4 11.9-9.7 23.3-15.8 34.3l-4.7 8.1c-6.6 11-14 21.4-22.1 31.2c-5.9 7.2-15.7 9.6-24.5 6.8l-55.7-17.7c-13.4 10.3-28.2 18.9-44 25.4l-12.5 57.1c-2 9.1-9 16.3-18.2 17.8c-13.8 2.3-28 3.5-42.5 3.5s-28.7-1.2-42.5-3.5c-9.2-1.5-16.2-8.7-18.2-17.8l-12.5-57.1c-15.8-6.5-30.6-15.1-44-25.4L83.1 425.9c-8.8 2.8-18.6 .3-24.5-6.8c-8.1-9.8-15.5-20.2-22.1-31.2l-4.7-8.1c-6.1-11-11.4-22.4-15.8-34.3c-3.2-8.7-.5-18.4 6.4-24.6l43.3-39.4C64.6 273.1 64 264.6 64 256s.6-17.1 1.7-25.4L22.4 191.2c-6.9-6.2-9.6-15.9-6.4-24.6c4.4-11.9 9.7-23.3 15.8-34.3l4.7-8.1c6.6-11 14-21.4 22.1-31.2c5.9-7.2 15.7-9.6 24.5-6.8l55.7 17.7c13.4-10.3 28.2-18.9 44-25.4l12.5-57.1c2-9.1 9-16.3 18.2-17.8C227.3 1.2 241.5 0 256 0s28.7 1.2 42.5 3.5c9.2 1.5 16.2 8.7 18.2 17.8l12.5 57.1c15.8 6.5 30.6 15.1 44 25.4l55.7-17.7c8.8-2.8 18.6-.3 24.5 6.8c8.1 9.8 15.5 20.2 22.1 31.2l4.7 8.1c6.1 11 11.4 22.4 15.8 34.3zM256 336a80 80 0 1 0 0-160 80 80 0 1 0 0 160z";
        private const string FaInfo = "M256 512A256 256 0 1 0 256 0a256 256 0 1 0 0 512zM216 336l24 0 0-64-24 0c-13.3 0-24-10.7-24-24s10.7-24 24-24l48 0c13.3 0 24 10.7 24 24l0 88 8 0c13.3 0 24 10.7 24 24s-10.7 24-24 24l-80 0c-13.3 0-24-10.7-24-24s10.7-24 24-24zm40-208a32 32 0 1 1 0 64 32 32 0 1 1 0-64z";
        private const string FaSearch = "M416 208c0 45.9-14.9 88.3-40 122.7L502.6 457.4c12.5 12.5 12.5 32.8 0 45.3s-32.8 12.5-45.3 0L330.7 376c-34.4 25.2-76.8 40-122.7 40C93.1 416 0 322.9 0 208S93.1 0 208 0S416 93.1 416 208zM208 352a144 144 0 1 0 0-288 144 144 0 1 0 0 288z";
        private const string FaCheck = "M438.6 105.4c12.5 12.5 12.5 32.8 0 45.3l-256 256c-12.5 12.5-32.8 12.5-45.3 0l-128-128c-12.5-12.5-12.5-32.8 0-45.3s32.8-12.5 45.3 0L160 338.7 393.4 105.4c12.5-12.5 32.8-12.5 45.3 0z";
        private const string FaBuilding = "M48 0C21.5 0 0 21.5 0 48L0 464c0 26.5 21.5 48 48 48l96 0 0-80c0-26.5 21.5-48 48-48s48 21.5 48 48l0 80 96 0c26.5 0 48-21.5 48-48l0-416c0-26.5-21.5-48-48-48L48 0z";
        private const string FaChevronLeft = "M9.4 233.4c-12.5 12.5-12.5 32.8 0 45.3l192 192c12.5 12.5 32.8 12.5 45.3 0s12.5-32.8 0-45.3L77.3 256 246.6 86.6c12.5-12.5 12.5-32.8 0-45.3s-32.8-12.5-45.3 0l-192 192z";
        private const string FaChevronRight = "M310.6 233.4c12.5 12.5 12.5 32.8 0 45.3l-192 192c-12.5 12.5-32.8 12.5-45.3 0s-12.5-32.8 0-45.3L242.7 256 73.4 86.6c-12.5-12.5-12.5-32.8 0-45.3s32.8-12.5 45.3 0l192 192z";

        public MainWindow()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _bundledWallpapersDir = System.IO.Path.Combine(_baseDir, "Themes", "DesktopBackground");

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _localThemeDir = System.IO.Path.Combine(localAppData, "Microsoft", "Windows", "Themes", ThemeFolderName);
            _localWallpapersDir = System.IO.Path.Combine(_localThemeDir, "DesktopBackground");

            Title = "RU Campus Windows Theme";
            Width = 1080;
            Height = 720;
            MinWidth = 900;
            MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            Background = WindowBgBrush;
            Foreground = WhiteBrush;
            FontFamily = new FontFamily("Segoe UI");

            TrySetWindowIcon();
            SeedLocalWallpapersFromBundle();
            LoadWallpapers();
            InitOptionControls();
            Content = BuildRootShell();

            ApplyFilterAndRefresh();
            if (_filteredWallpapers.Count > 0)
            {
                ShowWallpaperAtIndex(0, false);
                StartSlideshowTimer();
            }

            Loaded += delegate { StartSilentWallpaperSync(); };
        }

        private void InitOptionControls()
        {
            _intervalCombo = new ComboBox
            {
                Height = 36,
                FontSize = 13,
                Padding = new Thickness(10, 5, 10, 5),
                Foreground = Color.FromRgb(15, 23, 42) == Colors.Black ? WhiteBrush : new SolidColorBrush(Color.FromRgb(15, 23, 42))
            };
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 1 minute", Milliseconds = 60000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 10 minutes", Milliseconds = 600000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 30 minutes", Milliseconds = 1800000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 1 hour", Milliseconds = 3600000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 6 hours", Milliseconds = 21600000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 1 day", Milliseconds = 86400000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Single wallpaper (no slideshow)", Milliseconds = 0, IsSlideshowEnabled = false });
            _intervalCombo.SelectedIndex = 2;

            _modeCombo = new ComboBox
            {
                Height = 36,
                FontSize = 13,
                Padding = new Thickness(10, 5, 10, 5),
                Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42))
            };
            _modeCombo.Items.Add(new ModeOption { Label = "Dark Taskbar + Light Apps (Default)", AppMode = "Light", SystemMode = "Dark" });
            _modeCombo.Items.Add(new ModeOption { Label = "Dark Mode (Taskbar & Apps)", AppMode = "Dark", SystemMode = "Dark" });
            _modeCombo.Items.Add(new ModeOption { Label = "Light Mode (Taskbar & Apps)", AppMode = "Light", SystemMode = "Light" });
            _modeCombo.SelectedIndex = 0;

            _shuffleCheck = new CheckBox
            {
                Content = "Shuffle slideshow wallpapers",
                Foreground = WhiteBrush,
                FontSize = 13,
                IsChecked = false,
                VerticalContentAlignment = VerticalAlignment.Center
            };

            _autoColorCheck = new CheckBox
            {
                Content = "Auto-pick Windows accent color from wallpaper",
                Foreground = WhiteBrush,
                FontSize = 13,
                IsChecked = true,
                VerticalContentAlignment = VerticalAlignment.Center
            };
        }

        private void SeedLocalWallpapersFromBundle()
        {
            try
            {
                Directory.CreateDirectory(_localWallpapersDir);
                if (!Directory.Exists(_bundledWallpapersDir)) return;

                foreach (string file in Directory.GetFiles(_bundledWallpapersDir))
                {
                    string ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
                    if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp") continue;
                    string dest = System.IO.Path.Combine(_localWallpapersDir, System.IO.Path.GetFileName(file));
                    if (!File.Exists(dest)) File.Copy(file, dest, false);
                }
            }
            catch { }
        }

        private void TrySetWindowIcon()
        {
            try
            {
                string logoPath = System.IO.Path.Combine(_baseDir, "Assets", "Square150x150Logo.png");
                if (File.Exists(logoPath)) Icon = LoadBitmap(logoPath, 150);
            }
            catch { }
        }

        private static string FriendlyTitleFromFileName(string fileName)
        {
            string lower = fileName.ToLowerInvariant();
            if (lower.Contains("1st_science")) return "Administration Building";
            if (lower.Contains("main_gate")) return "Main Gate (Motihar)";
            if (lower.Contains("admin_building_night")) return "Administration Building (Night)";
            if (lower.Contains("admin_building")) return "First Science Building";
            if (lower.Contains("shahid_minar")) return "Shaheed Minar";
            if (lower.Contains("bijoy_71")) return "Bijoy '71 Hall";

            string name = System.IO.Path.GetFileNameWithoutExtension(fileName);
            name = Regex.Replace(name, @"^\d+[\s_-]*", "");
            name = name.Replace('_', ' ').Replace('-', ' ').Trim();
            if (string.IsNullOrEmpty(name)) return System.IO.Path.GetFileNameWithoutExtension(fileName);
            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name);
        }

        private static string DetectCategory(string fileName)
        {
            string lower = fileName.ToLowerInvariant();
            if (lower.Contains("science") || lower.Contains("admin") || lower.Contains("hall") || lower.Contains("gate"))
                return "RU Buildings";
            if (lower.Contains("sky") || lower.Contains("cloud") || lower.Contains("night"))
                return "Sky & Clouds";
            if (lower.Contains("tree") || lower.Contains("nature") || lower.Contains("garden") || lower.Contains("road"))
                return "Nature";
            return "Others";
        }

        private static BitmapImage LoadBitmap(string path, int decodeWidth)
        {
            BitmapImage bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }

        private void LoadWallpapers()
        {
            _allWallpapers.Clear();
            string sourceDir = Directory.Exists(_localWallpapersDir) && Directory.GetFiles(_localWallpapersDir).Length > 0
                ? _localWallpapersDir
                : _bundledWallpapersDir;
            if (!Directory.Exists(sourceDir)) return;

            string[] files = Directory.GetFiles(sourceDir);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            foreach (string file in files)
            {
                string ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp") continue;

                try
                {
                    string fileName = System.IO.Path.GetFileName(file);
                    BitmapImage thumb = LoadBitmap(file, 400);
                    string resText = "16:9 HD";
                    using (FileStream fs = File.OpenRead(file))
                    {
                        BitmapDecoder dec = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                        if (dec.Frames.Count > 0)
                        {
                            BitmapFrame frame = dec.Frames[0];
                            resText = frame.PixelWidth + " × " + frame.PixelHeight;
                        }
                    }

                    _allWallpapers.Add(new WallpaperItem
                    {
                        FileName = fileName,
                        FullPath = file,
                        Title = FriendlyTitleFromFileName(fileName),
                        ResolutionText = resText,
                        Category = DetectCategory(fileName),
                        Thumbnail = thumb
                    });
                }
                catch { }
            }
        }

        private UIElement BuildRootShell()
        {
            Grid outer = new Grid();
            outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
            outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            UIElement titleBar = BuildCustomTitleBar();
            Grid.SetRow(titleBar, 0);
            outer.Children.Add(titleBar);

            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            UIElement sidebar = BuildSidebar();
            Grid.SetColumn(sidebar, 0);
            body.Children.Add(sidebar);

            Grid mainArea = new Grid();
            mainArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            UIElement topActionBar = BuildTopSearchAndApplyBar();
            Grid.SetRow(topActionBar, 0);
            mainArea.Children.Add(topActionBar);

            _mainScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            StackPanel contentStack = new StackPanel { Margin = new Thickness(18, 2, 22, 22) };
            _heroSection = BuildHeroBanner();
            _categoryBar = BuildCategoryBar();
            _cardGrid = new UniformGrid { Columns = 3, Margin = new Thickness(-6, 4, -6, 6) };
            _settingsPanel = BuildSettingsPanel();
            _aboutPanel = BuildAboutPanel();

            contentStack.Children.Add(_heroSection);
            contentStack.Children.Add(_categoryBar);
            contentStack.Children.Add(_cardGrid);
            contentStack.Children.Add(_settingsPanel);
            contentStack.Children.Add(_aboutPanel);

            _mainScroll.Content = contentStack;
            Grid.SetRow(_mainScroll, 1);
            mainArea.Children.Add(_mainScroll);

            Grid.SetColumn(mainArea, 1);
            body.Children.Add(mainArea);

            Grid.SetRow(body, 1);
            outer.Children.Add(body);

            // Auto-vanishing toast overlay
            _toastOverlay = BuildToastOverlay();
            Grid.SetRowSpan(_toastOverlay, 2);
            Panel.SetZIndex(_toastOverlay, 100);
            outer.Children.Add(_toastOverlay);

            Border outerBorder = new Border
            {
                BorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(28, 56, 108))),
                BorderThickness = new Thickness(1),
                Child = outer
            };
            return outerBorder;
        }

        private UIElement BuildCustomTitleBar()
        {
            Border bar = new Border { Background = TitleBarBrush };
            bar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2)
                {
                    WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
                }
                else
                {
                    DragMove();
                }
            };

            Grid g = new Grid { Margin = new Thickness(14, 0, 6, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            string logoPath = System.IO.Path.Combine(_baseDir, "Assets", "Square44x44Logo.png");
            if (File.Exists(logoPath))
            {
                left.Children.Add(new Image
                {
                    Source = LoadBitmap(logoPath, 44),
                    Width = 18,
                    Height = 18,
                    Margin = new Thickness(0, 0, 8, 0)
                });
            }
            left.Children.Add(new TextBlock
            {
                Text = "RU Campus Windows Theme",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = WhiteBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(left, 0);
            g.Children.Add(left);

            StackPanel winBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button minBtn = CreateTitleBtn("—", false);
            minBtn.Click += delegate { WindowState = WindowState.Minimized; };
            Button maxBtn = CreateTitleBtn("□", false);
            maxBtn.Click += delegate { WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized; };
            Button closeBtn = CreateTitleBtn("✕", true);
            closeBtn.Click += delegate { Close(); };
            winBtns.Children.Add(minBtn);
            winBtns.Children.Add(maxBtn);
            winBtns.Children.Add(closeBtn);
            Grid.SetColumn(winBtns, 2);
            g.Children.Add(winBtns);

            bar.Child = g;
            return bar;
        }

        private static Button CreateTitleBtn(string symbol, bool isClose)
        {
            Button btn = new Button
            {
                Content = symbol,
                Width = 38,
                Height = 28,
                FontSize = 12,
                Foreground = MutedBrush,
                Background = TransparentBrush,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(cp);
            tpl.VisualTree = b;
            btn.Template = tpl;

            Brush hoverBg = Freeze(new SolidColorBrush(isClose ? Color.FromRgb(220, 38, 38) : Color.FromArgb(40, 255, 255, 255)));
            btn.MouseEnter += delegate { btn.Background = hoverBg; btn.Foreground = WhiteBrush; };
            btn.MouseLeave += delegate { btn.Background = TransparentBrush; btn.Foreground = MutedBrush; };
            return btn;
        }

        private UIElement BuildSidebar()
        {
            Border side = new Border
            {
                Background = SidebarBgBrush,
                BorderBrush = Freeze(new SolidColorBrush(Color.FromArgb(90, 56, 130, 246))),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Margin = new Thickness(12, 8, 4, 14),
                Padding = new Thickness(10, 16, 10, 14)
            };

            DockPanel dp = new DockPanel { LastChildFill = true };

            // Top RU Emblem
            StackPanel brand = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 18) };
            Border emblem = new Border
            {
                Width = 60,
                Height = 60,
                CornerRadius = new CornerRadius(30),
                BorderBrush = Freeze(new SolidColorBrush(Color.FromArgb(140, 255, 255, 255))),
                BorderThickness = new Thickness(1.5),
                ClipToBounds = true,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            };
            string logoPath = System.IO.Path.Combine(_baseDir, "Assets", "Square150x150Logo.png");
            if (File.Exists(logoPath))
            {
                emblem.Child = new Image { Source = LoadBitmap(logoPath, 120), Stretch = Stretch.UniformToFill };
            }
            else
            {
                emblem.Child = new TextBlock { Text = "RU", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = WhiteBrush, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            }
            brand.Children.Add(emblem);
            brand.Children.Add(new TextBlock
            {
                Text = "RU",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = WhiteBrush,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            DockPanel.SetDock(brand, Dock.Top);
            dp.Children.Add(brand);

            // Bottom version tag
            TextBlock verLabel = new TextBlock
            {
                Text = "v1.5.0.3  •  RU Theme",
                FontSize = 10.5,
                Foreground = Freeze(new SolidColorBrush(Color.FromArgb(150, 148, 163, 184))),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 8, 0, 0)
            };
            DockPanel.SetDock(verLabel, Dock.Bottom);
            dp.Children.Add(verLabel);

            StackPanel nav = new StackPanel();
            AddNavItem(nav, "Home", FaHome);
            AddNavItem(nav, "Themes", FaPalette);
            AddNavItem(nav, "Wallpapers", FaImage);
            AddNavItem(nav, "Settings", FaGear);
            AddNavItem(nav, "About", FaInfo);
            dp.Children.Add(nav);

            side.Child = dp;
            return side;
        }

        private void AddNavItem(StackPanel host, string name, string iconPath)
        {
            StackPanel contentRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            contentRow.Children.Add(CreateFaIcon(iconPath, 14, WhiteBrush));
            contentRow.Children.Add(new TextBlock
            {
                Text = name,
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });

            Button btn = new Button
            {
                Content = contentRow,
                Height = 38,
                Margin = new Thickness(0, 0, 0, 6),
                Padding = new Thickness(14, 0, 10, 0),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Foreground = MutedBrush,
                Background = TransparentBrush,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(cp);
            tpl.VisualTree = b;
            btn.Template = tpl;

            string key = name;
            btn.Click += delegate { SwitchNav(key); };
            btn.MouseEnter += delegate
            {
                if (_activeNav != key)
                {
                    btn.Background = Freeze(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)));
                    btn.Foreground = WhiteBrush;
                }
            };
            btn.MouseLeave += delegate
            {
                if (_activeNav != key)
                {
                    btn.Background = TransparentBrush;
                    btn.Foreground = MutedBrush;
                }
            };

            _navButtons[name] = btn;
            host.Children.Add(btn);
            UpdateNavStyles();
        }

        private void SwitchNav(string name)
        {
            _activeNav = name;
            UpdateNavStyles();

            bool showGallery = (name == "Home" || name == "Themes" || name == "Wallpapers");
            _heroSection.Visibility = (name == "Home" || name == "Themes") ? Visibility.Visible : Visibility.Collapsed;
            _categoryBar.Visibility = showGallery ? Visibility.Visible : Visibility.Collapsed;
            _cardGrid.Visibility = showGallery ? Visibility.Visible : Visibility.Collapsed;
            _settingsPanel.Visibility = (name == "Settings" || name == "Themes") ? Visibility.Visible : Visibility.Collapsed;
            _aboutPanel.Visibility = (name == "About") ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateNavStyles()
        {
            foreach (KeyValuePair<string, Button> kv in _navButtons)
            {
                bool active = (kv.Key == _activeNav);
                kv.Value.Background = active ? ActivePillGradient : TransparentBrush;
                kv.Value.Foreground = active ? WhiteBrush : MutedBrush;
                kv.Value.Effect = active ? GlowShadow(Color.FromRgb(14, 165, 233), 14, 0.45) : null;
            }
        }

        private UIElement BuildTopSearchAndApplyBar()
        {
            Grid g = new Grid { Margin = new Thickness(18, 10, 22, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border searchBorder = new Border
            {
                Background = GlassDarkBrush,
                BorderBrush = PillBorderBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(19),
                Height = 36,
                Padding = new Thickness(14, 0, 12, 0)
            };
            Grid sg = new Grid();
            sg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            sg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            FrameworkElement searchIcon = (FrameworkElement)CreateFaIcon(FaSearch, 13, MutedBrush);
            searchIcon.Margin = new Thickness(0, 0, 9, 0);
            _searchBox = new TextBox
            {
                Background = TransparentBrush,
                BorderThickness = new Thickness(0),
                Foreground = WhiteBrush,
                CaretBrush = WhiteBrush,
                FontSize = 12.5,
                VerticalContentAlignment = VerticalAlignment.Center,
                ToolTip = "Search wallpapers..."
            };
            _searchBox.TextChanged += delegate
            {
                _searchQuery = _searchBox.Text.Trim();
                ApplyFilterAndRefresh();
            };
            Grid.SetColumn(searchIcon, 0);
            Grid.SetColumn(_searchBox, 1);
            sg.Children.Add(searchIcon);
            sg.Children.Add(_searchBox);
            searchBorder.Child = sg;
            Grid.SetColumn(searchBorder, 1);
            g.Children.Add(searchBorder);

            StackPanel applyRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            applyRow.Children.Add(CreateFaIcon(FaPalette, 14, WhiteBrush));
            applyRow.Children.Add(new TextBlock { Text = "Apply Theme", Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });

            _applyButton = new Button
            {
                Content = applyRow,
                Height = 36,
                MinWidth = 148,
                Padding = new Thickness(18, 0, 18, 0),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = WhiteBrush,
                Background = ApplyBtnGradient,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Effect = GlowShadow(Color.FromRgb(56, 189, 248), 16, 0.45)
            };
            ControlTemplate applyTpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory ab = new FrameworkElementFactory(typeof(Border));
            ab.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            ab.SetValue(Border.CornerRadiusProperty, new CornerRadius(18));
            ab.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
            FrameworkElementFactory acp = new FrameworkElementFactory(typeof(ContentPresenter));
            acp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            acp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            ab.AppendChild(acp);
            applyTpl.VisualTree = ab;
            _applyButton.Template = applyTpl;
            _applyButton.MouseEnter += delegate { _applyButton.Opacity = 0.9; };
            _applyButton.MouseLeave += delegate { _applyButton.Opacity = 1.0; };
            _applyButton.Click += OnApplyThemeClick;
            Grid.SetColumn(_applyButton, 3);
            g.Children.Add(_applyButton);

            return g;
        }

        private Border BuildHeroBanner()
        {
            Border heroCard = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderBrush = CardBorderBrush,
                BorderThickness = new Thickness(1.2),
                Height = 285,
                ClipToBounds = true,
                Margin = new Thickness(0, 0, 0, 14),
                Background = Freeze(new SolidColorBrush(Color.FromRgb(8, 22, 50))),
                Effect = GlowShadow(Color.FromRgb(14, 165, 233), 20, 0.16)
            };

            Grid layout = new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(310) });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left crisp info panel
            StackPanel heroText = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(24, 12, 16, 12)
            };
            heroText.Children.Add(new TextBlock
            {
                Text = "RU Campus",
                FontSize = 30,
                FontWeight = FontWeights.ExtraBold,
                Foreground = WhiteBrush
            });
            heroText.Children.Add(new TextBlock
            {
                Text = "Windows Theme",
                FontSize = 27,
                FontWeight = FontWeights.Bold,
                Foreground = SkyBrush,
                Margin = new Thickness(0, -4, 0, 6)
            });
            heroText.Children.Add(new TextBlock
            {
                Text = "Feel the Rajshahi campus vibe on your Windows!",
                FontSize = 12.5,
                Foreground = MutedBrush,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });
            heroText.Children.Add(new Border
            {
                Width = 92,
                Height = 3,
                CornerRadius = new CornerRadius(1.5),
                Background = AccentLineGradient,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 14)
            });

            Border infoCard = new Border
            {
                Background = GlassDarkBrush,
                BorderBrush = PillBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 14, 10),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            StackPanel infoStack = new StackPanel();
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(CreateFaIcon(FaBuilding, 14, SkyBrush));
            _heroTitleText = new TextBlock
            {
                Text = "Loading...",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = WhiteBrush,
                Margin = new Thickness(8, 0, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            titleRow.Children.Add(_heroTitleText);
            infoStack.Children.Add(titleRow);
            infoStack.Children.Add(new TextBlock
            {
                Text = "University of Rajshahi",
                FontSize = 11.5,
                Foreground = MutedBrush,
                Margin = new Thickness(22, 2, 0, 6)
            });
            Border resBadge = new Border
            {
                Background = Freeze(new SolidColorBrush(Color.FromArgb(145, 14, 165, 233))),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 2, 8, 2),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(22, 0, 0, 0)
            };
            _heroResText = new TextBlock { FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = WhiteBrush };
            resBadge.Child = _heroResText;
            infoStack.Children.Add(resBadge);
            infoCard.Child = infoStack;
            heroText.Children.Add(infoCard);

            Grid.SetColumn(heroText, 0);
            layout.Children.Add(heroText);

            // Right full-clarity slideshow viewport (full image visible, centered!)
            Border slideFrame = new Border
            {
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 12, 12, 12),
                ClipToBounds = true,
                BorderBrush = PillBorderBrush,
                BorderThickness = new Thickness(1),
                Background = Freeze(new SolidColorBrush(Color.FromRgb(5, 14, 32)))
            };
            Grid slideGrid = new Grid();
            _heroImageA = new Image
            {
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 1.0
            };
            _heroImageB = new Image
            {
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.0
            };
            RenderOptions.SetBitmapScalingMode(_heroImageA, BitmapScalingMode.HighQuality);
            RenderOptions.SetBitmapScalingMode(_heroImageB, BitmapScalingMode.HighQuality);
            slideGrid.Children.Add(_heroImageA);
            slideGrid.Children.Add(_heroImageB);

            StackPanel navControls = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 12, 10)
            };
            Button prevBtn = CreateCircleIconBtn(FaChevronLeft);
            prevBtn.Click += delegate { StepSlideshow(-1); };
            _dotsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0)
            };
            Button nextBtn = CreateCircleIconBtn(FaChevronRight);
            nextBtn.Click += delegate { StepSlideshow(1); };

            navControls.Children.Add(prevBtn);
            navControls.Children.Add(_dotsPanel);
            navControls.Children.Add(nextBtn);
            slideGrid.Children.Add(navControls);

            slideFrame.Child = slideGrid;
            Grid.SetColumn(slideFrame, 1);
            layout.Children.Add(slideFrame);

            heroCard.Child = layout;
            return heroCard;
        }

        private static Button CreateCircleIconBtn(string iconPath)
        {
            Button btn = new Button
            {
                Content = CreateFaIcon(iconPath, 10, WhiteBrush),
                Width = 28,
                Height = 28,
                Foreground = WhiteBrush,
                Background = GlassDarkBrush,
                BorderBrush = PillBorderBrush,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            b.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            b.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(cp);
            tpl.VisualTree = b;
            btn.Template = tpl;
            btn.MouseEnter += delegate { btn.Background = ActivePillGradient; };
            btn.MouseLeave += delegate { btn.Background = GlassDarkBrush; };
            return btn;
        }

        private StackPanel BuildCategoryBar()
        {
            StackPanel panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 12)
            };

            string[] cats = new[] { "Campus Gallery", "RU Buildings", "Nature", "Sky & Clouds", "Others" };
            foreach (string c in cats)
            {
                string cat = c;
                Button btn = new Button
                {
                    Content = cat,
                    Height = 32,
                    Padding = new Thickness(16, 0, 16, 0),
                    Margin = new Thickness(0, 0, 8, 0),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = WhiteBrush,
                    Background = PillBgBrush,
                    BorderBrush = PillBorderBrush,
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand
                };
                ControlTemplate tpl = new ControlTemplate(typeof(Button));
                FrameworkElementFactory b = new FrameworkElementFactory(typeof(Border));
                b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                b.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
                b.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
                b.SetValue(Border.CornerRadiusProperty, new CornerRadius(16));
                b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
                FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
                cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
                b.AppendChild(cp);
                tpl.VisualTree = b;
                btn.Template = tpl;

                btn.Click += delegate
                {
                    _activeCategory = cat;
                    UpdateCategoryStyles();
                    ApplyFilterAndRefresh();
                };
                _catButtons[cat] = btn;
                panel.Children.Add(btn);
            }
            UpdateCategoryStyles();
            return panel;
        }

        private void UpdateCategoryStyles()
        {
            foreach (KeyValuePair<string, Button> kv in _catButtons)
            {
                bool active = (kv.Key == _activeCategory);
                kv.Value.Background = active ? ActivePillGradient : PillBgBrush;
                kv.Value.BorderBrush = active ? SkyBrush : PillBorderBrush;
                kv.Value.Foreground = active ? WhiteBrush : MutedBrush;
                kv.Value.Effect = active ? GlowShadow(Color.FromRgb(14, 165, 233), 10, 0.35) : null;
            }
        }

        private void ApplyFilterAndRefresh()
        {
            _filteredWallpapers.Clear();
            foreach (WallpaperItem wp in _allWallpapers)
            {
                bool catMatch = (_activeCategory == "Campus Gallery") || (wp.Category == _activeCategory);
                bool searchMatch = string.IsNullOrEmpty(_searchQuery) ||
                    wp.Title.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    wp.FileName.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;

                if (catMatch && searchMatch)
                {
                    _filteredWallpapers.Add(wp);
                }
            }

            RebuildCardGrid();
            RebuildDots();
        }

        private void RebuildCardGrid()
        {
            _cardGrid.Children.Clear();
            if (_filteredWallpapers.Count == 0)
            {
                TextBlock empty = new TextBlock
                {
                    Text = "No wallpapers in this category yet.",
                    Foreground = MutedBrush,
                    FontSize = 13,
                    Margin = new Thickness(8, 24, 8, 24)
                };
                _cardGrid.Children.Add(empty);
                return;
            }

            for (int i = 0; i < _filteredWallpapers.Count; i++)
            {
                int idx = i;
                WallpaperItem item = _filteredWallpapers[i];
                bool isSel = (item == _selectedWallpaper);

                Border card = new Border
                {
                    Background = CardBgBrush,
                    BorderBrush = isSel ? SkyBrush : CardBorderBrush,
                    BorderThickness = new Thickness(isSel ? 2 : 1),
                    CornerRadius = new CornerRadius(12),
                    Height = 148,
                    Margin = new Thickness(6),
                    ClipToBounds = true,
                    Cursor = Cursors.Hand
                };

                Grid g = new Grid();
                Image img = new Image { Source = item.Thumbnail, Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                g.Children.Add(img);

                LinearGradientBrush scrim = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                scrim.GradientStops.Add(new GradientStop(Color.FromArgb(0, 6, 16, 38), 0.35));
                scrim.GradientStops.Add(new GradientStop(Color.FromArgb(225, 6, 16, 38), 1.0));
                scrim.Freeze();

                Border footer = new Border
                {
                    Background = scrim,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Padding = new Thickness(12, 24, 10, 10)
                };
                Grid fg = new Grid();
                fg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                fg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                StackPanel meta = new StackPanel();
                meta.Children.Add(new TextBlock
                {
                    Text = item.Title,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = WhiteBrush,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                meta.Children.Add(new TextBlock
                {
                    Text = item.ResolutionText,
                    FontSize = 10.5,
                    Foreground = MutedBrush
                });
                Grid.SetColumn(meta, 0);
                fg.Children.Add(meta);

                Border quickIcon = new Border
                {
                    Width = 26,
                    Height = 26,
                    CornerRadius = new CornerRadius(13),
                    Background = Freeze(new SolidColorBrush(Color.FromArgb(140, 15, 35, 72))),
                    BorderBrush = PillBorderBrush,
                    BorderThickness = new Thickness(1),
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Child = CreateFaIcon(FaCheck, 11, WhiteBrush)
                };
                Grid.SetColumn(quickIcon, 1);
                fg.Children.Add(quickIcon);

                footer.Child = fg;
                g.Children.Add(footer);
                card.Child = g;

                card.MouseLeftButtonUp += delegate { ShowWallpaperAtIndex(idx, true); };
                card.MouseEnter += delegate { if (_selectedWallpaper != item) card.BorderBrush = CardHoverBorderBrush; };
                card.MouseLeave += delegate { if (_selectedWallpaper != item) card.BorderBrush = CardBorderBrush; };

                item.CardBorder = card;
                _cardGrid.Children.Add(card);
            }
        }

        private void RebuildDots()
        {
            if (_dotsPanel == null) return;
            _dotsPanel.Children.Clear();
            for (int i = 0; i < _filteredWallpapers.Count; i++)
            {
                bool active = (i == _currentIndex);
                Ellipse dot = new Ellipse
                {
                    Width = active ? 9 : 6,
                    Height = active ? 9 : 6,
                    Margin = new Thickness(3, 0, 3, 0),
                    Fill = active ? SkyBrush : Freeze(new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)))
                };
                _dotsPanel.Children.Add(dot);
            }
        }

        private Border BuildSettingsPanel()
        {
            Border panel = new Border
            {
                Background = CardBgBrush,
                BorderBrush = CardBorderBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20, 18, 20, 18),
                Margin = new Thickness(0, 6, 0, 12),
                Visibility = Visibility.Collapsed
            };

            StackPanel stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = "Slideshow & Theme Settings",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = WhiteBrush,
                Margin = new Thickness(0, 0, 0, 14)
            });

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(14) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel p1 = new StackPanel();
            p1.Children.Add(new TextBlock { Text = "Slideshow Interval", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = MutedBrush, Margin = new Thickness(0, 0, 0, 6) });
            p1.Children.Add(_intervalCombo);
            Grid.SetRow(p1, 0); Grid.SetColumn(p1, 0); grid.Children.Add(p1);

            StackPanel p2 = new StackPanel();
            p2.Children.Add(new TextBlock { Text = "Windows Color Mode", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = MutedBrush, Margin = new Thickness(0, 0, 0, 6) });
            p2.Children.Add(_modeCombo);
            Grid.SetRow(p2, 0); Grid.SetColumn(p2, 2); grid.Children.Add(p2);

            Grid.SetRow(_shuffleCheck, 2); Grid.SetColumn(_shuffleCheck, 0); grid.Children.Add(_shuffleCheck);
            Grid.SetRow(_autoColorCheck, 2); Grid.SetColumn(_autoColorCheck, 2); grid.Children.Add(_autoColorCheck);

            stack.Children.Add(grid);

            Button openWinSettings = new Button
            {
                Content = "Open Windows Themes Settings",
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 16, 0, 0),
                Padding = new Thickness(16, 8, 16, 8),
                Foreground = WhiteBrush,
                Background = PillBgBrush,
                BorderBrush = PillBorderBrush,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            openWinSettings.Click += OnOpenSettingsClick;
            stack.Children.Add(openWinSettings);

            panel.Child = stack;
            return panel;
        }

        private Border BuildAboutPanel()
        {
            Border panel = new Border
            {
                Background = CardBgBrush,
                BorderBrush = CardBorderBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(24, 22, 24, 22),
                Margin = new Thickness(0, 6, 0, 12),
                Visibility = Visibility.Collapsed
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "RU Campus Windows Theme", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = WhiteBrush });
            sp.Children.Add(new TextBlock { Text = "Version 1.5.0.3  •  Publisher: Salim Hosen Shohan", FontSize = 13, Foreground = SkyBrush, Margin = new Thickness(0, 4, 0, 12) });
            sp.Children.Add(new TextBlock
            {
                Text = "A lightweight Windows 10/11 desktop theme app featuring scenic photography of the University of Rajshahi campus. Click Apply Theme to activate your chosen wallpaper, slideshow interval, and color mode immediately.",
                FontSize = 13,
                Foreground = MutedBrush,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20
            });
            panel.Child = sp;
            return panel;
        }

        private Border BuildToastOverlay()
        {
            Border toast = new Border
            {
                Background = ToastSuccessBg,
                BorderBrush = SkyBrush,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(20, 12, 22, 12),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 28),
                Opacity = 0,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                Effect = GlowShadow(Color.FromRgb(14, 165, 233), 24, 0.5)
            };

            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            FrameworkElement toastCheck = (FrameworkElement)CreateFaIcon(FaCheck, 16, SkyBrush);
            toastCheck.Margin = new Thickness(0, 0, 12, 0);
            sp.Children.Add(toastCheck);
            StackPanel txt = new StackPanel();
            _toastTitle = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = WhiteBrush };
            _toastSub = new TextBlock { FontSize = 11.5, Foreground = MutedBrush, Margin = new Thickness(0, 1, 0, 0) };
            txt.Children.Add(_toastTitle);
            txt.Children.Add(_toastSub);
            sp.Children.Add(txt);
            toast.Child = sp;
            return toast;
        }

        private void ShowToast(string title, string subtitle, bool isError)
        {
            _toastTitle.Text = title;
            _toastSub.Text = subtitle;
            _toastOverlay.Background = isError ? ToastErrorBg : ToastSuccessBg;
            _toastOverlay.BorderBrush = isError ? Freeze(new SolidColorBrush(Color.FromRgb(239, 68, 68))) : SkyBrush;
            _toastOverlay.Visibility = Visibility.Visible;

            DoubleAnimation fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(180));
            _toastOverlay.BeginAnimation(UIElement.OpacityProperty, fadeIn);

            if (_toastTimer != null) _toastTimer.Stop();
            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1800) };
            _toastTimer.Tick += delegate
            {
                _toastTimer.Stop();
                DoubleAnimation fadeOut = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(320));
                fadeOut.Completed += delegate { _toastOverlay.Visibility = Visibility.Collapsed; };
                _toastOverlay.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            };
            _toastTimer.Start();
        }

        private void ShowWallpaperAtIndex(int index, bool animate)
        {
            if (_filteredWallpapers.Count == 0) return;
            _currentIndex = ((index % _filteredWallpapers.Count) + _filteredWallpapers.Count) % _filteredWallpapers.Count;
            WallpaperItem item = _filteredWallpapers[_currentIndex];
            _selectedWallpaper = item;

            BitmapImage fullBmp;
            try { fullBmp = LoadBitmap(item.FullPath, 1280); }
            catch { fullBmp = item.Thumbnail; }

            Image incoming = _showLayerA ? _heroImageB : _heroImageA;
            Image outgoing = _showLayerA ? _heroImageA : _heroImageB;
            incoming.Source = fullBmp;
            _showLayerA = !_showLayerA;

            if (animate)
            {
                DoubleAnimation fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(460))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                DoubleAnimation fadeOut = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(460))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                incoming.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                outgoing.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            }
            else
            {
                incoming.BeginAnimation(UIElement.OpacityProperty, null);
                outgoing.BeginAnimation(UIElement.OpacityProperty, null);
                incoming.Opacity = 1.0;
                outgoing.Opacity = 0.0;
            }

            _heroTitleText.Text = item.Title;
            _heroResText.Text = item.ResolutionText;

            foreach (WallpaperItem wp in _filteredWallpapers)
            {
                if (wp.CardBorder == null) continue;
                bool active = (wp == item);
                wp.CardBorder.BorderBrush = active ? SkyBrush : CardBorderBrush;
                wp.CardBorder.BorderThickness = new Thickness(active ? 2 : 1);
            }
            RebuildDots();
        }

        private void StartSlideshowTimer()
        {
            _slideshowTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5.0) };
            _slideshowTimer.Tick += delegate
            {
                if (_isPlaying && _filteredWallpapers.Count > 1 && _heroSection.Visibility == Visibility.Visible)
                {
                    ShowWallpaperAtIndex(_currentIndex + 1, true);
                }
            };
            _slideshowTimer.Start();
        }

        private void StepSlideshow(int delta)
        {
            ShowWallpaperAtIndex(_currentIndex + delta, true);
            if (_slideshowTimer != null)
            {
                _slideshowTimer.Stop();
                _slideshowTimer.Start();
            }
        }

        private string BuildThemeIniContent(string wallpaperIniPath, IntervalOption interval, ModeOption mode, bool shuffle, bool autoColor)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; RU Campus Windows Theme - University of Rajshahi");
            sb.AppendLine();
            sb.AppendLine("[Theme]");
            sb.AppendLine("DisplayName=" + ThemeDisplayName);
            sb.AppendLine("ThemeId=" + ThemeGuid);
            sb.AppendLine();
            sb.AppendLine("[CLSID\\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\\DefaultIcon]");
            sb.AppendLine(@"DefaultValue=%SystemRoot%\System32\imageres.dll,-109");
            sb.AppendLine();
            sb.AppendLine("[CLSID\\{59031A47-3F72-44A7-89C5-5595FE6B30EE}\\DefaultIcon]");
            sb.AppendLine(@"DefaultValue=%SystemRoot%\System32\imageres.dll,-123");
            sb.AppendLine();
            sb.AppendLine("[CLSID\\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\\DefaultIcon]");
            sb.AppendLine(@"DefaultValue=%SystemRoot%\System32\imageres.dll,-25");
            sb.AppendLine();
            sb.AppendLine("[CLSID\\{645FF040-5081-101B-9F08-00AA002F954E}\\DefaultIcon]");
            sb.AppendLine(@"Full=%SystemRoot%\System32\imageres.dll,-54");
            sb.AppendLine(@"Empty=%SystemRoot%\System32\imageres.dll,-55");
            sb.AppendLine();
            sb.AppendLine(@"[Control Panel\Cursors]");
            sb.AppendLine(@"AppStarting=%SystemRoot%\cursors\aero_working.ani");
            sb.AppendLine(@"Arrow=%SystemRoot%\cursors\aero_arrow.cur");
            sb.AppendLine(@"Hand=%SystemRoot%\cursors\aero_link.cur");
            sb.AppendLine(@"Help=%SystemRoot%\cursors\aero_helpsel.cur");
            sb.AppendLine(@"No=%SystemRoot%\cursors\aero_unavail.cur");
            sb.AppendLine(@"NWPen=%SystemRoot%\cursors\aero_pen.cur");
            sb.AppendLine(@"SizeAll=%SystemRoot%\cursors\aero_move.cur");
            sb.AppendLine(@"SizeNESW=%SystemRoot%\cursors\aero_nesw.cur");
            sb.AppendLine(@"SizeNS=%SystemRoot%\cursors\aero_ns.cur");
            sb.AppendLine(@"SizeNWSE=%SystemRoot%\cursors\aero_nwse.cur");
            sb.AppendLine(@"SizeWE=%SystemRoot%\cursors\aero_ew.cur");
            sb.AppendLine(@"UpArrow=%SystemRoot%\cursors\aero_up.cur");
            sb.AppendLine(@"Wait=%SystemRoot%\cursors\aero_busy.ani");
            sb.AppendLine("DefaultValue=Windows Default");
            sb.AppendLine();
            sb.AppendLine(@"[Control Panel\Desktop]");
            sb.AppendLine("Wallpaper=" + wallpaperIniPath);
            sb.AppendLine("Pattern=");
            sb.AppendLine("MultimonBackgrounds=0");
            sb.AppendLine("PicturePosition=4");
            sb.AppendLine();
            sb.AppendLine("[VisualStyles]");
            sb.AppendLine(@"Path=%SystemRoot%\resources\themes\Aero\Aero.msstyles");
            sb.AppendLine("ColorStyle=NormalColor");
            sb.AppendLine("Size=NormalSize");
            sb.AppendLine("ColorizationColor=0XC48C6C51");
            sb.AppendLine("Transparency=1");
            sb.AppendLine("Composition=1");
            sb.AppendLine("AutoColorization=" + (autoColor ? "1" : "0"));
            sb.AppendLine("AppMode=" + mode.AppMode);
            sb.AppendLine("SystemMode=" + mode.SystemMode);
            sb.AppendLine("VisualStyleVersion=10");
            sb.AppendLine();
            sb.AppendLine("[MasterThemeSelector]");
            sb.AppendLine("MTSM=RJSPBS");
            sb.AppendLine();
            sb.AppendLine("[Sounds]");
            sb.AppendLine("SchemeName=@mmres.dll,-800");
            if (interval.IsSlideshowEnabled)
            {
                sb.AppendLine();
                sb.AppendLine("[Slideshow]");
                sb.AppendLine("Interval=" + interval.Milliseconds);
                sb.AppendLine("Shuffle=" + (shuffle ? "1" : "0"));
                sb.AppendLine("ImagesRootPath=" + _localWallpapersDir);
            }
            return sb.ToString();
        }

        private static void ApplySlideshowRegistry(IntervalOption interval, bool shuffle)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\Personalization\Desktop Slideshow"))
            {
                if (key == null) return;
                if (interval.IsSlideshowEnabled)
                {
                    key.SetValue("Interval", interval.Milliseconds, RegistryValueKind.DWord);
                    key.SetValue("Shuffle", shuffle ? 1 : 0, RegistryValueKind.DWord);
                }
                else
                {
                    key.SetValue("Shuffle", 0, RegistryValueKind.DWord);
                }
            }
        }

        private static void ApplyColorModeRegistry(ModeOption mode)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                if (key == null) return;
                key.SetValue("AppsUseLightTheme", mode.AppMode == "Light" ? 1 : 0, RegistryValueKind.DWord);
                key.SetValue("SystemUsesLightTheme", mode.SystemMode == "Light" ? 1 : 0, RegistryValueKind.DWord);
            }
        }

        private void OnApplyThemeClick(object sender, RoutedEventArgs e)
        {
            if (_selectedWallpaper == null) return;

            try
            {
                IntervalOption interval = (IntervalOption)_intervalCombo.SelectedItem;
                ModeOption mode = (ModeOption)_modeCombo.SelectedItem;
                bool shuffle = _shuffleCheck.IsChecked == true;
                bool autoColor = _autoColorCheck.IsChecked == true;

                Directory.CreateDirectory(_localWallpapersDir);

                foreach (WallpaperItem wp in _allWallpapers)
                {
                    string dest = System.IO.Path.Combine(_localWallpapersDir, wp.FileName);
                    if (!string.Equals(System.IO.Path.GetFullPath(wp.FullPath), System.IO.Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                    {
                        File.Copy(wp.FullPath, dest, true);
                    }
                }

                string selectedDest = System.IO.Path.Combine(_localWallpapersDir, _selectedWallpaper.FileName);
                string themeContent = BuildThemeIniContent(selectedDest, interval, mode, shuffle, autoColor);
                string targetThemePath = System.IO.Path.Combine(_localThemeDir, ThemeFileName);
                File.WriteAllText(targetThemePath, themeContent, new UnicodeEncoding(false, true));

                ApplySlideshowRegistry(interval, shuffle);
                ApplyColorModeRegistry(mode);

                Process.Start(new ProcessStartInfo(targetThemePath) { UseShellExecute = true });

                if (!interval.IsSlideshowEnabled)
                {
                    SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, selectedDest, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                }

                ShowToast(ThemeDisplayName + " Applied!", _selectedWallpaper.Title + "  •  " + interval.Label, false);
            }
            catch (Exception ex)
            {
                ShowToast("Apply Failed", ex.Message, true);
            }
        }

        private void OnOpenSettingsClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("ms-settings:themes") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ShowToast("Could not open Settings", ex.Message, true);
            }
        }

        private void StartSilentWallpaperSync()
        {
            if (Interlocked.Exchange(ref _syncRunning, 1) == 1) return;

            Thread worker = new Thread(new ThreadStart(delegate
            {
                bool downloadedAny = false;
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    Directory.CreateDirectory(_localWallpapersDir);

                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "RUCampusWindowsTheme/1.5.0.3");
                        string json = wc.DownloadString(RemoteManifestUrl);
                        if (!string.IsNullOrEmpty(json))
                        {
                            MatchCollection entries = Regex.Matches(
                                json,
                                "\"file\"\\s*:\\s*\"([^\"]+)\"[\\s\\S]*?\"url\"\\s*:\\s*\"([^\"]+)\"");

                            foreach (Match m in entries)
                            {
                                string safeFile = System.IO.Path.GetFileName(m.Groups[1].Value);
                                string url = m.Groups[2].Value;
                                if (string.IsNullOrEmpty(safeFile)) continue;

                                string ext = System.IO.Path.GetExtension(safeFile).ToLowerInvariant();
                                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp") continue;

                                string dest = System.IO.Path.Combine(_localWallpapersDir, safeFile);
                                if (File.Exists(dest)) continue;
                                if (!url.StartsWith("https://raw.githubusercontent.com/salimshohan/ru-campus-windows-theme/", StringComparison.OrdinalIgnoreCase))
                                    continue;

                                string tmp = dest + ".download";
                                wc.DownloadFile(url, tmp);
                                if (new FileInfo(tmp).Length > 1024)
                                {
                                    File.Move(tmp, dest);
                                    downloadedAny = true;
                                }
                                else if (File.Exists(tmp))
                                {
                                    File.Delete(tmp);
                                }
                            }
                        }
                    }
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref _syncRunning, 0);
                }

                if (downloadedAny)
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        string prevFile = _selectedWallpaper != null ? _selectedWallpaper.FileName : null;
                        LoadWallpapers();
                        ApplyFilterAndRefresh();
                        if (!string.IsNullOrEmpty(prevFile))
                        {
                            for (int i = 0; i < _filteredWallpapers.Count; i++)
                            {
                                if (string.Equals(_filteredWallpapers[i].FileName, prevFile, StringComparison.OrdinalIgnoreCase))
                                {
                                    _currentIndex = i;
                                    _selectedWallpaper = _filteredWallpapers[i];
                                    break;
                                }
                            }
                        }
                        RebuildDots();
                    }));
                }
            }))
            {
                IsBackground = true
            };
            worker.Start();
        }

        [STAThread]
        public static void Main()
        {
            Application app = new Application();
            app.Run(new MainWindow());
        }
    }
}
