using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WindowsX.LivingRoomTVDemo.Model
{
    internal sealed record WeatherReport(string Location, WeatherKind Kind, string Description, double Temperature);
}
