using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WindowsX.Config.Helper;
using WindowsX.Config.Model;
using WindowsX.Shell.Infrastructure.Media;
using WindowsX.Shell.Infrastructure.MouseEffect;
using WindowsX.Shell.Infrastructure.Shell;
using WindowsX.Shell.Windows;

namespace WindowsX.ShellTests;

[TestClass]
public class WallpaperSizeCalculatorTests
{
    [TestMethod]
    public void TestMethod1()
    {
        var imagePath = @"C:\Users\xi\Desktop\TV.jpg";
        var imageSize = ImageProcessor.GetImageSizeWithoutFullDecode(imagePath);
        Assert.IsTrue(imageSize.Width > 0 && imageSize.Height > 0);
        var screenSize = new Size(SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
        var imagePoint = new Point(1124, 616);
        var point1 = WallpaperSizeCalculator.GetScreenPointFromImageWith(imageSize, imagePoint, screenSize, WallpaperMode.Fill);
        Assert.IsTrue(point1.X >= 758 && point1.Y >= 415);
        var point2 = WallpaperSizeCalculator.GetScreenPointFromImageWith(imageSize, imagePoint, screenSize, WallpaperMode.Fit);
        Assert.IsTrue(point2.X >= 758 && point2.Y >= 415);
        var point3 = WallpaperSizeCalculator.GetScreenPointFromImageWith(imageSize, imagePoint, screenSize, WallpaperMode.Stretch);
        Assert.IsTrue(point3.X >= 758 && point3.Y >= 415);
        var point4 = WallpaperSizeCalculator.GetScreenPointFromImageWith(imageSize, imagePoint, screenSize, WallpaperMode.Tile);
        Assert.IsTrue(Math.Abs(point4.X- 1125) <=5 && Math.Abs(point4.Y - 617) <= 5);
        var point5 = WallpaperSizeCalculator.GetScreenPointFromImageWith(imageSize, imagePoint, screenSize, WallpaperMode.Center);
        Assert.IsTrue(point5.X >= 659 && point1.Y >= 356);
    }
}
