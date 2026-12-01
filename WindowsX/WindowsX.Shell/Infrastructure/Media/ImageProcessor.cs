using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace WindowsX.Shell.Infrastructure.Media
{
    public class ImageProcessor
    {
        public static Size GetImageSizeWithoutFullDecode(string filePath)
        {
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var decoder = BitmapDecoder.Create(
                    stream,
                    BitmapCreateOptions.DelayCreation,
                    BitmapCacheOption.OnDemand);

                var frame = decoder.Frames[0];
                return new Size(frame.PixelWidth, frame.PixelHeight);
            }
        }
    }
}
