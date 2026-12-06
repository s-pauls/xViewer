using System;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace ImagePresenter
{
    public static class Program
    {
        /// <summary>Файл, переданный в командной строке (двойной клик в проводнике).</summary>
        public static string? StartupFile { get; private set; }

        [STAThread]
        public static int Main(string[] args)
        {
            var exePath = Environment.ProcessPath ?? string.Empty;

            if (args.Length > 0)
            {
                switch (args[0].ToLowerInvariant())
                {
                    case "--register":
                        FileAssociations.Register(exePath);
                        // Сам выбор программы по умолчанию Windows оставляет пользователю
                        Process.Start(new ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true });
                        return 0;
                    case "--unregister":
                        FileAssociations.Unregister();
                        return 0;
                }

                try
                {
                    var path = Path.GetFullPath(args[0]);
                    if (File.Exists(path))
                        StartupFile = path;
                }
                catch (Exception)
                {
                    // Некорректный аргумент — просто стартовый экран
                }
            }

            var app = new App();
            app.InitializeComponent();
            app.Run();
            return 0;
        }
    }
}
