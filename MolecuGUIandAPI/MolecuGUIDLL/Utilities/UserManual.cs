using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace MolekuGUIDLL.Utilities
{
    /// <summary>Pages of the offline user manual linked from the gateway dialogs.</summary>
    public static class UserManual
    {
        public const string SetupPage = @"setup_guide\setup.html";
        public const string ManualIpPage = @"troubleshooting\manual_ip_configuration.html";
        public const string AdaptersPage = @"troubleshooting\troubleshooting_adapters_and_hubs.html";

        /// <summary>Opens a page of the offline user manual (installed or development layout).</summary>
        public static void Open(string page)
        {
            string[] roots =
            {
                @"User Guide\Resources\Help\site\molecu",
                @"Resources\Help\site\molecu"
            };

            try
            {
                // The manual sits in a folder named after its version (molecu\1.4.2); prefer the newest.
                string htmlPath = roots
                    .Select(r => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, r))
                    .Where(Directory.Exists)
                    .SelectMany(Directory.GetDirectories)
                    .OrderByDescending(FolderVersion)
                    .Select(dir => Path.Combine(dir, page))
                    .FirstOrDefault(File.Exists);

                if (htmlPath == null)
                {
                    System.Windows.MessageBox.Show("The user manual page could not be found: " + page);
                    return;
                }

                Process.Start(new ProcessStartInfo { FileName = htmlPath, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("An error occurred while opening the documentation: " + ex.Message);
            }
        }

        private static Version FolderVersion(string dir)
        {
            return Version.TryParse(Path.GetFileName(dir), out Version v) ? v : new Version(0, 0);
        }
    }
}
