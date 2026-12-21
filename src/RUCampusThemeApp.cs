using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("RU Campus Windows Theme")]
[assembly: AssemblyDescription("Apply the University of Rajshahi campus theme on Windows 10 and Windows 11.")]
[assembly: AssemblyCompany("Salim Hosen Shohan")]
[assembly: AssemblyProduct("RU Campus Windows Theme")]
[assembly: AssemblyVersion("1.5.0.0")]
[assembly: AssemblyFileVersion("1.5.0.0")]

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

        private readonly string _baseDir;
        private readonly string _wallpapersDir;
        private readonly List<WallpaperItem> _wallpapers = new List<WallpaperItem>();
        private WallpaperItem _selectedWallpaper;

        private Image _heroImage;
        private TextBlock _heroTitleText;
        private TextBlock _heroMetaText;
        private ComboBox _intervalCombo;
        private ComboBox _modeCombo;
        private CheckBox _shuffleCheck;
        private CheckBox _autoColorCheck;
        private TextBlock _statusText;
        private Border _statusBar;
        private Button _applyButton;

        private static readonly Brush BgBrush = Freeze(new SolidColorBrush(Color.FromRgb(15, 23, 42)));        // #0F172A
        private static readonly Brush CardBrush = Freeze(new SolidColorBrush(Color.FromRgb(30, 41, 59)));      // #1E293B
        private static readonly Brush CardHoverBrush = Freeze(new SolidColorBrush(Color.FromRgb(40, 53, 74))); // #28354A
        private static readonly Brush BorderBrushCol = Freeze(new SolidColorBrush(Color.FromRgb(51, 65, 85))); // #334155
        private static readonly Brush AccentBrush = Freeze(new SolidColorBrush(Color.FromRgb(59, 130, 246)));  // #3B82F6
        private static readonly Brush AccentHoverBrush = Freeze(new SolidColorBrush(Color.FromRgb(37, 99, 235))); // #2563EB
        private static readonly Brush TextPrimaryBrush = Freeze(new SolidColorBrush(Color.FromRgb(248, 250, 252))); // #F8FAFC
        private static readonly Brush TextMutedBrush = Freeze(new SolidColorBrush(Color.FromRgb(148, 163, 184)));   // #94A3B8
        private static readonly Brush SuccessBgBrush = Freeze(new SolidColorBrush(Color.FromRgb(20, 83, 45)));      // #14532D
        private static readonly Brush SuccessBorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(34, 197, 94))); // #22C55E
        private static readonly Brush ErrorBgBrush = Freeze(new SolidColorBrush(Color.FromRgb(127, 29, 29)));       // #7F1D1D
        private static readonly Brush ErrorBorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(239, 68, 68)));   // #EF4444

        public MainWindow()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _wallpapersDir = Path.Combine(_baseDir, "Themes", "DesktopBackground");

            Title = "RU Campus Windows Theme";
            Width = 900;
            Height = 690;
            MinWidth = 760;
            MinHeight = 610;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = BgBrush;
            Foreground = TextPrimaryBrush;
            FontFamily = new FontFamily("Segoe UI");

            TrySetWindowIcon();
            LoadWallpapers();
            Content = BuildLayout();

            if (_wallpapers.Count > 0)
            {
                SelectWallpaper(_wallpapers[0]);
            }
            else
            {
                SetStatus("No wallpapers found in Themes\\DesktopBackground.", true);
                _applyButton.IsEnabled = false;
            }
        }

        private static T Freeze<T>(T freezable) where T : Freezable
        {
            freezable.Freeze();
            return freezable;
        }

        private void TrySetWindowIcon()
        {
            try
            {
                string logoPath = Path.Combine(_baseDir, "Assets", "Square150x150Logo.png");
                if (File.Exists(logoPath))
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(logoPath, UriKind.Absolute);
                    bmp.EndInit();
                    bmp.Freeze();
                    Icon = bmp;
                }
            }
            catch
            {
                // Ignore icon loading issues; app still runs cleanly.
            }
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
            name = name.Replace('_', ' ').Replace('-', ' ');
            return name;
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
            if (!Directory.Exists(_wallpapersDir)) return;

            string[] files = Directory.GetFiles(_wallpapersDir);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            foreach (string file in files)
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".bmp") continue;

                try
                {
                    BitmapImage thumb = LoadBitmap(file, 320);
                    string resText = "16:9 Wallpaper";
                    using (FileStream fs = File.OpenRead(file))
                    {
                        BitmapDecoder dec = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                        if (dec.Frames.Count > 0)
                        {
                            BitmapFrame frame = dec.Frames[0];
                            resText = frame.PixelWidth + " x " + frame.PixelHeight;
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
                catch
                {
                    // Skip unreadable image files.
                }
            }
        }

        private UIElement BuildLayout()
        {
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };

            StackPanel root = new StackPanel
            {
                Margin = new Thickness(24, 20, 24, 20)
            };

            root.Children.Add(BuildHeader());
            root.Children.Add(BuildHeroPreview());
            root.Children.Add(BuildThumbnailStrip());
            root.Children.Add(BuildOptionsCard());
            root.Children.Add(BuildActionBar());
            root.Children.Add(BuildStatusBar());

            scroll.Content = root;
            return scroll;
        }

        private UIElement BuildHeader()
        {
            Grid grid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            string logoPath = Path.Combine(_baseDir, "Assets", "Square150x150Logo.png");
            if (File.Exists(logoPath))
            {
                Border iconBorder = new Border
                {
                    Width = 46,
                    Height = 46,
                    CornerRadius = new CornerRadius(10),
                    ClipToBounds = true,
                    Margin = new Thickness(0, 0, 14, 0),
                    BorderBrush = BorderBrushCol,
                    BorderThickness = new Thickness(1)
                };
                Image iconImg = new Image
                {
                    Source = LoadBitmap(logoPath, 96),
                    Stretch = Stretch.UniformToFill
                };
                iconBorder.Child = iconImg;
                Grid.SetColumn(iconBorder, 0);
                grid.Children.Add(iconBorder);
            }

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "RU Campus Windows Theme",
                FontSize = 21,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimaryBrush
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "University of Rajshahi Campus Photography  •  v1.5.0.0",
                FontSize = 12.5,
                Foreground = TextMutedBrush,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(titleStack, 1);
            grid.Children.Add(titleStack);

            Border badge = new Border
            {
                Background = CardBrush,
                BorderBrush = BorderBrushCol,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 6, 12, 6),
                VerticalAlignment = VerticalAlignment.Center
            };
            badge.Child = new TextBlock
            {
                Text = _wallpapers.Count + " Wallpapers",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimaryBrush
            };
            Grid.SetColumn(badge, 2);
            grid.Children.Add(badge);

            return grid;
        }

        private UIElement BuildHeroPreview()
        {
            Border card = new Border
            {
                Background = CardBrush,
                BorderBrush = BorderBrushCol,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                ClipToBounds = true,
                Height = 295,
                Margin = new Thickness(0, 0, 0, 12)
            };

            Grid container = new Grid();

            _heroImage = new Image
            {
                Stretch = Stretch.UniformToFill,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            RenderOptions.SetBitmapScalingMode(_heroImage, BitmapScalingMode.HighQuality);
            container.Children.Add(_heroImage);

            LinearGradientBrush scrim = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1)
            };
            scrim.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.45));
            scrim.GradientStops.Add(new GradientStop(Color.FromArgb(205, 15, 23, 42), 1.0));
            scrim.Freeze();

            Border overlay = new Border
            {
                Background = scrim,
                VerticalAlignment = VerticalAlignment.Bottom,
                Padding = new Thickness(18, 38, 18, 14)
            };
            StackPanel caption = new StackPanel();
            _heroTitleText = new TextBlock
            {
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimaryBrush
            };
            _heroMetaText = new TextBlock
            {
                FontSize = 12,
                Foreground = Freeze(new SolidColorBrush(Color.FromRgb(203, 213, 225))),
                Margin = new Thickness(0, 2, 0, 0)
            };
            caption.Children.Add(_heroTitleText);
            caption.Children.Add(_heroMetaText);
            overlay.Child = caption;
            container.Children.Add(overlay);

            card.Child = container;
            return card;
        }

        private UIElement BuildThumbnailStrip()
        {
            UniformGrid strip = new UniformGrid
            {
                Columns = Math.Max(1, _wallpapers.Count),
                Margin = new Thickness(-4, 0, -4, 14)
            };

            foreach (WallpaperItem item in _wallpapers)
            {
                WallpaperItem captured = item;
                Border thumbBorder = new Border
                {
                    Margin = new Thickness(4, 0, 4, 0),
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(2),
                    BorderBrush = BorderBrushCol,
                    Background = CardBrush,
                    ClipToBounds = true,
                    Cursor = Cursors.Hand,
                    Height = 68,
                    ToolTip = item.Title + " (" + item.ResolutionText + ")"
                };

                Image img = new Image
                {
                    Source = item.Thumbnail,
                    Stretch = Stretch.UniformToFill
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                thumbBorder.Child = img;

                thumbBorder.MouseLeftButtonUp += delegate { SelectWallpaper(captured); };
                thumbBorder.MouseEnter += delegate
                {
                    if (_selectedWallpaper != captured)
                        thumbBorder.BorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(100, 116, 139)));
                };
                thumbBorder.MouseLeave += delegate
                {
                    if (_selectedWallpaper != captured)
                        thumbBorder.BorderBrush = BorderBrushCol;
                };

                item.CardBorder = thumbBorder;
                strip.Children.Add(thumbBorder);
            }

            return strip;
        }

        private void SelectWallpaper(WallpaperItem item)
        {
            _selectedWallpaper = item;
            try
            {
                _heroImage.Source = LoadBitmap(item.FullPath, 1280);
            }
            catch
            {
                _heroImage.Source = item.Thumbnail;
            }
            _heroTitleText.Text = item.Title;
            _heroMetaText.Text = item.ResolutionText + "  •  Selected as starting wallpaper";

            foreach (WallpaperItem wp in _wallpapers)
            {
                if (wp.CardBorder != null)
                {
                    wp.CardBorder.BorderBrush = (wp == item) ? AccentBrush : BorderBrushCol;
                }
            }
        }

        private UIElement BuildOptionsCard()
        {
            Border card = new Border
            {
                Background = CardBrush,
                BorderBrush = BorderBrushCol,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 0, 0, 14)
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel intervalPanel = new StackPanel();
            intervalPanel.Children.Add(new TextBlock
            {
                Text = "Slideshow Interval",
                FontSize = 12,
                Foreground = TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });
            _intervalCombo = new ComboBox
            {
                Height = 32,
                FontSize = 13,
                Padding = new Thickness(8, 4, 8, 4)
            };
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 1 minute", Milliseconds = 60000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 10 minutes", Milliseconds = 600000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 30 minutes", Milliseconds = 1800000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 1 hour", Milliseconds = 3600000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 6 hours", Milliseconds = 21600000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Every 1 day", Milliseconds = 86400000, IsSlideshowEnabled = true });
            _intervalCombo.Items.Add(new IntervalOption { Label = "Single wallpaper (no slideshow)", Milliseconds = 0, IsSlideshowEnabled = false });
            _intervalCombo.SelectedIndex = 2; // 30 minutes default
            intervalPanel.Children.Add(_intervalCombo);
            Grid.SetRow(intervalPanel, 0);
            Grid.SetColumn(intervalPanel, 0);
            grid.Children.Add(intervalPanel);

            StackPanel modePanel = new StackPanel();
            modePanel.Children.Add(new TextBlock
            {
                Text = "Windows Color Mode",
                FontSize = 12,
                Foreground = TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });
            _modeCombo = new ComboBox
            {
                Height = 32,
                FontSize = 13,
                Padding = new Thickness(8, 4, 8, 4)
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
                Foreground = TextPrimaryBrush,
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
                Foreground = TextPrimaryBrush,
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

        private static Button CreateStyledButton(string text, Brush background, Brush hoverBg, Brush borderBrush, double minWidth)
        {
            Button btn = new Button
            {
                Content = text,
                MinWidth = minWidth,
                Height = 40,
                Padding = new Thickness(18, 0, 18, 0),
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimaryBrush,
                Background = background,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "btnBorder";
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);

            template.VisualTree = border;
            btn.Template = template;

            btn.MouseEnter += delegate { if (btn.IsEnabled) btn.Background = hoverBg; };
            btn.MouseLeave += delegate { if (btn.IsEnabled) btn.Background = background; };

            return btn;
        }

        private UIElement BuildActionBar()
        {
            Grid grid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _applyButton = CreateStyledButton("Apply Theme", AccentBrush, AccentHoverBrush, AccentBrush, 170);
            _applyButton.Click += OnApplyThemeClick;
            Grid.SetColumn(_applyButton, 0);
            grid.Children.Add(_applyButton);

            Button settingsBtn = CreateStyledButton("Open Themes Settings", CardBrush, CardHoverBrush, BorderBrushCol, 175);
            settingsBtn.Click += OnOpenSettingsClick;
            Grid.SetColumn(settingsBtn, 2);
            grid.Children.Add(settingsBtn);

            Button exportBtn = CreateStyledButton("Export .deskthemepack", CardBrush, CardHoverBrush, BorderBrushCol, 175);
            exportBtn.Click += OnExportClick;
            Grid.SetColumn(exportBtn, 4);
            grid.Children.Add(exportBtn);

            return grid;
        }

        private UIElement BuildStatusBar()
        {
            _statusBar = new Border
            {
                Background = CardBrush,
                BorderBrush = BorderBrushCol,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 9, 12, 9)
            };
            _statusText = new TextBlock
            {
                Text = "Ready. Pick a starting wallpaper and click \"Apply Theme\" to activate it and add it to Windows Themes.",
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
                _statusText.Foreground = TextPrimaryBrush;
            }
            else if (isSuccess)
            {
                _statusBar.Background = SuccessBgBrush;
                _statusBar.BorderBrush = SuccessBorderBrush;
                _statusText.Foreground = TextPrimaryBrush;
            }
            else
            {
                _statusBar.Background = CardBrush;
                _statusBar.BorderBrush = BorderBrushCol;
                _statusText.Foreground = TextMutedBrush;
            }
        }

        private string BuildThemeIniContent(string wallpaperIniPath, IntervalOption interval, ModeOption mode, bool shuffle, bool autoColor, bool useRelativePaths)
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
                sb.AppendLine("ImagesRootPath=" + (useRelativePaths
                    ? "DesktopBackground"
                    : @"%USERPROFILE%\AppData\Local\Microsoft\Windows\Themes\" + ThemeFolderName + @"\DesktopBackground"));
            }
            return sb.ToString();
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

                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string themeInstallDir = Path.Combine(localAppData, "Microsoft", "Windows", "Themes", ThemeFolderName);
                string targetWallpapersDir = Path.Combine(themeInstallDir, "DesktopBackground");

                Directory.CreateDirectory(targetWallpapersDir);

                foreach (WallpaperItem wp in _wallpapers)
                {
                    string dest = Path.Combine(targetWallpapersDir, wp.FileName);
                    File.Copy(wp.FullPath, dest, true);
                }

                string wallpaperIniPath = @"%USERPROFILE%\AppData\Local\Microsoft\Windows\Themes\" + ThemeFolderName + @"\DesktopBackground\" + _selectedWallpaper.FileName;
                string themeContent = BuildThemeIniContent(wallpaperIniPath, interval, mode, shuffle, autoColor, false);

                string targetThemePath = Path.Combine(themeInstallDir, ThemeFileName);
                File.WriteAllText(targetThemePath, themeContent, new UnicodeEncoding(false, true));

                ProcessStartInfo psi = new ProcessStartInfo(targetThemePath)
                {
                    UseShellExecute = true
                };
                Process.Start(psi);

                SetStatus("Applied! \"" + ThemeDisplayName + "\" is now active and saved under Settings > Personalization > Themes.", false, true);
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

        private void OnExportClick(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog
            {
                Title = "Export RU Campus Theme Pack",
                Filter = "Windows Desktop Theme Pack (*.deskthemepack)|*.deskthemepack",
                FileName = "RU_Campus.deskthemepack",
                DefaultExt = ".deskthemepack"
            };
            if (dlg.ShowDialog(this) != true) return;

            string tempDir = Path.Combine(Path.GetTempPath(), "RUCampusThemeExport_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tempDir);
                IntervalOption interval = (IntervalOption)_intervalCombo.SelectedItem;
                ModeOption mode = (ModeOption)_modeCombo.SelectedItem;
                bool shuffle = _shuffleCheck.IsChecked == true;
                bool autoColor = _autoColorCheck.IsChecked == true;

                string startFile = _selectedWallpaper != null ? _selectedWallpaper.FileName : _wallpapers[0].FileName;
                string themeContent = BuildThemeIniContent(@"DesktopBackground\" + startFile, interval, mode, shuffle, autoColor, true);
                string tempThemePath = Path.Combine(tempDir, ThemeFileName);
                File.WriteAllText(tempThemePath, themeContent, new UnicodeEncoding(false, true));

                string outDir = Path.GetDirectoryName(dlg.FileName);
                string outName = Path.GetFileName(dlg.FileName);
                string ddfPath = Path.Combine(tempDir, "theme.ddf");

                StringBuilder ddf = new StringBuilder();
                ddf.AppendLine(".OPTION EXPLICIT");
                ddf.AppendLine(".Set Cabinet=on");
                ddf.AppendLine(".Set Compress=on");
                ddf.AppendLine(".Set CompressionType=LZX");
                ddf.AppendLine(".Set CompressionMemory=21");
                ddf.AppendLine(".Set CabinetNameTemplate=" + outName);
                ddf.AppendLine(".Set DiskDirectory1=\"" + outDir + "\"");
                ddf.AppendLine(".Set MaxDiskSize=0");
                ddf.AppendLine(".Set UniqueFiles=OFF");
                ddf.AppendLine(".Set InfFileName=NUL");
                ddf.AppendLine(".Set RptFileName=NUL");
                ddf.AppendLine(".Set DestinationDir=");
                ddf.AppendLine("\"" + tempThemePath + "\" \"" + ThemeFileName + "\"");
                ddf.AppendLine(".Set DestinationDir=DesktopBackground");
                foreach (WallpaperItem wp in _wallpapers)
                {
                    ddf.AppendLine("\"" + wp.FullPath + "\" \"" + wp.FileName + "\"");
                }
                File.WriteAllText(ddfPath, ddf.ToString(), Encoding.Default);

                ProcessStartInfo psi = new ProcessStartInfo("makecab.exe", "/F \"" + ddfPath + "\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process proc = Process.Start(psi))
                {
                    proc.WaitForExit();
                    if (proc.ExitCode != 0)
                    {
                        throw new InvalidOperationException("makecab.exe exited with code " + proc.ExitCode);
                    }
                }

                SetStatus("Exported theme pack to: " + dlg.FileName, false, true);
            }
            catch (Exception ex)
            {
                SetStatus("Export failed: " + ex.Message, true);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        [STAThread]
        public static void Main()
        {
            Application app = new Application();
            app.Run(new MainWindow());
        }
    }
}
