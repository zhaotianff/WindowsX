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
using WindowsX.Shell.Windows;

namespace WindowsX.ShellTests;

[TestClass]
public class ImageProcessorTests
{
    [TestMethod]
    public void TestMethod1()
    {
        var imagePath = @"C:\Users\xi\Desktop\TV.jpg";
        var imageSize = ImageProcessor.GetImageSizeWithoutFullDecode(imagePath);
        Assert.IsTrue(imageSize.Width != 0 && imageSize.Height != 0);
    }
}
