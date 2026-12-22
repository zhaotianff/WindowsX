using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace WindowsX.LivingRoomTVDemo.Model
{
    internal class ForecastResponse
    {
        public ForecastResponse() { }

        [JsonPropertyName("current")]
        public CurrentWeather? Current { get; set; }
    }
}
