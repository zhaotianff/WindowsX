using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace WindowsX.LivingRoomTVDemo.Model
{
    internal class CurrentWeather
    {
        public CurrentWeather() { }

        [JsonPropertyName("weather_code")]
        public int? Code { get; set; }

        [JsonPropertyName("temperature_2m")]
        public double? Temperature { get; set; }
    }
}
