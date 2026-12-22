using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using WindowsX.LivingRoomTVDemo.Model;

namespace WindowsX.LivingRoomTVDemo.Services
{
    internal sealed class WeatherService
    {
        private const string WeatherServiceUrl = "https://ipwho.is/";

        private static readonly HttpClient SharedClient = new()
        {
            Timeout = TimeSpan.FromSeconds(20)
        };
        private readonly HttpClient _client;

        public WeatherService() : this(SharedClient)
        {
        }

        internal WeatherService(HttpClient client)
        {
            _client = client;
        }

        public async Task<WeatherReport> GetCurrentAsync(CancellationToken cancellationToken)
        {
            var location = await _client.GetFromJsonAsync<LocationResponse>(WeatherServiceUrl, cancellationToken).ConfigureAwait(false);

            if (location?.Success != true)
            {
                throw new InvalidDataException("IP 定位失败，请稍后重试。");
            }

            if (location.Latitude is not double latitude || location.Longitude is not double longitude
                || !double.IsFinite(latitude) || !double.IsFinite(longitude)
                || latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180)
            {
                throw new InvalidDataException("IP 定位接口返回了无效的经纬度。");
            }

            string url = "https://api.open-meteo.com/v1/forecast?latitude="
                + latitude.ToString(CultureInfo.InvariantCulture)
                + "&longitude=" + longitude.ToString(CultureInfo.InvariantCulture)
                + "&current=temperature_2m,weather_code&timezone=auto&forecast_days=1";
            var response = await _client.GetFromJsonAsync<ForecastResponse>(url, cancellationToken)
                .ConfigureAwait(false);
            if (response?.Current?.Code is not int code
                || response.Current.Temperature is not double temperature || !double.IsFinite(temperature))
            {
                throw new InvalidDataException("天气接口未返回有效的当前天气。");
            }

            var condition = GetCondition(code);
            string name = string.Join(" · ", new[] { location.City, location.Region, location.Country }
                .Where(value => !string.IsNullOrWhiteSpace(value)).Distinct());
            return new WeatherReport(string.IsNullOrWhiteSpace(name) ? "IP 定位位置" : name,
                condition.Kind, condition.Description, temperature);
        }

        internal static (WeatherKind Kind, string Description) GetCondition(int code)
        {
            return code switch
            {
                0 => (WeatherKind.Sunny, "晴"),
                1 => (WeatherKind.Sunny, "少云"),
                2 => (WeatherKind.Cloudy, "多云"),
                3 => (WeatherKind.Cloudy, "阴天"),
                45 or 48 => (WeatherKind.Cloudy, "雾"),
                51 or 53 or 55 => (WeatherKind.Rainy, "毛毛雨"),
                56 or 57 => (WeatherKind.Rainy, "冻毛毛雨"),
                61 or 63 or 65 => (WeatherKind.Rainy, "雨"),
                66 or 67 => (WeatherKind.Rainy, "冻雨"),
                71 or 73 or 75 or 77 => (WeatherKind.Rainy, "雪（使用雨天场景）"),
                80 or 81 or 82 => (WeatherKind.Rainy, "阵雨"),
                85 or 86 => (WeatherKind.Rainy, "阵雪（使用雨天场景）"),
                95 => (WeatherKind.Rainy, "雷雨"),
                96 or 99 => (WeatherKind.Rainy, "雷雨伴冰雹"),
                _ => throw new InvalidDataException($"无法识别天气代码 {code}，保留当前场景。")
            };
        }
    }
}
