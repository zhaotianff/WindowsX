using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WindowsX.LivingRoomTVDemo.Services;
using WindowsX.LivingRoomTVDemo.Model;

namespace WindowsX.LivingRoomTVDemo
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private const double WeatherTransitionSeconds = 2;

        private static readonly (TimeSpan StartTime, string Name, string FileName, bool FadeToNext)[] Periods =
        [
            (new(0, 0, 0), "凌晨", "8_凌晨.jpg", true),
            (new(6, 0, 0), "清晨", "8_凌晨.jpg", true),
            (new(7, 0, 0), "早上", "1_早上.jpg", true),
            (new(9, 0, 0), "上午", "2_上午.jpg", true),
            (new(11, 0, 0), "中午", "3_中午.jpg", true),
            (new(14, 0, 0), "下午", "4_下午.jpg", true),
            (new(17, 0, 0), "傍晚", "5_傍晚.jpg", true),
            (new(19, 0, 0), "晚上 · 未开灯", "6_晚上_不开灯.jpg", false),
            (new(19, 0, 10), "晚上 · 已开灯", "7_晚上_开灯.jpg", false)
        ];

        private BitmapImage[] _images = new BitmapImage[Periods.Length];
        private BitmapImage[]? _transitionImages;
        private readonly WeatherService _weatherService = new();
        private readonly CancellationTokenSource _closing = new();
        private WeatherKind _weatherKind = WeatherKind.Sunny;
        private bool _weatherRequested;
        private bool _isClosed;
        private readonly DispatcherTimer _timer = new()
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        private int _currentPeriod = -1;
        private readonly WindowSpanController _spanController;
        private WallpaperFit _fit = WallpaperFit.Fit;
        private WallpaperFit _fitBeforeSpan = WallpaperFit.Fit;

        public MainWindow()
        {
            _spanController = new WindowSpanController(this);
            InitializeComponent();
            _timer.Tick += Timer_Tick;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (_timer.IsEnabled || _isClosed)
            {
                return;
            }

            try
            {
                _images = LoadImages(_weatherKind, _closing.Token);
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException)
            {
                MessageBox.Show(this, $"无法加载内嵌场景图片，请检查图片资源是否正确编译到程序中。\n{ex.Message}",
                    "图片加载失败", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            UpdateScene();
            _timer.Start();
            await LoadStartupWeatherAsync();
        }

        private static BitmapImage[] LoadImages(WeatherKind kind, CancellationToken cancellationToken)
        {
            string folder = kind.ToString().ToLowerInvariant();
            var images = new BitmapImage[Periods.Length];
            var loaded = new Dictionary<string, BitmapImage>();
            for (int i = 0; i < Periods.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string fileName = Periods[i].FileName;

                if (!loaded.TryGetValue(fileName, out BitmapImage? image))
                {
                    image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.UriSource = new Uri(
                        $"pack://application:,,,/imgs/{folder}/{Uri.EscapeDataString(fileName)}", UriKind.Absolute);
                    image.EndInit();
                    image.Freeze();
                    loaded.Add(fileName, image);
                }

                images[i] = image;
            }

            return images;
        }

        private async Task LoadStartupWeatherAsync()
        {
            if (_weatherRequested || _isClosed)
            {
                return;
            }

            _weatherRequested = true;
            WeatherStatusText.Text = "正在定位并获取天气…";
            WeatherStatusText.ToolTip = null;
            CancellationToken cancellationToken = _closing.Token;
            try
            {
                WeatherReport report = await _weatherService.GetCurrentAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                if (report.Kind != _weatherKind)
                {
                    BitmapImage[] images = await Task.Run(() => LoadImages(report.Kind, cancellationToken), cancellationToken);
                    cancellationToken.ThrowIfCancellationRequested();
                    _images = images;
                    _weatherKind = report.Kind;
                    _currentPeriod = -1;
                    UpdateScene();
                    SwitchWeatherImages(images, report.Kind);
                }

                LocationText.Text = report.Location;
                WeatherText.Text = $"{report.Description} · {report.Temperature:0.#} °C";
                WeatherStatusText.Text = $"获取于 {DateTime.Now:HH:mm} · 仅启动时获取";
            }
            catch (OperationCanceledException) when (_isClosed)
            {
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException
                or IOException or JsonException or NotSupportedException or FileFormatException)
            {
                if (!_isClosed)
                {
                    LocationText.Text = "暂未获取位置及天气";
                    string reason = ex is OperationCanceledException ? "请求超时" : "获取失败";
                    WeatherStatusText.Text = $"{reason}，使用晴天场景；重启软件可重新获取";
                    WeatherStatusText.ToolTip = ex.Message;
                }
            }
        }

        private void SwitchWeatherImages(BitmapImage[] images, WeatherKind kind)
        {
            FinishWeatherTransition();
            _transitionImages = _images;
            _images = images;
            _weatherKind = kind;
            _currentPeriod = -1;
            WeatherTransitionLayer.Visibility = Visibility.Visible;
            SceneLayer.Opacity = 0;
            UpdateScene();

            var animation = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(WeatherTransitionSeconds))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            animation.Completed += WeatherTransition_Completed;
            SceneLayer.BeginAnimation(OpacityProperty, animation);
        }

        private void WeatherTransition_Completed(object? sender, EventArgs e)
        {
            FinishWeatherTransition();
        }

        private void FinishWeatherTransition()
        {
            SceneLayer.Opacity = 1;
            SceneLayer.BeginAnimation(OpacityProperty, null);
            WeatherTransitionLayer.Visibility = Visibility.Collapsed;
            WeatherPreviousImage.ImageSource = null;
            WeatherCurrentImage.ImageSource = null;
            _transitionImages = null;
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            UpdateScene();
        }

        private void UpdateScene()
        {
            DateTime now = DateTime.Now;
            TimeSpan time = now.TimeOfDay;
            TimeText.Text = now.ToString("HH':'mm");

            int periodIndex = Periods.Length - 1;
            for (int i = Periods.Length - 1; i >= 0; i--)
            {
                if (time >= Periods[i].StartTime)
                {
                    periodIndex = i;
                    break;
                }
            }

            int nextPeriodIndex = (periodIndex + 1) % Periods.Length;
            if (periodIndex != _currentPeriod)
            {
                PreviousImage.ImageSource = _images[periodIndex];
                CurrentImage.ImageSource = _images[nextPeriodIndex];
                if (_transitionImages != null)
                {
                    WeatherPreviousImage.ImageSource = _transitionImages[periodIndex];
                    WeatherCurrentImage.ImageSource = _transitionImages[nextPeriodIndex];
                }

                PeriodText.Text = Periods[periodIndex].Name;
                _currentPeriod = periodIndex;
                ApplyFit();
            }

            // 开灯和午夜关灯均直接切换，在切换时刻之前保持当前图片。
            if (!Periods[periodIndex].FadeToNext)
            {
                CurrentLayer.Opacity = 0;
                WeatherCurrentLayer.Opacity = 0;
                return;
            }

            TimeSpan startTime = Periods[periodIndex].StartTime;
            TimeSpan endTime = Periods[nextPeriodIndex].StartTime;
            if (endTime <= startTime)
            {
                endTime += TimeSpan.FromDays(1);
            }

            TimeSpan adjustedTime = time < startTime ? time + TimeSpan.FromDays(1) : time;
            double progress = Math.Clamp((adjustedTime - startTime).TotalSeconds
                / (endTime - startTime).TotalSeconds, 0, 1);

            // 底层保持不透明，上层持续混合；缓入缓出让时段交界处也保持平滑。
            CurrentLayer.Opacity = progress * progress * (3 - 2 * progress);
            WeatherCurrentLayer.Opacity = CurrentLayer.Opacity;
        }

        private void FitComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || FitComboBox.SelectedIndex < 0)
            {
                return;
            }

            WallpaperFit previousFit = _fit;
            _fit = (WallpaperFit)FitComboBox.SelectedIndex;
            try
            {
                if (_fit == WallpaperFit.Span)
                {
                    if (!_spanController.IsActive)
                    {
                        _fitBeforeSpan = previousFit;
                        _spanController.Enter();
                    }
                }
                else
                {
                    _spanController.Exit();
                }
            }
            catch (Win32Exception ex)
            {
                _fit = previousFit;
                FitComboBox.SelectedIndex = (int)previousFit;
                MessageBox.Show(this, $"无法进入跨区模式。\n{ex.Message}",
                    "跨区失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            ApplyFit();
        }

        private void ApplyFit()
        {
            if (!IsLoaded)
            {
                return;
            }

            ConfigureBrush(PreviousImage);
            ConfigureBrush(CurrentImage);
            ConfigureBrush(WeatherPreviousImage);
            ConfigureBrush(WeatherCurrentImage);

            if (_spanController.IsActive)
            {
                Rect bounds = _spanController.GetPrimaryScreenBounds();
                OverlayHost.HorizontalAlignment = HorizontalAlignment.Left;
                OverlayHost.VerticalAlignment = VerticalAlignment.Top;
                OverlayHost.Margin = new Thickness(bounds.Left, bounds.Top, 0, 0);
                OverlayHost.Width = bounds.Width;
                OverlayHost.Height = bounds.Height;
            }
            else
            {
                OverlayHost.Width = double.NaN;
                OverlayHost.Height = double.NaN;
                OverlayHost.Margin = new Thickness(0);
                OverlayHost.HorizontalAlignment = HorizontalAlignment.Stretch;
                OverlayHost.VerticalAlignment = VerticalAlignment.Stretch;
            }
        }

        private void ConfigureBrush(ImageBrush brush)
        {
            if (brush.ImageSource is not BitmapSource image)
            {
                return;
            }

            brush.TileMode = TileMode.None;
            brush.ViewportUnits = BrushMappingMode.RelativeToBoundingBox;
            brush.Viewport = new Rect(0, 0, 1, 1);
            brush.Stretch = _fit switch
            {
                WallpaperFit.Fill or WallpaperFit.Span => Stretch.UniformToFill,
                WallpaperFit.Fit => Stretch.Uniform,
                _ => Stretch.Fill
            };

            if (_fit is WallpaperFit.Tile or WallpaperFit.Center)
            {
                DpiScale dpi = VisualTreeHelper.GetDpi(SceneRoot);
                double width = image.PixelWidth / dpi.DpiScaleX;
                double height = image.PixelHeight / dpi.DpiScaleY;
                brush.ViewportUnits = BrushMappingMode.Absolute;
                brush.Viewport = _fit == WallpaperFit.Tile
                    ? new Rect(0, 0, width, height)
                    : new Rect((SceneRoot.ActualWidth - width) / 2,
                        (SceneRoot.ActualHeight - height) / 2, width, height);
                brush.TileMode = _fit == WallpaperFit.Tile ? TileMode.Tile : TileMode.None;
            }
        }

        private void SceneRoot_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyFit();
        }

        private void Window_DpiChanged(object sender, DpiChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(ApplyFit));
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _spanController.IsActive)
            {
                FitComboBox.IsDropDownOpen = false;
                FitComboBox.SelectedIndex = (int)_fitBeforeSpan;
                e.Handled = true;
            }
        }

        private void Window_Closed(object? sender, EventArgs e)
        {
            _isClosed = true;
            _timer.Stop();
            _timer.Tick -= Timer_Tick;
            FinishWeatherTransition();
            _closing.Cancel();
            _closing.Dispose();
        }
    }
}