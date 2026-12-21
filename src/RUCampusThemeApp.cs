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
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("RU Campus Windows Theme")]
[assembly: AssemblyDescription("Apply the University of Rajshahi campus theme on Windows 10 and Windows 11.")]
[assembly: AssemblyCompany("Salim Hosen Shohan")]
[assembly: AssemblyProduct("RU Campus Windows Theme")]
[assembly: AssemblyVersion("1.5.0.1")]
[assembly: AssemblyFileVersion("1.5.0.1")]

namespace RUCampusTheme
{
    internal sealed class WallpaperItem
    {
        public string FileName { get; set; }
        public string FullPath { get; set; }
        public string Title { get; set; }
        public string ResolutionText { get; set; }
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
        private readonly List<WallpaperItem> _wallpapers = new List<WallpaperItem>();
        private WallpaperItem _selectedWallpaper;
        private int _currentIndex;

        private Image _heroImageA;
        private Image _heroImageB;
        private bool _showLayerA = true;
        private TextBlock _heroTitleText;
        private TextBlock _heroMetaText;
        private TextBlock _heroCounterText;
        private TextBlock _badgeText;
        private Button _playPauseBtn;
        private UniformGrid _cardGrid;
        private ComboBox _intervalCombo;
        private ComboBox _modeCombo;
        private CheckBox _shuffleCheck;
        private CheckBox _autoColorCheck;
        private TextBlock _statusText;
        private Border _statusBar;
        private Button _applyButton;
        private DispatcherTimer _slideshowTimer;
        private bool _isPlaying = true;
        private int _syncRunning;

