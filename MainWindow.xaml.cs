using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ImagePresenter
{
    public partial class MainWindow : Window
    {
        private readonly ImageNavigator _navigator = new();
        private readonly AppConfig _config = AppConfig.Load();
        private string? _folderPath;
        private bool _imagesLoaded = false;
        private double _zoomLevel = 1.0;
        private const double MinZoom = 0.5;
        private const double MaxZoom = 5.0;
        private const double ZoomStep = 0.1;

        public MainWindow()
        {
            InitializeComponent();
        }

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
            
            // Максимизируем окно и убираем границы
            WindowState = WindowState.Maximized;
            WindowStyle = WindowStyle.None;
            Topmost = true;

            // Подписываемся на события drag-drop
            DragEnter += MainWindow_DragEnter;
            DragLeave += MainWindow_DragLeave;
            DragOver += MainWindow_DragOver;
            Drop += MainWindow_Drop;

            // Подписываемся на события мышки
            MouseWheel += MainWindow_MouseWheel;

            // Пытаемся загрузить последнюю папку
            //if (_config.IsValidFolderPath())
            //{
            //    LoadFolderSilently(_config.LastFolderPath!);
            //}
            //else
            //{
            //    ShowStartScreen();
            //}

            ShowStartScreen();

            // Запуск через ассоциацию файла: открываем папку и показываем выбранную картинку
            if (Program.StartupFile != null)
            {
                Loaded += (_, _) => LoadFolder(Path.GetDirectoryName(Program.StartupFile)!, Program.StartupFile);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            switch (e.Key)
            {
                case Key.Right:
                case Key.Space:
                    NextImage();
                    e.Handled = true;
                    break;

                case Key.Left:
                case Key.Back:
                    PreviousImage();
                    e.Handled = true;
                    break;

                case Key.Escape:
                    // Если изображения загружены, вернуться на начальный экран
                    // Иначе закрыть приложение
                    if (_imagesLoaded)
                    {
                        _imagesLoaded = false;
                        _folderPath = null;
                        ResetZoom();
                        ShowStartScreen();
                    }
                    else
                    {
                        Close();
                    }
                    e.Handled = true;
                    break;

                // O - открыть папку
                case Key.O:
                    OpenFolderDialog();
                    e.Handled = true;
                    break;

                // R - сбросить масштаб
                case Key.R:
                    ResetZoom();
                    e.Handled = true;
                    break;
            }
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);

            // Если на стартовом экране - открыть диалог
            if (!_imagesLoaded)
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    OpenFolderDialog();
                    e.Handled = true;
                }
                return;
            }

            // Если изображения загружены
            // Двойной клик - сбросить масштаб
            if (e.ClickCount == 2)
            {
                ResetZoom();
                e.Handled = true;
                return;
            }

            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 1)
            {
                NextImage();
                e.Handled = true;
            }
            else if (e.ChangedButton == MouseButton.Right)
            {
                PreviousImage();
                e.Handled = true;
            }
        }

        #region Масштабирование мышкой

        private void MainWindow_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (!_imagesLoaded)
                return;

            // e.Delta > 0 — крутим вверх (увеличить)
            // e.Delta < 0 — крутим вниз (уменьшить)
            double zoomChange = (e.Delta > 0) ? ZoomStep : -ZoomStep;
            double newZoom = _zoomLevel + zoomChange;

            // Ограничиваем диапазон масштаба
            if (newZoom >= MinZoom && newZoom <= MaxZoom)
            {
                _zoomLevel = newZoom;
                ApplyZoom();
            }

            e.Handled = true;
        }

        private void ApplyZoom()
        {
            ImageScale.ScaleX = _zoomLevel;
            ImageScale.ScaleY = _zoomLevel;
            UpdateZoomText();
        }

        private void ResetZoom()
        {
            _zoomLevel = 1.0;
            ApplyZoom();
        }

        private void UpdateZoomText()
        {
            int zoomPercent = (int)(_zoomLevel * 100);
            ZoomText.Text = $"Zoom: {zoomPercent}% (Scroll to zoom, Double-click to reset)";
        }

        #endregion

        #region Drag-Drop

        private void MainWindow_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0 && IsDroppable(files[0]))
                {
                    DragDropHint.Visibility = Visibility.Visible;
                    e.Effects = DragDropEffects.Copy;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            e.Handled = true;
        }

        private void MainWindow_DragLeave(object sender, DragEventArgs e)
        {
            DragDropHint.Visibility = Visibility.Collapsed;
            e.Handled = true;
        }

        private void MainWindow_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void MainWindow_Drop(object sender, DragEventArgs e)
        {
            DragDropHint.Visibility = Visibility.Collapsed;

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0 && Directory.Exists(files[0]))
                {
                    ResetZoom();
                    LoadFolder(files[0]);
                    e.Handled = true;
                }
                else if (files.Length > 0 && File.Exists(files[0]) && ImageNavigator.IsSupported(files[0]))
                {
                    ResetZoom();
                    LoadFolder(Path.GetDirectoryName(files[0])!, files[0]);
                    e.Handled = true;
                }
            }
        }

        private static bool IsDroppable(string path) =>
            Directory.Exists(path) || (File.Exists(path) && ImageNavigator.IsSupported(path));

        #endregion

        private void NextImage()
        {
            if (!_imagesLoaded) return;

            if (_navigator.Next())
            {
                ResetZoom();
                DisplayCurrentImage();
            }
        }

        private void PreviousImage()
        {
            if (!_imagesLoaded) return;

            if (_navigator.Previous())
            {
                ResetZoom();
                DisplayCurrentImage();
            }
        }

        private void DisplayCurrentImage()
        {
            var image = _navigator.LoadCurrentImage();

            // Снимаем анимацию предыдущего кадра, иначе она перебьёт новый Source
            StopAnimation();

            if (image != null)
            {
                ImageDisplay.Source = image.Still;

                if (image.Animation != null)
                    PlayAnimation(image.Animation);

                StatusText.Text = _navigator.GetStatusText();
                FileNameText.Text = Path.GetFileName(_navigator.CurrentImagePath);
                UpdateZoomText();
            }
            else
            {
                StatusText.Text = "Failed to load image";
            }
        }

        /// <summary>Проигрывает кадры GIF, подменяя Source по таймлайну.</summary>
        private void PlayAnimation(AnimatedGif animation)
        {
            var timeline = new ObjectAnimationUsingKeyFrames();
            var offset = TimeSpan.Zero;

            foreach (var frame in animation.Frames)
            {
                timeline.KeyFrames.Add(new DiscreteObjectKeyFrame(frame.Image, KeyTime.FromTimeSpan(offset)));
                offset += frame.Delay;
            }

            timeline.Duration = offset;
            timeline.RepeatBehavior = animation.RepeatCount > 0
                ? new RepeatBehavior(animation.RepeatCount)
                : RepeatBehavior.Forever;

            ImageDisplay.BeginAnimation(Image.SourceProperty, timeline);
        }

        private void StopAnimation()
        {
            ImageDisplay.BeginAnimation(Image.SourceProperty, null);
        }

        private void ShowStartScreen()
        {
            _imagesLoaded = false;
            StartScreen.Visibility = Visibility.Visible;
            InfoPanel.Visibility = Visibility.Collapsed;
            HelpText.Visibility = Visibility.Collapsed;
            StopAnimation();
            ImageDisplay.Source = null;
        }

        private void LoadFolder(string folderPath, string? filePath = null)
        {
            if (!Directory.Exists(folderPath))
            {
                MessageBox.Show(
                    "Selected folder does not exist.",
                    "Invalid Folder",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (filePath != null ? _navigator.LoadFile(filePath) : _navigator.LoadFolder(folderPath))
            {
                _folderPath = folderPath;
                _imagesLoaded = true;

                // Сохраняем путь в конфиг
                _config.LastFolderPath = folderPath;
                _config.Save();

                // Скрываем стартовый экран
                StartScreen.Visibility = Visibility.Collapsed;
                InfoPanel.Visibility = Visibility.Visible;
                HelpText.Visibility = Visibility.Visible;

                DisplayCurrentImage();
                Focus();
            }
            else
            {
                MessageBox.Show(
                    "No supported images found in selected folder.\n\nSupported formats: PNG, JPG, WEBP, HEIC, GIF, TIFF, SVG",
                    "No Images",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private bool LoadFolderSilently(string folderPath)
        {
            if (!Directory.Exists(folderPath))
                return false;

            if (_navigator.LoadFolder(folderPath))
            {
                _folderPath = folderPath;
                _imagesLoaded = true;

                // Скрываем стартовый экран
                StartScreen.Visibility = Visibility.Collapsed;
                InfoPanel.Visibility = Visibility.Visible;
                HelpText.Visibility = Visibility.Visible;

                DisplayCurrentImage();
                return true;
            }

            return false;
        }

        private void OpenFolderDialog()
        {
            using (var dialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description = "Select folder with images";

                // Если есть последняя папка, предложим её
                if (_config.IsValidFolderPath())
                {
                    dialog.SelectedPath = _config.LastFolderPath!;
                }
                else
                {
                    var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    dialog.SelectedPath = desktopPath;
                }

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    LoadFolder(dialog.SelectedPath);
                }
                else if (!_imagesLoaded)
                {
                    // Если на стартовом экране и не выбрали папку - закрываем
                    Close();
                }
            }
        }
    }
}
