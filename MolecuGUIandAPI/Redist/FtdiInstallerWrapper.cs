using System;
using System.Diagnostics;
using System.IO;

internal static class Program
{
    private static int Main()
    {
        string logFile = Path.Combine(Path.GetTempPath(), "Molecu_FtdiInstall.log");

        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string installerPath = Path.Combine(baseDir, "CDM2123620_Setup.exe");

            File.AppendAllText(logFile,
                "---- FTDI wrapper started ----" + Environment.NewLine +
                "BaseDir=" + baseDir + Environment.NewLine +
                "InstallerPath=" + installerPath + Environment.NewLine);

            if (!File.Exists(installerPath))
            {
                File.AppendAllText(logFile, "ERROR: CDM2123620_Setup.exe not found." + Environment.NewLine);
                return 0;
            }

            var process = Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                Arguments = "/S",
                UseShellExecute = true,
                WorkingDirectory = baseDir
            });

            process.WaitForExit();

            File.AppendAllText(logFile,
                "FTDI exit code=" + process.ExitCode + Environment.NewLine +
                "---- FTDI wrapper finished ----" + Environment.NewLine);

            return 0;
        }
        catch (Exception ex)
        {
            File.AppendAllText(logFile, "ERROR: " + ex + Environment.NewLine);
            return 0;
        }
    }
}