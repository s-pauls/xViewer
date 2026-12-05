using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;

namespace ImagePresenter
{
    /// <summary>
    /// Растеризует SVG в BitmapSource: WPF не умеет показывать SVG напрямую,
    /// а остальное приложение работает с растровыми кадрами.
    /// </summary>
    public static class SvgRenderer
    {
        // SVG — вектор без собственного разрешения, поэтому растеризуем
        // с запасом под полноэкранный показ и зум.
        private const double TargetLongestSide = 2560;

        public static BitmapSource? Render(string filePath)
        {
            var settings = new WpfDrawingSettings
            {
                IncludeRuntime = false,
                // Отрисовка геометрией вместо шрифтов — текст не зависит от шрифтов в системе.
                TextAsGeometry = true,
            };

            var reader = new FileSvgReader(settings);
            DrawingGroup? drawing = reader.Read(filePath);
            if (drawing == null)
                return null;

            Rect bounds = drawing.Bounds;
            if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
                return null;

            double scale = TargetLongestSide / Math.Max(bounds.Width, bounds.Height);
            int width = Math.Max(1, (int)Math.Round(bounds.Width * scale));
            int height = Math.Max(1, (int)Math.Round(bounds.Height * scale));

            var visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                // DrawingImage сам вписывает рисунок в целевой прямоугольник,
                // поэтому смещение bounds учитывать отдельно не нужно.
                context.DrawImage(new DrawingImage(drawing), new Rect(0, 0, width, height));
            }

            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }
    }
}
