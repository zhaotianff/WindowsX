using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace WpfApp4
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private enum WallpaperFit
        {
            Fill,
            Fit,
            Stretch,
            Tile,
            Center,
            Span
        }

        private static readonly (TimeSpan StartTime, string Name, string FileName, bool FadeToNext)[] Periods =
        [
            (new(0, 0, 0), "凌晨", "8_晴天凌晨.jpg", true),
            (new(6, 0, 0), "清晨", "8_晴天凌晨.jpg", true),
            (new(7, 0, 0), "早上", "1_晴天早上.jpg", true),
            (new(9, 0, 0), "上午", "2_晴天上午.jpg", true),
            (new(11, 0, 0), "中午", "3_晴天中午.jpg", true),
            (new(14, 0, 0), "下午", "4_晴天下午.jpg", true),
            (new(17, 0, 0), "傍晚", "5_晴天傍晚.jpg", true),
            (new(19, 0, 0), "晚上 · 未开灯", "6_晴天晚上_不开灯.jpg", false),
            (new(19, 0, 10), "晚上 · 已开灯", "7_晴天晚上_开灯.jpg", false)
        ];

        private readonly BitmapImage[] _images = new BitmapImage[Periods.Length];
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

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (_timer.IsEnabled)
            {
                return;
            }

            try
            {
                for (int i = 0; i < Periods.Length; i++)
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.UriSource = new Uri(
                        $"pack://application:,,,/{Uri.EscapeDataString(Periods[i].FileName)}", UriKind.Absolute);
                    image.EndInit();
                    image.Freeze();
                    _images[i] = image;
                }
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
                PeriodText.Text = Periods[periodIndex].Name;
                _currentPeriod = periodIndex;
                ApplyFit();
            }

            // 开灯和午夜关灯均直接切换，在切换时刻之前保持当前图片。
            if (!Periods[periodIndex].FadeToNext)
            {
                CurrentLayer.Opacity = 0;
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
            _timer.Stop();
            _timer.Tick -= Timer_Tick;
        }
    }
}