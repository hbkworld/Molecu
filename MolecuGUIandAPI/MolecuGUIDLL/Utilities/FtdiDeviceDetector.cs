using System;
using System.Management;
using System.Text.RegularExpressions;

namespace MolekuGUIDLL.Utilities
{
    public enum UsbState
    {
        /// <summary>The gateway FTDI serial port is present and working.</summary>
        Found,
        /// <summary>No FTDI device present (USB cable not connected, or gateway not powered).</summary>
        NotFound,
        /// <summary>The FTDI device is present but has no working COM port (driver missing or device error).</summary>
        DriverProblem
    }

    public class UsbDiagnosis
    {
        public UsbState State { get; set; }
        public int ComPort { get; set; } = -1;
    }

    /// <summary>
    /// Utility class to detect FTDI USB-to-Serial devices and retrieve their COM port numbers
    /// </summary>
    public static class FtdiDeviceDetector
    {
        private const string TARGET_VID = "0403";
        private const string TARGET_PID = "6015";

        /// <summary>
        /// Distinguishes between a working gateway serial port, no device, and a device without a working driver.
        /// </summary>
        public static UsbDiagnosis Diagnose()
        {
            bool devicePresent = false;
            try
            {
                // Matches both the USB device (USB\VID_0403&PID_6015) and its serial port (FTDIBUS\VID_0403+PID_6015)
                using (var searcher = new ManagementObjectSearcher(
                    $"SELECT DeviceID, Caption, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE DeviceID LIKE '%VID_{TARGET_VID}%'"))
                {
                    foreach (ManagementObject device in searcher.Get())
                    {
                        string deviceId = device["DeviceID"]?.ToString();
                        if (deviceId == null || !deviceId.Contains($"PID_{TARGET_PID}")) continue;

                        devicePresent = true;
                        uint errorCode = device["ConfigManagerErrorCode"] == null ? 0 : Convert.ToUInt32(device["ConfigManagerErrorCode"]);
                        Match match = Regex.Match(device["Caption"]?.ToString() ?? "", @"\(COM(\d+)\)");
                        if (match.Success && errorCode == 0)
                            return new UsbDiagnosis { State = UsbState.Found, ComPort = int.Parse(match.Groups[1].Value) };
                    }
                }
            }
            catch (Exception)
            {
                int port = DetectFtdiComPort();
                return new UsbDiagnosis { State = port != -1 ? UsbState.Found : UsbState.NotFound, ComPort = port };
            }

            return new UsbDiagnosis { State = devicePresent ? UsbState.DriverProblem : UsbState.NotFound };
        }

        /// <summary>
        /// Detects the COM port number for the FTDI device with VID_0403 and PID_6015
        /// </summary>
        /// <returns>COM port number (e.g., 5 for COM5), or -1 if not found</returns>
        public static int DetectFtdiComPort()
        {
            try
            {
                // Query for all PnP entities that are COM ports
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_PnPEntity WHERE Caption LIKE '%(COM%'"))
                {
                    foreach (ManagementObject device in searcher.Get())
                    {
                        try
                        {
                            string deviceId = device["DeviceID"]?.ToString();
                            string caption = device["Caption"]?.ToString();

                            if (string.IsNullOrEmpty(deviceId) || string.IsNullOrEmpty(caption))
                                continue;

                            // Check if this device matches our target VID and PID
                            if (deviceId.Contains($"VID_{TARGET_VID}") && deviceId.Contains($"PID_{TARGET_PID}"))
                            {
                                // Extract COM port number from caption (e.g., "USB Serial Port (COM5)")
                                Match match = Regex.Match(caption, @"COM(\d+)");
                                if (match.Success)
                                {
                                    int comPortNumber = int.Parse(match.Groups[1].Value);
                                    return comPortNumber;
                                }
                            }
                        }
                        catch (Exception)
                        {
                            // Continue to next device if there's an error with this one
                            continue;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // If WMI query fails, return -1
                return -1;
            }

            // Device not found
            return -1;
        }

        /// <summary>
        /// Gets the COM port number for auto-detection mode.
        /// Returns detected FTDI device port, or falls back to settings default.
        /// </summary>
        /// <param name="fallbackPort">Fallback COM port number if device is not detected</param>
        /// <returns>COM port number to use</returns>
        public static int GetAutoDetectedComPort(int fallbackPort)
        {
            int detectedPort = DetectFtdiComPort();
            return detectedPort != -1 ? detectedPort : fallbackPort;
        }
    }
}
