using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace ImagePresenter
{
    /// <summary>
    /// Результат загрузки файла: либо статичная картинка, либо анимация.
    /// </summary>
    public sealed class LoadedImage
    {
        public LoadedImage(BitmapSource still)
        {
            Still = still;
        }

        public LoadedImage(AnimatedGif animation)
        {
            Animation = animation;
            Still = animation.Frames[0].Image;
        }

        /// <summary>Картинка для показа. Для анимации — её первый кадр.</summary>
        public BitmapSource Still { get; }

        /// <summary>Заполнено только для анимированных GIF.</summary>
        public AnimatedGif? Animation { get; }
    }

    public class ImageNavigator
    {
        private readonly List<string> _images = new();
        private int _currentIndex = 0;

        private static readonly string[] SupportedExtensions =
            { ".png", ".jpg", ".jpeg", ".webp", ".heic", ".gif", ".tif", ".tiff", ".svg" };

        public int CurrentIndex => _currentIndex;
        public int TotalCount => _images.Count;
        public string CurrentImagePath => _currentIndex >= 0 && _currentIndex < _images.Count 
            ? _images[_currentIndex] 
            : string.Empty;

        public bool LoadFolder(string folderPath)
        {
            if (!Directory.Exists(folderPath))
                return false;

            _images.Clear();
            _currentIndex = 0;

            // Получаем все поддерживаемые файлы
            var imageFiles = Directory.GetFiles(folderPath)
                .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();

            if (imageFiles.Count == 0)
                return false;

            // Сортируем натуральным образом
            imageFiles.Sort(new NaturalSortComparer());
            _images.AddRange(imageFiles);

            return true;
        }

        public static bool IsSupported(string filePath) =>
            SupportedExtensions.Contains(Path.GetExtension(filePath).ToLowerInvariant());

        /// <summary>
        /// Загружает папку файла, сортирует её и ставит текущей выбранную картинку.
        /// </summary>
        public bool LoadFile(string filePath)
        {
            var folder = Path.GetDirectoryName(filePath);
            if (folder == null || !File.Exists(filePath) || !IsSupported(filePath))
                return false;

            if (!LoadFolder(folder))
                return false;

            var index = _images.FindIndex(f => string.Equals(f, filePath, StringComparison.OrdinalIgnoreCase));
            _currentIndex = index >= 0 ? index : 0;
            return true;
        }

        public LoadedImage? LoadCurrentImage()
        {
            if (_currentIndex < 0 || _currentIndex >= _images.Count)
                return null;

            return LoadImage(_images[_currentIndex]);
        }

        private LoadedImage? LoadImage(string filePath)
        {
            try
            {
                var extension = Path.GetExtension(filePath).ToLowerInvariant();

                switch (extension)
                {
                    case ".heic":
                        // Для HEIC используем встроенный декодер Windows
                        var heic = LoadHeicImage(filePath);
                        return heic == null ? null : new LoadedImage(heic);

                    case ".svg":
                        // SVG нужно предварительно растеризовать
                        var svg = SvgRenderer.Render(filePath);
                        return svg == null ? null : new LoadedImage(svg);

                    case ".gif":
                        // Анимацию проигрываем по кадрам, одиночный кадр —
                        // как обычную картинку ниже
                        var animation = AnimatedGif.Load(filePath);
                        if (animation != null)
                            return new LoadedImage(animation);
                        break;
                }

                // Для остальных форматов используем стандартный BitmapImage
                // (для многостраничных TIFF показывается первая страница)
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                return new LoadedImage(bitmap);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading image {filePath}: {ex.Message}");
                return null;
            }
        }

        private BitmapSource? LoadHeicImage(string filePath)
        {
            try
            {
                // Пытаемся использовать BitmapDecoder для HEIC
                using (var stream = File.OpenRead(filePath))
                {
                    var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
                    if (decoder.Frames.Count > 0)
                    {
                        return decoder.Frames[0];
                    }
                }
            }
            catch
            {
                // Если не получилось — показываем заглушку
                System.Diagnostics.Debug.WriteLine($"Could not decode HEIC file: {filePath}");
            }

            return null;
        }

        public bool Next()
        {
            if (_currentIndex < _images.Count - 1)
            {
                _currentIndex++;
                return true;
            }
            return false;
        }

        public bool Previous()
        {
            if (_currentIndex > 0)
            {
                _currentIndex--;
                return true;
            }
            return false;
        }

        public string GetStatusText()
        {
            return $"{_currentIndex + 1} / {_images.Count}";
        }
    }
}
