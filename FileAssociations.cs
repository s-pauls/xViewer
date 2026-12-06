using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ImagePresenter
{
    /// <summary>
    /// Регистрация xViwer как обработчика форматов в HKCU (права администратора не нужны).
    /// Windows 10/11 не даёт программно назначить программу «по умолчанию»,
    /// поэтому после регистрации пользователь выбирает xViwer один раз в настройках.
    /// </summary>
    public static class FileAssociations
    {
        private const string ProgId = "xViwer.Image";
        private const string AppName = "xViwer";

        public static readonly string[] Extensions =
            { ".png", ".jpg", ".jpeg", ".webp", ".heic", ".gif", ".tif", ".tiff", ".svg" };

        public static void Register(string exePath)
        {
            using (var progId = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}"))
            {
                progId!.SetValue(null, "xViwer image");
                using var icon = progId.CreateSubKey("DefaultIcon");
                icon!.SetValue(null, $"\"{exePath}\",0");
                using var command = progId.CreateSubKey(@"shell\open\command");
                command!.SetValue(null, $"\"{exePath}\" \"%1\"");
            }

            // Регистрация приложения: появляется в «Открыть с помощью» и в «Приложения по умолчанию»
            var appKeyPath = $@"Software\Classes\Applications\{System.IO.Path.GetFileName(exePath)}";
            using (var appKey = Registry.CurrentUser.CreateSubKey(appKeyPath))
            {
                appKey!.SetValue("FriendlyAppName", AppName);
                using var command = appKey.CreateSubKey(@"shell\open\command");
                command!.SetValue(null, $"\"{exePath}\" \"%1\"");
                using var types = appKey.CreateSubKey("SupportedTypes");
                foreach (var ext in Extensions)
                    types!.SetValue(ext, string.Empty);
            }

            const string capabilitiesPath = @"Software\xViwer\Capabilities";
            using (var caps = Registry.CurrentUser.CreateSubKey(capabilitiesPath))
            {
                caps!.SetValue("ApplicationName", AppName);
                caps.SetValue("ApplicationDescription", "Full-screen image viewer");
                using var assoc = caps.CreateSubKey("FileAssociations");
                foreach (var ext in Extensions)
                    assoc!.SetValue(ext, ProgId);
            }
            using (var reg = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications"))
                reg!.SetValue(AppName, capabilitiesPath);

            foreach (var ext in Extensions)
            {
                using var openWith = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ext}\OpenWithProgids");
                openWith!.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);
            }

            Notify();
        }

        public static void Unregister()
        {
            foreach (var ext in Extensions)
            {
                using var openWith = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ext}\OpenWithProgids", true);
                openWith?.DeleteValue(ProgId, false);
            }

            using (var reg = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications", true))
                reg?.DeleteValue(AppName, false);

            Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{ProgId}", false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\xViwer", false);
            Registry.CurrentUser.DeleteSubKeyTree(
                $@"Software\Classes\Applications\{System.IO.Path.GetFileName(Environment.ProcessPath)}", false);

            Notify();
        }

        private static void Notify() => SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);
    }
}
