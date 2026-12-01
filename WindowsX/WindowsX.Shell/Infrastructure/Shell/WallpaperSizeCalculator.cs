using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using WindowsX.Shell.Infrastructure.Media;

namespace WindowsX.Shell.Infrastructure.Shell
{
    public class WallpaperSizeCalculator
    {
        /// <summary>
        /// 将屏幕坐标转换为原图坐标
        /// </summary>
        public static Point GetActualPointFromScreenPoint(Size imageSize,Point screenPoint,Size screenSize,WallpaperMode wallpaperMode)
        {
            double scale, offsetX, offsetY;
            Point imagePoint = new Point(-1, -1);

            switch (wallpaperMode)
            {
                case WallpaperMode.Fill:
                case WallpaperMode.Span:
                    {
                        scale = Math.Max((double)screenSize.Width / imageSize.Width,
                                         (double)screenSize.Height / imageSize.Height);
                        double scaledW = imageSize.Width * scale;
                        double scaledH = imageSize.Height * scale;
                        offsetX = (screenSize.Width - scaledW) / 2.0;
                        offsetY = (screenSize.Height - scaledH) / 2.0;
                        MapWithScaleAndOffset(screenPoint, imageSize,scale, offsetX, offsetY, out imagePoint);
                        break;
                    }
                case WallpaperMode.Fit:
                    {
                        scale = Math.Min((double)screenSize.Width / imageSize.Width,
                                         (double)screenSize.Height / imageSize.Height);
                        double scaledW = imageSize.Width * scale;
                        double scaledH = imageSize.Height * scale;
                        offsetX = (screenSize.Width - scaledW) / 2.0;
                        offsetY = (screenSize.Height - scaledH) / 2.0;
                        MapWithScaleAndOffset(screenPoint, imageSize,scale, offsetX, offsetY, out imagePoint);
                        break;
                    }
                case WallpaperMode.Stretch:
                    {
                        double scaleX = (double)screenSize.Width / imageSize.Width;
                        double scaleY = (double)screenSize.Height / imageSize.Height;
                        double imgX = screenPoint.X / scaleX;
                        double imgY = screenPoint.Y / scaleY;
                        if (imgX < 0 || imgX >= imageSize.Width || imgY < 0 || imgY >= imageSize.Height)
                            break;
                        imagePoint = new Point((int)Math.Round(imgX), (int)Math.Round(imgY));
                        break;
                    }
                case WallpaperMode.Tile:
                    {
                        var imgX = screenPoint.X % imageSize.Width;
                        var imgY = screenPoint.Y % imageSize.Height;
                        if (imgX < 0)
                        {
                            imgX += imageSize.Width;
                        }

                        if (imgY < 0)
                        {
                            imgY += imageSize.Height;
                        }
                        imagePoint = new Point(imgX, imgY);
                        break;
                    }
                case WallpaperMode.Center:
                    {
                        offsetX = (screenSize.Width - imageSize.Width) / 2.0;
                        offsetY = (screenSize.Height - imageSize.Height) / 2.0;
                        double imgX = screenPoint.X - offsetX;
                        double imgY = screenPoint.Y - offsetY;
                        if (imgX < 0 || imgX >= imageSize.Width || imgY < 0 || imgY >= imageSize.Height)
                            break;
                        imagePoint = new Point((int)Math.Round(imgX), (int)Math.Round(imgY));
                        break;
                    }
                default:
                    break;
            }

            return imagePoint;
        }

        private static bool MapWithScaleAndOffset(Point screenPoint, Size imageSize, double scale, double offsetX, double offsetY, out Point imagePoint)
        {
            double imgX = (screenPoint.X - offsetX) / scale;
            double imgY = (screenPoint.Y - offsetY) / scale;
            if (imgX < 0 || imgX >= imageSize.Width || imgY < 0 || imgY >= imageSize.Height)
            {
                return false;
            }
            imagePoint = new Point((int)Math.Round(imgX), (int)Math.Round(imgY));
            return true;
        }

        /// <summary>
        /// 将图片坐标转换为缩放后的屏幕坐标
        /// </summary>
        /// <param name="imagePoint"></param>
        /// <param name="screenPoint"></param>
        /// <returns></returns>
        public static Point GetScreenPointFromImageWith(Size imageSize,Point imagePoint,Size screenSize,WallpaperMode wallpaperMode)
        {
            var screenPoint = new Point(-1,-1);
            double scale, offsetX, offsetY;

            switch (wallpaperMode)
            {
                case WallpaperMode.Fill:
                case WallpaperMode.Span:
                    {
                        scale = Math.Max((double)screenSize.Width / imageSize.Width,
                                         (double)screenSize.Height / imageSize.Height);
                        double scaledW = imageSize.Width * scale;
                        double scaledH = imageSize.Height * scale;
                        offsetX = (screenSize.Width - scaledW) / 2.0;
                        offsetY = (screenSize.Height - scaledH) / 2.0;
                        MapImageToScreenWithScale(imagePoint, screenSize,scale, offsetX, offsetY, out screenPoint);
                        break;
                    }
                case WallpaperMode.Fit:
                    {
                        scale = Math.Min((double)screenSize.Width / imageSize.Width,
                                         (double)screenSize.Height / imageSize.Height);
                        double scaledW = imageSize.Width * scale;
                        double scaledH = imageSize.Height * scale;
                        offsetX = (screenSize.Width - scaledW) / 2.0;
                        offsetY = (screenSize.Height - scaledH) / 2.0;
                        MapImageToScreenWithScale(imagePoint, screenSize,scale, offsetX, offsetY, out screenPoint);
                        break;
                    }
                case WallpaperMode.Stretch:
                    {
                        double scaleX = (double)screenSize.Width / imageSize.Width;
                        double scaleY = (double)screenSize.Height / imageSize.Height;
                        double sx = imagePoint.X * scaleX;
                        double sy = imagePoint.Y * scaleY;
                        screenPoint = new Point((int)Math.Round(sx), (int)Math.Round(sy));
                        break;
                    }
                case WallpaperMode.Tile:
                    {
                        var sx = imagePoint.X % imageSize.Width;
                        var sy = imagePoint.Y % imageSize.Height;
                        if (sx < 0)
                        {
                            sx += imageSize.Width;
                        }
                        if (sy < 0)
                        {
                            sy += imageSize.Height;
                        }
                        screenPoint = new Point(sx, sy);
                        break;
                    }
                case WallpaperMode.Center:
                    {
                        offsetX = (screenSize.Width - imageSize.Width) / 2.0;
                        offsetY = (screenSize.Height - imageSize.Height) / 2.0;
                        double sx = imagePoint.X + offsetX;
                        double sy = imagePoint.Y + offsetY;
                        screenPoint = new Point((int)Math.Round(sx), (int)Math.Round(sy));
                        break;
                    }

                default:
                    break;
            }

            return screenPoint;
        }

        private static bool MapImageToScreenWithScale(Point imagePoint, Size screenSize, double scale, double offsetX, double offsetY, out Point screenPoint)
        {
            double sx = imagePoint.X * scale + offsetX;
            double sy = imagePoint.Y * scale + offsetY;
            if (sx < 0 || sx >= screenSize.Width || sy < 0 || sy >= screenSize.Height)
            {
                return false;
            }
            screenPoint = new Point((int)Math.Round(sx), (int)Math.Round(sy));
            return true;
        }
    }
}