        // Teletalk Firefox Extension inspired palette
        private static readonly Brush PrimaryGradient = CreatePrimaryGradient();
        private static readonly Brush BgGradient = CreateBgGradient();
        private static readonly Brush CardBrush = Freeze(new SolidColorBrush(Color.FromRgb(255, 255, 255)));          // #FFFFFF
        private static readonly Brush CardSoftBrush = Freeze(new SolidColorBrush(Color.FromRgb(248, 250, 252)));      // #F8FAFC
        private static readonly Brush IndigoSoftBrush = Freeze(new SolidColorBrush(Color.FromRgb(238, 242, 255)));    // #EEF2FF
        private static readonly Brush BorderLightBrush = Freeze(new SolidColorBrush(Color.FromRgb(203, 213, 225)));   // #CBD5E1
        private static readonly Brush BorderIndigoBrush = Freeze(new SolidColorBrush(Color.FromRgb(199, 210, 254)));  // #C7D2FE
        private static readonly Brush IndigoBrush = Freeze(new SolidColorBrush(Color.FromRgb(79, 70, 229)));          // #4F46E5
        private static readonly Brush SkyHoverBrush = Freeze(new SolidColorBrush(Color.FromRgb(14, 165, 233)));       // #0EA5E9
        private static readonly Brush TextDarkBrush = Freeze(new SolidColorBrush(Color.FromRgb(30, 41, 59)));         // #1E293B
        private static readonly Brush TextMutedBrush = Freeze(new SolidColorBrush(Color.FromRgb(100, 116, 139)));     // #64748B
        private static readonly Brush WhiteBrush = Freeze(new SolidColorBrush(Color.FromRgb(255, 255, 255)));
        private static readonly Brush GlassBrush = Freeze(new SolidColorBrush(Color.FromArgb(52, 255, 255, 255)));
        private static readonly Brush GlassHoverBrush = Freeze(new SolidColorBrush(Color.FromArgb(92, 255, 255, 255)));
        private static readonly Brush GlassBorderBrush = Freeze(new SolidColorBrush(Color.FromArgb(100, 255, 255, 255)));
        private static readonly Brush SuccessBgBrush = Freeze(new SolidColorBrush(Color.FromRgb(240, 253, 244)));     // #F0FDF4
        private static readonly Brush SuccessBorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(34, 197, 94)));   // #22C55E
        private static readonly Brush SuccessTextBrush = Freeze(new SolidColorBrush(Color.FromRgb(21, 128, 61)));     // #15803D
        private static readonly Brush ErrorBgBrush = Freeze(new SolidColorBrush(Color.FromRgb(254, 242, 242)));       // #FEF2F2
        private static readonly Brush ErrorBorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(239, 68, 68)));     // #EF4444
        private static readonly Brush ErrorTextBrush = Freeze(new SolidColorBrush(Color.FromRgb(185, 28, 28)));       // #B91C1C

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        private const int SPI_SETDESKWALLPAPER = 0x0014;
        private const int SPIF_UPDATEINIFILE = 0x01;
        private const int SPIF_SENDCHANGE = 0x02;

        private static Brush CreatePrimaryGradient()
        {
            LinearGradientBrush g = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(79, 70, 229), 0.0));   // #4F46E5
            g.GradientStops.Add(new GradientStop(Color.FromRgb(124, 58, 237), 0.5));  // #7C3AED
            g.GradientStops.Add(new GradientStop(Color.FromRgb(14, 165, 233), 1.0));  // #0EA5E9
            return Freeze(g);
        }

        private static Brush CreateBgGradient()
        {
            LinearGradientBrush g = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1)
            };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(248, 250, 252), 0.0)); // #F8FAFC
            g.GradientStops.Add(new GradientStop(Color.FromRgb(238, 242, 255), 0.5)); // #EEF2FF
            g.GradientStops.Add(new GradientStop(Color.FromRgb(224, 242, 254), 1.0)); // #E0F2FE
            return Freeze(g);
        }

        private static T Freeze<T>(T freezable) where T : Freezable
        {
            freezable.Freeze();
            return freezable;
        }

        private static DropShadowEffect CardShadow()
        {
            return Freeze(new DropShadowEffect
            {
                Color = Color.FromRgb(79, 70, 229),
                BlurRadius = 18,
                ShadowDepth = 4,
                Opacity = 0.08,
                Direction = 270
            });
        }

        public MainWindow()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _bundledWallpapersDir = Path.Combine(_baseDir, "Themes", "DesktopBackground");

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _localThemeDir = Path.Combine(localAppData, "Microsoft", "Windows", "Themes", ThemeFolderName);
            _localWallpapersDir = Path.Combine(_localThemeDir, "DesktopBackground");

            Title = "RU Campus Windows Theme";
            Width = 960;
            Height = 760;
            MinWidth = 780;
            MinHeight = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BgGradient;
            Foreground = TextDarkBrush;
            FontFamily = new FontFamily("Segoe UI");

            TrySetWindowIcon();
            SeedLocalWallpapersFromBundle();
            LoadWallpapers();
            Content = BuildLayout();

            if (_wallpapers.Count > 0)
            {
                ShowWallpaperAtIndex(0, false);
                StartSlideshowTimer();
            }
            else
            {
                SetStatus("No wallpapers found.", true);
                _applyButton.IsEnabled = false;
            }

            Loaded += delegate
            {
                StartSilentWallpaperSync();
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
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp") continue;

                    string dest = Path.Combine(_localWallpapersDir, Path.GetFileName(file));
                    if (!File.Exists(dest))
                    {
                        File.Copy(file, dest, false);
                    }
                }
            }
            catch
            {
                // Non-fatal; fallback reads directly from bundled folder.
            }
        }

        private void TrySetWindowIcon()
        {
            try
            {
                string logoPath = Path.Combine(_baseDir, "Assets", "Square150x150Logo.png");
                if (File.Exists(logoPath))
                {
                    Icon = LoadBitmap(logoPath, 150);
                }
            }
            catch { }
        }

        private static string FriendlyTitleFromFileName(string fileName)
        {
            string lower = fileName.ToLowerInvariant();
            if (lower.Contains("1st_science")) return "First Science Building";
            if (lower.Contains("main_gate")) return "Main Gate (Motihar)";
            if (lower.Contains("admin_building_night")) return "Administration Building (Night)";
            if (lower.Contains("admin_building")) return "Administration Building";
            if (lower.Contains("shahid_minar")) return "Shaheed Minar";
            if (lower.Contains("bijoy_71")) return "Bijoy '71 Hall";

            string name = Path.GetFileNameWithoutExtension(fileName);
            name = Regex.Replace(name, @"^\d+[\s_-]*", "");
            name = name.Replace('_', ' ').Replace('-', ' ').Trim();
            if (string.IsNullOrEmpty(name)) return Path.GetFileNameWithoutExtension(fileName);
            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name);
        }

        private static BitmapImage LoadBitmap(string path, int decodeWidth)
        {
            BitmapImage bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            if (decodeWidth > 0)
            {
                bmp.DecodePixelWidth = decodeWidth;
            }
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }

        private void LoadWallpapers()
        {
            _wallpapers.Clear();
            string sourceDir = Directory.Exists(_localWallpapersDir) && Directory.GetFiles(_localWallpapersDir).Length > 0
                ? _localWallpapersDir
                : _bundledWallpapersDir;

            if (!Directory.Exists(sourceDir)) return;

            string[] files = Directory.GetFiles(sourceDir);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            foreach (string file in files)
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp") continue;

                try
                {
                    BitmapImage thumb = LoadBitmap(file, 360);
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

                    _wallpapers.Add(new WallpaperItem
                    {
                        FileName = Path.GetFileName(file),
                        FullPath = file,
                        Title = FriendlyTitleFromFileName(Path.GetFileName(file)),
                        ResolutionText = resText,
                        Thumbnail = thumb
                    });
                }
                catch { }
            }
        }

        private UIElement BuildLayout()
        {
            DockPanel shell = new DockPanel { LastChildFill = true };

            UIElement header = BuildHeader();
            DockPanel.SetDock(header, Dock.Top);
            shell.Children.Add(header);

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            StackPanel body = new StackPanel
            {
                Margin = new Thickness(24, 18, 24, 24)
            };

            body.Children.Add(BuildHeroSlideshowCard());
            body.Children.Add(BuildSectionLabel("CAMPUS GALLERY  —  CLICK ANY CARD TO SELECT"));
            body.Children.Add(BuildCardGallery());
            body.Children.Add(BuildSectionLabel("THEME & SLIDESHOW SETTINGS"));
            body.Children.Add(BuildOptionsCard());
            body.Children.Add(BuildActionBar());
            body.Children.Add(BuildStatusBar());

            scroll.Content = body;
            shell.Children.Add(scroll);
            return shell;
        }

        private UIElement BuildHeader()
        {
            Border headerBar = new Border
            {
                Background = PrimaryGradient,
                Padding = new Thickness(24, 14, 24, 14),
                Effect = Freeze(new DropShadowEffect
                {
                    Color = Color.FromRgb(79, 70, 229),
                    BlurRadius = 16,
                    ShadowDepth = 3,
                    Opacity = 0.25,
                    Direction = 270
                })
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            string logoPath = Path.Combine(_baseDir, "Assets", "Square150x150Logo.png");
            if (File.Exists(logoPath))
            {
                Border iconBorder = new Border
                {
                    Width = 44,
                    Height = 44,
                    CornerRadius = new CornerRadius(10),
                    ClipToBounds = true,
                    Margin = new Thickness(0, 0, 14, 0),
                    BorderBrush = GlassBorderBrush,
                    BorderThickness = new Thickness(1.5)
                };
                iconBorder.Child = new Image
                {
                    Source = LoadBitmap(logoPath, 96),
                    Stretch = Stretch.UniformToFill
                };
                Grid.SetColumn(iconBorder, 0);
                grid.Children.Add(iconBorder);
            }

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "RU Campus Windows Theme",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = WhiteBrush
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "University of Rajshahi  •  v1.5.0.1",
                FontSize = 12,
                Foreground = Freeze(new SolidColorBrush(Color.FromArgb(225, 255, 255, 255))),
                Margin = new Thickness(0, 1, 0, 0)
            });
            Grid.SetColumn(titleStack, 1);
            grid.Children.Add(titleStack);

            StackPanel rightActions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            Border badge = new Border
            {
                Background = GlassBrush,
                BorderBrush = GlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(11, 6, 11, 6),
                Margin = new Thickness(0, 0, 8, 0)
            };
            _badgeText = new TextBlock
            {
                Text = _wallpapers.Count + " Wallpapers",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = WhiteBrush
            };
            badge.Child = _badgeText;
            rightActions.Children.Add(badge);

            Button settingsHeaderBtn = CreateFlatButton(
                "Themes Settings",
                GlassBrush, GlassHoverBrush, GlassBorderBrush, WhiteBrush, 130, 32, 8);
            settingsHeaderBtn.FontSize = 12;
            settingsHeaderBtn.Click += OnOpenSettingsClick;
            rightActions.Children.Add(settingsHeaderBtn);

            Grid.SetColumn(rightActions, 2);
            grid.Children.Add(rightActions);

            headerBar.Child = grid;
            return headerBar;
        }

        private UIElement BuildSectionLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = IndigoBrush,
                Margin = new Thickness(2, 4, 0, 8)
            };
        }

        private UIElement BuildHeroSlideshowCard()
        {
            Border card = new Border
            {
                Background = CardBrush,
                BorderBrush = BorderIndigoBrush,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(14),
                ClipToBounds = true,
                Height = 290,
                Margin = new Thickness(0, 0, 0, 16),
                Effect = CardShadow()
            };

            Grid container = new Grid();

            _heroImageA = new Image
            {
                Stretch = Stretch.UniformToFill,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 1.0
            };
            _heroImageB = new Image
            {
                Stretch = Stretch.UniformToFill,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.0
            };
            RenderOptions.SetBitmapScalingMode(_heroImageA, BitmapScalingMode.HighQuality);
            RenderOptions.SetBitmapScalingMode(_heroImageB, BitmapScalingMode.HighQuality);
            container.Children.Add(_heroImageA);
            container.Children.Add(_heroImageB);

            // Top-right slideshow counter pill
            Border counterPill = new Border
            {
                Background = Freeze(new SolidColorBrush(Color.FromArgb(155, 15, 23, 42))),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 4, 10, 4),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(14)
            };
            _heroCounterText = new TextBlock
            {
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = WhiteBrush
            };
            counterPill.Child = _heroCounterText;
            container.Children.Add(counterPill);

            // Bottom gradient scrim + controls
            LinearGradientBrush scrim = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1)
            };
            scrim.GradientStops.Add(new GradientStop(Color.FromArgb(0, 15, 23, 42), 0.0));
            scrim.GradientStops.Add(new GradientStop(Color.FromArgb(205, 15, 23, 42), 1.0));
            scrim.Freeze();

            Border overlay = new Border
            {
                Background = scrim,
                VerticalAlignment = VerticalAlignment.Bottom,
                Padding = new Thickness(18, 42, 18, 14)
            };

            Grid overlayGrid = new Grid();
            overlayGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            overlayGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel caption = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
            _heroTitleText = new TextBlock
            {
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Foreground = WhiteBrush
            };
            _heroMetaText = new TextBlock
            {
                FontSize = 12,
                Foreground = Freeze(new SolidColorBrush(Color.FromRgb(226, 232, 240))),
                Margin = new Thickness(0, 2, 0, 0)
            };
            caption.Children.Add(_heroTitleText);
            caption.Children.Add(_heroMetaText);
            Grid.SetColumn(caption, 0);
            overlayGrid.Children.Add(caption);

            StackPanel controls = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Bottom
            };

            Button prevBtn = CreateFlatButton("‹ Prev", GlassBrush, GlassHoverBrush, GlassBorderBrush, WhiteBrush, 68, 30, 8);
            prevBtn.FontSize = 12;
            prevBtn.Margin = new Thickness(0, 0, 6, 0);
            prevBtn.Click += delegate { StepSlideshow(-1); };

            _playPauseBtn = CreateFlatButton("❚❚ Pause", GlassBrush, GlassHoverBrush, GlassBorderBrush, WhiteBrush, 82, 30, 8);
            _playPauseBtn.FontSize = 12;
            _playPauseBtn.Margin = new Thickness(0, 0, 6, 0);
            _playPauseBtn.Click += delegate { ToggleSlideshowPlayback(); };

            Button nextBtn = CreateFlatButton("Next ›", GlassBrush, GlassHoverBrush, GlassBorderBrush, WhiteBrush, 68, 30, 8);
            nextBtn.FontSize = 12;
            nextBtn.Click += delegate { StepSlideshow(1); };

            controls.Children.Add(prevBtn);
            controls.Children.Add(_playPauseBtn);
            controls.Children.Add(nextBtn);
            Grid.SetColumn(controls, 1);
            overlayGrid.Children.Add(controls);

            overlay.Child = overlayGrid;
            container.Children.Add(overlay);

            card.Child = container;
            return card;
        }

        private UIElement BuildCardGallery()
        {
            _cardGrid = new UniformGrid
            {
                Columns = 3,
                Margin = new Thickness(-5, 0, -5, 14)
            };
            RebuildCardGallery();
            return _cardGrid;
        }

        private void RebuildCardGallery()
        {
            if (_cardGrid == null) return;
            _cardGrid.Children.Clear();

            for (int i = 0; i < _wallpapers.Count; i++)
            {
                int idx = i;
                WallpaperItem item = _wallpapers[i];

                Border card = new Border
                {
                    Background = CardBrush,
                    BorderBrush = (item == _selectedWallpaper) ? IndigoBrush : BorderIndigoBrush,
                    BorderThickness = new Thickness(item == _selectedWallpaper ? 2 : 1.25),
                    CornerRadius = new CornerRadius(10),
                    Margin = new Thickness(5, 0, 5, 10),
                    ClipToBounds = true,
                    Cursor = Cursors.Hand,
                    Effect = CardShadow()
                };

                StackPanel stack = new StackPanel();

                Border imgHost = new Border
                {
                    Height = 104,
                    ClipToBounds = true,
                    Background = IndigoSoftBrush
                };
                Image img = new Image
                {
                    Source = item.Thumbnail,
                    Stretch = Stretch.UniformToFill
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                imgHost.Child = img;
                stack.Children.Add(imgHost);

                StackPanel meta = new StackPanel
                {
                    Margin = new Thickness(10, 8, 10, 8)
                };
                meta.Children.Add(new TextBlock
                {
                    Text = item.Title,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = TextDarkBrush,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                meta.Children.Add(new TextBlock
                {
                    Text = item.ResolutionText,
                    FontSize = 11,
                    Foreground = TextMutedBrush,
                    Margin = new Thickness(0, 1, 0, 0)
                });
                stack.Children.Add(meta);

                card.Child = stack;

                card.MouseLeftButtonUp += delegate
                {
                    ShowWallpaperAtIndex(idx, true);
                };
                card.MouseEnter += delegate
                {
                    if (_selectedWallpaper != item)
                    {
                        card.BorderBrush = SkyHoverBrush;
                        card.Background = IndigoSoftBrush;
                    }
                };
                card.MouseLeave += delegate
                {
                    if (_selectedWallpaper != item)
                    {
                        card.BorderBrush = BorderIndigoBrush;
                        card.Background = CardBrush;
                    }
                };

                item.CardBorder = card;
                _cardGrid.Children.Add(card);
            }

            if (_badgeText != null)
            {
                _badgeText.Text = _wallpapers.Count + " Wallpapers";
            }
        }

        private void ShowWallpaperAtIndex(int index, bool animate)
        {
            if (_wallpapers.Count == 0) return;
            _currentIndex = ((index % _wallpapers.Count) + _wallpapers.Count) % _wallpapers.Count;
            WallpaperItem item = _wallpapers[_currentIndex];
            _selectedWallpaper = item;

            BitmapImage fullBmp;
            try
            {
                fullBmp = LoadBitmap(item.FullPath, 1280);
            }
            catch
            {
                fullBmp = item.Thumbnail;
            }

            Image incoming = _showLayerA ? _heroImageB : _heroImageA;
            Image outgoing = _showLayerA ? _heroImageA : _heroImageB;
            incoming.Source = fullBmp;
            _showLayerA = !_showLayerA;

            if (animate)
            {
                DoubleAnimation fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(480))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                DoubleAnimation fadeOut = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(480))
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
            _heroMetaText.Text = item.ResolutionText + "  •  Selected as starting wallpaper";
            _heroCounterText.Text = (_currentIndex + 1) + " / " + _wallpapers.Count;

            foreach (WallpaperItem wp in _wallpapers)
            {
                if (wp.CardBorder == null) continue;
                bool active = (wp == item);
                wp.CardBorder.BorderBrush = active ? IndigoBrush : BorderIndigoBrush;
                wp.CardBorder.BorderThickness = new Thickness(active ? 2 : 1.25);
                wp.CardBorder.Background = active ? IndigoSoftBrush : CardBrush;
            }
        }

        private void StartSlideshowTimer()
        {
            _slideshowTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(4.5)
            };
            _slideshowTimer.Tick += delegate
            {
                if (_isPlaying && _wallpapers.Count > 1)
                {
                    ShowWallpaperAtIndex(_currentIndex + 1, true);
                }
            };
            _slideshowTimer.Start();
        }

        private void StepSlideshow(int delta)
        {
            ShowWallpaperAtIndex(_currentIndex + delta, true);
            if (_slideshowTimer != null && _isPlaying)
            {
                _slideshowTimer.Stop();
                _slideshowTimer.Start();
            }
        }

        private void ToggleSlideshowPlayback()
        {
            _isPlaying = !_isPlaying;
            _playPauseBtn.Content = _isPlaying ? "❚❚ Pause" : "▶ Play";
        }

        private UIElement BuildOptionsCard()
        {
            Border card = new Border
            {
                Background = CardBrush,
                BorderBrush = BorderIndigoBrush,
                BorderThickness = new Thickness(1.25),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 14, 18, 14),
                Margin = new Thickness(0, 0, 0, 14),
                Effect = CardShadow()
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel intervalPanel = new StackPanel();
            intervalPanel.Children.Add(new TextBlock
            {
                Text = "Slideshow Interval",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextDarkBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });
            _intervalCombo = new ComboBox
            {
                Height = 34,
                FontSize = 13,
                Padding = new Thickness(8, 4, 8, 4),
                BorderBrush = BorderLightBrush,
                Background = CardSoftBrush,
                Foreground = TextDarkBrush
            };
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 1 minute", Milliseconds = 60000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 10 minutes", Milliseconds = 600000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 30 minutes", Milliseconds = 1800000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 1 hour", Milliseconds = 3600000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 6 hours", Milliseconds = 21600000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 1 day", Milliseconds = 86400000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Single wallpaper (no slideshow)", Milliseconds = 0, IsSlideshowEnabled = false });
            _intervalCombo.SelectedIndex = 2;
            intervalPanel.Children.Add(_intervalCombo);
            Grid.SetRow(intervalPanel, 0);
            Grid.SetColumn(intervalPanel, 0);
            grid.Children.Add(intervalPanel);

            StackPanel modePanel = new StackPanel();
            modePanel.Children.Add(new TextBlock
            {
                Text = "Windows Color Mode",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextDarkBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });
            _modeCombo = new ComboBox
            {
                Height = 34,
                FontSize = 13,
                Padding = new Thickness(8, 4, 8, 4),
                BorderBrush = BorderLightBrush,
                Background = CardSoftBrush,
                Foreground = TextDarkBrush
            };
            _modeCombo.Items.Add(new ModeOption { Label = "Dark Taskbar + Light Apps (Default)", AppMode = "Light", SystemMode = "Dark" });
            _modeCombo.Items.Add(new ModeOption { Label = "Dark Mode (Taskbar & Apps)", AppMode = "Dark", SystemMode = "Dark" });
            _modeCombo.Items.Add(new ModeOption { Label = "Light Mode (Taskbar & Apps)", AppMode = "Light", SystemMode = "Light" });
            _modeCombo.SelectedIndex = 0;
            modePanel.Children.Add(_modeCombo);
            Grid.SetRow(modePanel, 0);
            Grid.SetColumn(modePanel, 2);
            grid.Children.Add(modePanel);

            _shuffleCheck = new CheckBox
            {
                Content = "Shuffle slideshow wallpapers",
                Foreground = TextDarkBrush,
                FontSize = 12.5,
                IsChecked = false,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(_shuffleCheck, 2);
            Grid.SetColumn(_shuffleCheck, 0);
            grid.Children.Add(_shuffleCheck);

            _autoColorCheck = new CheckBox
            {
                Content = "Auto-pick accent color from wallpaper",
                Foreground = TextDarkBrush,
                FontSize = 12.5,
                IsChecked = true,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(_autoColorCheck, 2);
            Grid.SetColumn(_autoColorCheck, 2);
            grid.Children.Add(_autoColorCheck);

            card.Child = grid;
            return card;
        }

        private static Button CreateFlatButton(string text, Brush background, Brush hoverBg, Brush borderBrush, Brush foreground, double minWidth, double height, double radius)
        {
            Button btn = new Button
            {
                Content = text,
                MinWidth = minWidth,
                Height = height,
                Padding = new Thickness(14, 0, 14, 0),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = foreground,
                Background = background,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1.25),
                Cursor = Cursors.Hand
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);

            template.VisualTree = border;
            btn.Template = template;

            btn.MouseEnter += delegate
            {
                if (btn.IsEnabled) btn.Background = hoverBg;
            };
            btn.MouseLeave += delegate
            {
                if (btn.IsEnabled) btn.Background = background;
            };

            return btn;
        }

        private UIElement BuildActionBar()
        {
            Grid grid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _applyButton = CreateFlatButton("Apply Theme", PrimaryGradient, PrimaryGradient, IndigoBrush, WhiteBrush, 185, 42, 9);
            _applyButton.FontSize = 14;
            _applyButton.Effect = Freeze(new DropShadowEffect
            {
                Color = Color.FromRgb(79, 70, 229),
                BlurRadius = 12,
                ShadowDepth = 3,
                Opacity = 0.28,
                Direction = 270
            });
            _applyButton.MouseEnter += delegate { if (_applyButton.IsEnabled) _applyButton.Opacity = 0.92; };
            _applyButton.MouseLeave += delegate { if (_applyButton.IsEnabled) _applyButton.Opacity = 1.0; };
            _applyButton.Click += OnApplyThemeClick;
            Grid.SetColumn(_applyButton, 0);
            grid.Children.Add(_applyButton);

            Button settingsBtn = CreateFlatButton("Open Themes Settings", CardBrush, IndigoSoftBrush, BorderIndigoBrush, IndigoBrush, 185, 42, 9);
            settingsBtn.FontSize = 13.5;
            settingsBtn.Click += OnOpenSettingsClick;
            Grid.SetColumn(settingsBtn, 2);
            grid.Children.Add(settingsBtn);

            return grid;
        }

        private UIElement BuildStatusBar()
        {
            _statusBar = new Border
            {
                Background = CardBrush,
                BorderBrush = BorderIndigoBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(14, 10, 14, 10)
            };
            _statusText = new TextBlock
            {
                Text = "Ready. Pick a wallpaper card, choose your slideshow interval, and click \"Apply Theme\".",
                FontSize = 12.5,
                Foreground = TextMutedBrush,
                TextWrapping = TextWrapping.Wrap
            };
            _statusBar.Child = _statusText;
            return _statusBar;
        }

        private void SetStatus(string message, bool isError, bool isSuccess = false)
        {
            _statusText.Text = message;
            if (isError)
            {
                _statusBar.Background = ErrorBgBrush;
                _statusBar.BorderBrush = ErrorBorderBrush;
                _statusText.Foreground = ErrorTextBrush;
            }
            else if (isSuccess)
            {
                _statusBar.Background = SuccessBgBrush;
                _statusBar.BorderBrush = SuccessBorderBrush;
                _statusText.Foreground = SuccessTextBrush;
            }
            else
            {
                _statusBar.Background = CardBrush;
                _statusBar.BorderBrush = BorderIndigoBrush;
                _statusText.Foreground = TextMutedBrush;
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
            sb.AppendLine("; Computer - SHIDI_SERVER");
            sb.AppendLine(@"[CLSID\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\DefaultIcon]");
            sb.AppendLine(@"DefaultValue=%SystemRoot%\System32\imageres.dll,-109");
            sb.AppendLine();
            sb.AppendLine("; UsersFiles - SHIDI_USERFILES");
            sb.AppendLine(@"[CLSID\{59031A47-3F72-44A7-89C5-5595FE6B30EE}\DefaultIcon]");
            sb.AppendLine(@"DefaultValue=%SystemRoot%\System32\imageres.dll,-123");
            sb.AppendLine();
            sb.AppendLine("; Network - SHIDI_MYNETWORK");
            sb.AppendLine(@"[CLSID\{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}\DefaultIcon]");
            sb.AppendLine(@"DefaultValue=%SystemRoot%\System32\imageres.dll,-25");
            sb.AppendLine();
            sb.AppendLine("; Recycle Bin - SHIDI_RECYCLERFULL SHIDI_RECYCLER");
            sb.AppendLine(@"[CLSID\{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon]");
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
            sb.AppendLine("; IDS_SCHEME_DEFAULT");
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

                foreach (WallpaperItem wp in _wallpapers)
                {
                    string dest = Path.Combine(_localWallpapersDir, wp.FileName);
                    if (!string.Equals(Path.GetFullPath(wp.FullPath), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                    {
                        File.Copy(wp.FullPath, dest, true);
                    }
                }

                string selectedDest = Path.Combine(_localWallpapersDir, _selectedWallpaper.FileName);
                string themeContent = BuildThemeIniContent(selectedDest, interval, mode, shuffle, autoColor);
                string targetThemePath = Path.Combine(_localThemeDir, ThemeFileName);
                File.WriteAllText(targetThemePath, themeContent, new UnicodeEncoding(false, true));

                // Apply slideshow interval & color mode directly to Windows registry so they take effect immediately.
                ApplySlideshowRegistry(interval, shuffle);
                ApplyColorModeRegistry(mode);

                ProcessStartInfo psi = new ProcessStartInfo(targetThemePath)
                {
                    UseShellExecute = true
                };
                Process.Start(psi);

                if (!interval.IsSlideshowEnabled)
                {
                    SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, selectedDest, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                }

                string intervalNote = interval.IsSlideshowEnabled ? (" (" + interval.Label + ")") : " (Single wallpaper)";
                SetStatus("Applied! \"" + ThemeDisplayName + "\"" + intervalNote + " is now active in Windows Themes.", false, true);
            }
            catch (Exception ex)
            {
                SetStatus("Failed to apply theme: " + ex.Message, true);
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
                SetStatus("Could not open Windows Themes Settings: " + ex.Message, true);
            }
        }

        // Silent background wallpaper sync from GitHub wallpapers.json (no popups or notifications).
        private void StartSilentWallpaperSync()
        {
            if (Interlocked.Exchange(ref _syncRunning, 1) == 1) return;

            Thread worker = new Thread(new ThreadStart(delegate
            {
                bool downloadedAny = false;
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                    Directory.CreateDirectory(_localWallpapersDir);

                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "RUCampusWindowsTheme/1.5.0.1");
                        string json = wc.DownloadString(RemoteManifestUrl);
                        if (!string.IsNullOrEmpty(json))
                        {
                            MatchCollection entries = Regex.Matches(
                                json,
                                "\"file\"\\s*:\\s*\"([^\"]+)\"[\\s\\S]*?\"url\"\\s*:\\s*\"([^\"]+)\"");

                            foreach (Match m in entries)
                            {
                                string rawFile = m.Groups[1].Value;
                                string url = m.Groups[2].Value;
                                string safeFile = Path.GetFileName(rawFile);
                                if (string.IsNullOrEmpty(safeFile)) continue;

                                string ext = Path.GetExtension(safeFile).ToLowerInvariant();
                                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp") continue;

                                string dest = Path.Combine(_localWallpapersDir, safeFile);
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
                catch
                {
                    // Silent by design: ignore network or offline errors.
                }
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
                        if (!string.IsNullOrEmpty(prevFile))
                        {
                            for (int i = 0; i < _wallpapers.Count; i++)
                            {
                                if (string.Equals(_wallpapers[i].FileName, prevFile, StringComparison.OrdinalIgnoreCase))
                                {
                                    _selectedWallpaper = _wallpapers[i];
                                    _currentIndex = i;
                                    break;
                                }
                            }
                        }
                        RebuildCardGallery();
                        if (_wallpapers.Count > 0)
                        {
                            _heroCounterText.Text = (_currentIndex + 1) + " / " + _wallpapers.Count;
                        }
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
