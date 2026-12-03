using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace WpfApp4
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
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

        public MainWindow()
        {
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
                PreviousImage.Source = _images[periodIndex];
                CurrentImage.Source = _images[nextPeriodIndex];
                PeriodText.Text = Periods[periodIndex].Name;
                _currentPeriod = periodIndex;
            }

            // 开灯和午夜关灯均直接切换，在切换时刻之前保持当前图片。
            if (!Periods[periodIndex].FadeToNext)
            {
                CurrentImage.Opacity = 0;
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
            CurrentImage.Opacity = progress * progress * (3 - 2 * progress);
        }

        private void Window_Closed(object? sender, EventArgs e)
        {
            _timer.Stop();
            _timer.Tick -= Timer_Tick;
        }
    }
}