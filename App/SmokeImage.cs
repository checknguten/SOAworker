using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SOAworker
{
    internal static class SmokeImage
    {
        // Only called by the isolated smoke profile. Never capture the desktop.
        public static void Save(Window window, string name)
        {
            var directory = Environment.GetEnvironmentVariable("SMOKE_IMAGE_DIR");
            if (string.IsNullOrWhiteSpace(directory)) return;
            window.UpdateLayout();
            var view = (FrameworkElement)window.Content;
            int width = (int)Math.Ceiling(view.ActualWidth);
            int height = (int)Math.Ceiling(view.ActualHeight);
            if (width < 600 || height < 300) throw new InvalidOperationException("Window content did not lay out");
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(view);
            var pixels = new int[width * height];
            bitmap.CopyPixels(pixels, width * 4, 0);
            int different = 0;
            foreach (var pixel in pixels) if (pixel != pixels[0]) different++;
            if (different < pixels.Length / 100) throw new InvalidOperationException("Window appears blank");
            Directory.CreateDirectory(directory);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file = File.Create(Path.Combine(directory, name + ".png"))) encoder.Save(file);
        }
    }
}
