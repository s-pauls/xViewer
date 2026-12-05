using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ImagePresenter
{
    /// <summary>Готовый к показу кадр анимации и время его отображения.</summary>
    public sealed class GifFrame
    {
        public GifFrame(BitmapSource image, TimeSpan delay)
        {
            Image = image;
            Delay = delay;
        }

        public BitmapSource Image { get; }
        public TimeSpan Delay { get; }
    }

    /// <summary>
    /// Разобранная анимация GIF. Кадры в GIF хранятся как частичные обновления
    /// поверх предыдущего, поэтому здесь они собираются в полноразмерные картинки.
    /// </summary>
    public sealed class AnimatedGif
    {
        // GIF-овские "disposal method" из блока Graphic Control Extension.
        private const int DisposalRestoreToBackground = 2;
        private const int DisposalRestoreToPrevious = 3;

        // Кадры разворачиваются в память целиком, поэтому ограничиваем аппетит.
        private const int MaxFrames = 600;
        private const long MaxPixelBytes = 256L * 1024 * 1024;

        // GIF с нулевой (или почти нулевой) задержкой принято показывать как 100 мс.
        private static readonly TimeSpan MinDelay = TimeSpan.FromMilliseconds(20);
        private static readonly TimeSpan DefaultDelay = TimeSpan.FromMilliseconds(100);

        private AnimatedGif(List<GifFrame> frames, int repeatCount)
        {
            Frames = frames;
            RepeatCount = repeatCount;
        }

        public IReadOnlyList<GifFrame> Frames { get; }

        /// <summary>Сколько раз проигрывать. 0 — бесконечно.</summary>
        public int RepeatCount { get; }

        /// <summary>
        /// Загружает анимацию из файла. Возвращает null, если это не анимация
        /// (один кадр), она слишком велика или файл не разобрался — в этих
        /// случаях вызывающий код показывает GIF как обычную картинку.
        /// </summary>
        public static AnimatedGif? Load(string filePath)
        {
            try
            {
                using var stream = File.OpenRead(filePath);
                var decoder = BitmapDecoder.Create(
                    stream,
                    BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad);

                if (decoder.Frames.Count < 2)
                    return null;

                if (decoder.Frames.Count > MaxFrames)
                    return null;

                var containerMetadata = decoder.Metadata as BitmapMetadata;
                if (!TryGetCanvasSize(decoder, containerMetadata, out int canvasWidth, out int canvasHeight))
                    return null;

                long requiredBytes = (long)canvasWidth * canvasHeight * 4 * decoder.Frames.Count;
                if (requiredBytes > MaxPixelBytes)
                    return null;

                var frames = Composite(decoder, canvasWidth, canvasHeight);
                if (frames.Count < 2)
                    return null;

                return new AnimatedGif(frames, ReadRepeatCount(containerMetadata));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Could not decode animated GIF {filePath}: {ex.Message}");
                return null;
            }
        }

        /// <summary>Накладывает частичные кадры друг на друга, соблюдая disposal method.</summary>
        private static List<GifFrame> Composite(BitmapDecoder decoder, int canvasWidth, int canvasHeight)
        {
            int canvasStride = canvasWidth * 4;
            var canvas = new byte[canvasStride * canvasHeight];
            byte[]? previousCanvas = null;

            var frames = new List<GifFrame>(decoder.Frames.Count);

            foreach (BitmapFrame frame in decoder.Frames)
            {
                var metadata = frame.Metadata as BitmapMetadata;
                int left = Query<ushort>(metadata, "/imgdesc/Left") ?? 0;
                int top = Query<ushort>(metadata, "/imgdesc/Top") ?? 0;
                int disposal = Query<byte>(metadata, "/grctlext/Disposal") ?? 0;

                if (disposal == DisposalRestoreToPrevious)
                    previousCanvas = (byte[])canvas.Clone();

                var pixels = ToBgra32(frame, out int frameWidth, out int frameHeight);
                Blend(canvas, canvasWidth, canvasHeight, pixels, frameWidth, frameHeight, left, top);

                var image = BitmapSource.Create(
                    canvasWidth, canvasHeight, 96, 96,
                    PixelFormats.Bgra32, null,
                    (byte[])canvas.Clone(), canvasStride);
                image.Freeze();

                frames.Add(new GifFrame(image, ReadDelay(metadata)));

                switch (disposal)
                {
                    case DisposalRestoreToBackground:
                        Clear(canvas, canvasWidth, canvasHeight, left, top, frameWidth, frameHeight);
                        break;

                    case DisposalRestoreToPrevious:
                        if (previousCanvas != null)
                            Array.Copy(previousCanvas, canvas, canvas.Length);
                        break;
                }
            }

            return frames;
        }

        /// <summary>Source-over наложение кадра на холст с обрезкой по его границам.</summary>
        private static void Blend(
            byte[] canvas, int canvasWidth, int canvasHeight,
            byte[] source, int sourceWidth, int sourceHeight,
            int left, int top)
        {
            int copyWidth = Math.Min(sourceWidth, canvasWidth - left);
            int copyHeight = Math.Min(sourceHeight, canvasHeight - top);
            if (copyWidth <= 0 || copyHeight <= 0)
                return;

            for (int y = 0; y < copyHeight; y++)
            {
                int sourceRow = y * sourceWidth * 4;
                int canvasRow = ((top + y) * canvasWidth + left) * 4;

                for (int x = 0; x < copyWidth; x++)
                {
                    int s = sourceRow + x * 4;
                    int d = canvasRow + x * 4;

                    byte sourceAlpha = source[s + 3];
                    if (sourceAlpha == 0)
                        continue;

                    // В GIF прозрачность бинарная, поэтому обычно попадаем сюда.
                    if (sourceAlpha == 255)
                    {
                        canvas[d] = source[s];
                        canvas[d + 1] = source[s + 1];
                        canvas[d + 2] = source[s + 2];
                        canvas[d + 3] = 255;
                        continue;
                    }

                    int destAlpha = canvas[d + 3];
                    int outAlpha = sourceAlpha + destAlpha * (255 - sourceAlpha) / 255;
                    if (outAlpha == 0)
                    {
                        canvas[d] = canvas[d + 1] = canvas[d + 2] = canvas[d + 3] = 0;
                        continue;
                    }

                    for (int c = 0; c < 3; c++)
                    {
                        int blended = source[s + c] * sourceAlpha
                                    + canvas[d + c] * destAlpha * (255 - sourceAlpha) / 255;
                        canvas[d + c] = (byte)(blended / outAlpha);
                    }

                    canvas[d + 3] = (byte)outAlpha;
                }
            }
        }

        private static void Clear(
            byte[] canvas, int canvasWidth, int canvasHeight,
            int left, int top, int width, int height)
        {
            int clearWidth = Math.Min(width, canvasWidth - left);
            int clearHeight = Math.Min(height, canvasHeight - top);
            if (clearWidth <= 0 || clearHeight <= 0)
                return;

            for (int y = 0; y < clearHeight; y++)
            {
                int row = ((top + y) * canvasWidth + left) * 4;
                Array.Clear(canvas, row, clearWidth * 4);
            }
        }

        private static byte[] ToBgra32(BitmapSource frame, out int width, out int height)
        {
            BitmapSource source = frame.Format == PixelFormats.Bgra32
                ? frame
                : new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);

            width = source.PixelWidth;
            height = source.PixelHeight;

            int stride = width * 4;
            var pixels = new byte[stride * height];
            source.CopyPixels(pixels, stride, 0);
            return pixels;
        }

        /// <summary>Размер логического экрана GIF; если его нет — обводка вокруг всех кадров.</summary>
        private static bool TryGetCanvasSize(
            BitmapDecoder decoder, BitmapMetadata? containerMetadata, out int width, out int height)
        {
            width = Query<ushort>(containerMetadata, "/logscrdesc/Width") ?? 0;
            height = Query<ushort>(containerMetadata, "/logscrdesc/Height") ?? 0;

            foreach (BitmapFrame frame in decoder.Frames)
            {
                var metadata = frame.Metadata as BitmapMetadata;
                int left = Query<ushort>(metadata, "/imgdesc/Left") ?? 0;
                int top = Query<ushort>(metadata, "/imgdesc/Top") ?? 0;

                width = Math.Max(width, left + frame.PixelWidth);
                height = Math.Max(height, top + frame.PixelHeight);
            }

            return width > 0 && height > 0;
        }

        private static TimeSpan ReadDelay(BitmapMetadata? metadata)
        {
            // Задержка хранится в сотых долях секунды.
            int centiseconds = Query<ushort>(metadata, "/grctlext/Delay") ?? 0;
            var delay = TimeSpan.FromMilliseconds(centiseconds * 10);
            return delay < MinDelay ? DefaultDelay : delay;
        }

        /// <summary>Число повторов из расширения NETSCAPE2.0; по умолчанию — бесконечно.</summary>
        private static int ReadRepeatCount(BitmapMetadata? containerMetadata)
        {
            if (containerMetadata == null)
                return 0;

            try
            {
                if (containerMetadata.ContainsQuery("/appext/application")
                    && containerMetadata.GetQuery("/appext/application") is byte[] application
                    && System.Text.Encoding.ASCII.GetString(application).StartsWith("NETSCAPE")
                    && containerMetadata.ContainsQuery("/appext/data")
                    && containerMetadata.GetQuery("/appext/data") is byte[] data
                    && data.Length >= 4)
                {
                    return data[1] | (data[2] << 8);
                }
            }
            catch
            {
                // Метаданных нет или они битые — считаем, что цикл бесконечный.
            }

            return 0;
        }

        private static T? Query<T>(BitmapMetadata? metadata, string query) where T : struct
        {
            if (metadata == null)
                return null;

            try
            {
                if (metadata.ContainsQuery(query) && metadata.GetQuery(query) is T value)
                    return value;
            }
            catch
            {
                // Часть GIF-ов не содержит нужных блоков — используем значения по умолчанию.
            }

            return null;
        }
    }
}
