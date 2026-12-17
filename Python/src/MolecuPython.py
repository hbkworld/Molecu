import clr
import time
import ctypes
import struct
import msvcrt
import os
import sys
import serial.tools.list_ports
import re
from rich.console import Console, ConsoleDimensions
from rich.table import Table
from rich.progress import Progress, SpinnerColumn, TextColumn, BarColumn
from rich.live import Live
from rich.spinner import Spinner
from rich.console import Group
from rich.status import Status as RichStatus
from rich.markup import escape

# Heavy libraries imported lazily on first use
np = None
plt = None
pd = None

Moleculib_path = os.path.join(os.path.dirname(__file__), '..', '..', 'MolecuLib')
output_path = os.path.join(os.path.dirname(__file__), '..', 'output')

# Raw housekeepingMemory.FlashSize codes mapped to their onboard flash capacity in Gb.
FLASH_SIZE_GB = {
    3: "1 Gb",
    4: "2 Gb",
}

# Same codes mapped to capacity in bits, for memory-usage calculations.
FLASH_SIZE_BITS = {
    3: 1_000_000_000,
    4: 2_000_000_000,
}

# Bits stored per sample (16-bit ADC x/y/z axes) - onboard flash usage scales as freq * duration * this.
BITS_PER_SAMPLE_XYZ = 16 * 3

# --- MolecuLib DLL log redirection ---
# The MolecuLib DLLs produce verbose diagnostic output (LM TX/RX frames,
# connection status, etc.) via three channels:
#   1. Native C printf    — writes directly to stdout (fd 1/2)
#   2. .NET Console.Write — writes via System.Console
#   3. Callback system    — invokes registered callbacks with log strings
#
# If left unredirected, this output floods the user's console and makes the
# Rich UI (tables, spinners, progress bars) unreadable. The solution:
#   - fd 1 and fd 2 are redirected to a log file BEFORE the MolecuLib DLLs are
#     loaded, capturing all native printf output.
#   - .NET Console.SetOut/SetError are pointed at the same log file after loading.
#   - A native callback is registered to append callback messages to the log file.
#   - Python's sys.stdout/stderr are reopened via CONOUT$ (the real console device),
#     so Rich rendering still outputs to the visible terminal with proper ANSI support.
#
# The redirected MolecuLib DLL logs can be found at:
#   MolecuLib/logs/moleculib.log
kernel32 = ctypes.windll.kernel32
_dll_log_file_path = os.path.join(Moleculib_path, "logs", "moleculib.log")
_dll_callback_ref = None
_conout_handle = None  # Win32 handle for CONOUT$, used for width queries

# Callback type for MolecuLib DLLs: void callback(const wchar_t* str)
_CALLBACK_TYPE = ctypes.CFUNCTYPE(None, ctypes.c_wchar_p)
_dll_log_py_file = None

def _dll_log_callback(msg):
    """Callback invoked by the MolecuLib DLLs for each log message."""
    if _dll_log_py_file is not None:
        try:
            _dll_log_py_file.write(msg + '\n')
            _dll_log_py_file.flush()
        except Exception:
            pass

class _ConoutConsole(Console):
    """Console that outputs to CONOUT$ and queries width via GetConsoleScreenBufferInfo."""
    @property
    def size(self) -> ConsoleDimensions:
        if _conout_handle is not None:
            csbi = ctypes.create_string_buffer(22)
            if kernel32.GetConsoleScreenBufferInfo(ctypes.c_void_p(_conout_handle), csbi):
                left, top, right, bottom = struct.unpack('hhhh', csbi.raw[10:18])
                return ConsoleDimensions(max(right - left + 1, 1), max(bottom - top + 1, 1))
        return ConsoleDimensions(80, 24)

def _redirect_dll_output():
    """Redirect MolecuLib DLL output to log file. Reopen sys.stdout/stderr via CONOUT$."""
    global _conout_handle

    # Redirect fd 1 and 2 to the log file (catches MolecuLib DLL printf)
    log_fd = os.open(_dll_log_file_path, os.O_WRONLY | os.O_CREAT | os.O_TRUNC)
    os.dup2(log_fd, 1)
    os.dup2(log_fd, 2)

    # Also set Win32 standard handles to the log file
    log_handle = msvcrt.get_osfhandle(log_fd)
    kernel32.SetStdHandle(-11, log_handle)  # STD_OUTPUT_HANDLE
    kernel32.SetStdHandle(-12, log_handle)  # STD_ERROR_HANDLE

    # Reopen sys.stdout/stderr via CONOUT$ — the real console screen buffer.
    # CONOUT$ is a proper console device: isatty()=True, ANSI escapes supported.
    conout = open('CONOUT$', 'w')
    _conout_handle = msvcrt.get_osfhandle(conout.fileno())
    sys.stdout = conout
    sys.stderr = open('CONOUT$', 'w')

_redirect_dll_output()

# Eager initialization of MolecuLib SDK on module import
os.chdir(Moleculib_path)
clr.AddReference(os.path.join(Moleculib_path, "dll", "MolecuAPINetStd"))
from MolecuAPINetStd import Molecu, InitMasterMode, Status, CommStatusValues, TestMode, ExportGraphType
from MolecuAPINetStd import GatewayNetwork, EthernetState, ConfigureResult
from System import TimeSpan
from System.Net.NetworkInformation import DuplicateAddressDetectionState

# Create global instances
molecuObj = Molecu()

# Install MolecuLib DLL callback AFTER Molecu() init
_dll_log_py_file = open(_dll_log_file_path, 'a', encoding='utf-8')
_dll_callback_ref = _CALLBACK_TYPE(_dll_log_callback)
_native_dll = ctypes.CDLL(os.path.join(Moleculib_path, "dll", "MolekuComNet.dll"))
_native_dll.InstallCallbacks(0, _dll_callback_ref)

# Redirect MolecuLib DLL .NET Console output to the log file
import System as _System
from System.IO import StreamWriter as _StreamWriter, FileStream as _FileStream
from System.IO import FileMode as _FileMode, FileAccess as _FileAccess, FileShare as _FileShare
_fs = _FileStream(_dll_log_file_path, _FileMode.Append, _FileAccess.Write, _FileShare.ReadWrite)
_sw = _StreamWriter(_fs)
_sw.AutoFlush = True
_System.Console.SetOut(_sw)
_System.Console.SetError(_sw)

# CONOUT$ gives real TTY (isatty=True), _ConoutConsole adds dynamic width detection
console = _ConoutConsole(file=sys.stdout, force_terminal=True)

def _ensure_numpy():
    """Lazy import of numpy"""
    global np
    if np is None:
        import numpy as numpy_module
        np = numpy_module
    return np

def _ensure_pandas():
    """Lazy import of pandas"""
    global pd
    if pd is None:
        import pandas as pandas_module
        pd = pandas_module
    return pd

def _ensure_matplotlib():
    """Lazy import of matplotlib"""
    global plt
    if plt is None:
        import matplotlib.pyplot as plt_module
        plt = plt_module
    return plt


class MolecuPython:
    """
    Wrapper for the MolecuLib SDK that builds on top of MolecuLib to showcase how to develop functions for downloading, plotting and saving measurements. 
    """

    def find_com_port_by_vid_pid(self, vid_pid):
        """
        Find COM port by VID:PID
        
        Args:
            vid_pid (str): VID:PID string (e.g., "0403:6015")
        
        Returns:
            int: COM port number (e.g., 5) or None if not found
        """
        ports = serial.tools.list_ports.comports()
        for port in ports:
            match = re.search(r'VID:PID=([0-9A-F]{4}):([0-9A-F]{4})', port.hwid, re.IGNORECASE)
            if match:
                port_vid_pid = f"{match.group(1)}:{match.group(2)}"
                if port_vid_pid.upper() == vid_pid.upper():
                    # Extract the integer from "COM5" -> 5
                    port_num = re.search(r'\d+', port.device)
                    return int(port_num.group()) if port_num else None
        return None

    def __init__(self, comPort=None):
        """
        Initializes the MolecuPython class with the specified COM port and sets up the Molecu object. The connection to the gateway is established in `init_gateway()`.
        DLL logs are saved to MolecuLib/logs/moleculib.log.

        Args:
            comPort: The COM port number of the gateway USB connection. If None, defaults to COM1 for database access; the actual gateway port is auto-detected later in `init_gateway()`.
        Returns:
            None
        """

        # Initializing the Molecu object
        self.molecuObj = molecuObj
        self.comPort = comPort

        # Initializing the API
        Molecu.AutoRoute = False
        
        # Initialize with user-specified port or default to COM1
        init_port = comPort if comPort is not None else 1
        self.molecuObj.Init(init_port, False)
        # Init() inserts missing channel records without reloading them; a stale cache makes SaveChannelData() insert duplicates
        self.molecuObj.RecordsDBRefresh()

    def check_ethernet(self, configure=True):
        """
        Checks the Ethernet adapter connected to the gateway with the same logic as the GUI (MolecuAPINetStd.GatewayNetwork).
        If the adapter is not configured, offers to set the IP address (one Windows administrator prompt).

        Args:
            configure: If True, ask to configure an unconfigured adapter. If False, only report the problem.
        Raises:
            RuntimeError: If the Ethernet connection to the gateway is not ready.
        Returns:
            None
        """
        ip, mask = GatewayNetwork.HostIp, GatewayNetwork.SubnetMask
        manual = (f"Set IP address {ip}, subnet mask {mask} manually on the adapter connected to the gateway "
                  "(user manual: Troubleshooting > Configure the Ethernet adapter manually).")
        describe = GatewayNetwork.Describe
        eth = GatewayNetwork.Diagnose()
        state = eth.State

        if state == EthernetState.Ready:
            # The address may still be in duplicate address detection right after the link came up
            dad = GatewayNetwork.WaitForAddressReady(eth.Adapter.Id, TimeSpan.FromSeconds(5))
            if dad == DuplicateAddressDetectionState.Duplicate:
                state = EthernetState.AddressConflict
            else:
                return

        if state == EthernetState.AddressConflict:
            raise RuntimeError(f"Another device already uses {ip}. Connect the Ethernet adapter {describe(eth.Adapter)} "
                               "directly to the gateway, not to an office network or switch.")
        if state == EthernetState.MultipleConfigured:
            adapters = ", ".join(describe(n) for n in eth.Adapters)
            raise RuntimeError(f"Several Ethernet adapters use {ip}: {adapters}. Keep {ip} only on the adapter connected "
                               "to the gateway and set the others to 'Obtain an IP address automatically'.")
        if state == EthernetState.NotConfiguredAmbiguous:
            adapters = ", ".join(describe(n) for n in eth.Adapters)
            raise RuntimeError(f"Several Ethernet adapters could be connected to the gateway: {adapters}. "
                               f"Unplug the adapters not used for the gateway and try again, or {manual[0].lower()}{manual[1:]}")
        if state == EthernetState.NoAdapter:
            raise RuntimeError("No Ethernet adapter was found on this PC. Plug in the Ethernet adapter or docking station "
                               "used for the gateway and connect it to the gateway port 'Data Out'.")
        if state != EthernetState.NotConfigured:
            raise RuntimeError("The Ethernet connection to the gateway is not detected. Check the Ethernet cable between "
                               "the gateway port 'Data Out' and the PC, and that the gateway is switched on.")

        nic = eth.Adapter
        reason = f"cannot use {ip}, because another adapter holds it" if eth.AddressHeldElsewhere else "is not configured"
        console.print(f"[yellow]⚠ The Ethernet adapter connected to the gateway {reason}.[/yellow]")
        if not configure:
            raise RuntimeError(f"The Ethernet adapter {describe(nic)} {reason}. {manual}")

        console.print("Changes (administrator permission is required):")
        console.print(f"  • {escape(describe(nic))} → {ip} / {mask}", highlight=False)
        for other in eth.OtherConfigured:
            if other.Id != nic.Id:
                console.print(f"  • {escape(describe(other))} → Automatic (DHCP)", highlight=False)
        if console.input("Configure now? (y/N) ").strip().lower() not in ("y", "yes"):
            raise RuntimeError(f"The Ethernet adapter was not configured. {manual}")

        with RichStatus("[yellow]Configuring Ethernet adapter...[/yellow]", spinner="dots", console=console):
            result = GatewayNetwork.ConfigureAdapter(nic, eth.OtherConfigured)
            if result == ConfigureResult.NotReady:
                result = (ConfigureResult.Success
                          if GatewayNetwork.IsUsable(GatewayNetwork.WaitForAddressReady(nic.Id, TimeSpan.FromSeconds(15)))
                          else ConfigureResult.NotReady)
            # netsh may report an error although the address was applied
            if result == ConfigureResult.Failed and GatewayNetwork.Diagnose().State == EthernetState.Ready:
                result = ConfigureResult.Success

        if result == ConfigureResult.Success:
            console.print(f"[bold green]✓ Ethernet adapter {escape(describe(nic))} configured ({ip})[/bold green]")
        elif result == ConfigureResult.Cancelled:
            raise RuntimeError("Administrator permission was not granted, so the Ethernet adapter was not configured. "
                               "Initialize the gateway again and accept the Windows prompt, or ask your IT department "
                               f"to set IP address {ip}, subnet mask {mask} (it requires administrator rights).")
        elif result == ConfigureResult.AddressConflict:
            raise RuntimeError(f"Another device already uses {ip}. Connect the Ethernet adapter {describe(nic)} "
                               "directly to the gateway, not to an office network or switch.")
        elif result == ConfigureResult.NotReady:
            raise RuntimeError("The IP address is set, but not active yet. Wait a few seconds and initialize the gateway again.")
        else:
            raise RuntimeError(f"The IP address could not be set on {describe(nic)}. {manual}")

    def init_gateway(self, configure_network=True):
        """
        Initializes the connection to the gateway device. Uses user-defined port and scans for it if not available.
        Checks the Ethernet adapter first and offers to configure it if needed (see `check_ethernet()`).

        Args:
            configure_network: If True, ask to configure an unconfigured Ethernet adapter. If False, only report the problem.
        Raises:
            RuntimeError: If the Ethernet connection is not ready or the connection to the gateway fails.
        Returns:
            None
        """
        self.check_ethernet(configure=configure_network)

        with RichStatus("[yellow]Connecting to gateway...[/yellow]", spinner="dots", console=console) as status:
            # Use user-defined port or scan for the actual device
            if self.comPort is None:
                target_port = self.find_com_port_by_vid_pid(r"0403:6015")
                if target_port is not None:
                    self.comPort = target_port
                else:
                    raise RuntimeError("Com port not found. Please specify the COM port of the gateway device or ensure it is connected and try again.")
            
            self.molecuObj.InitDevice(self.comPort)

            # Wait until the UDP and USAR status are connected
            timeout = 5 # seconds
            while ((self.molecuObj.CommunicationStatus.UDPStat == CommStatusValues.COMM_Disconnected) or (
                    self.molecuObj.CommunicationStatus.USARStat == CommStatusValues.COMM_Disconnected)):
                time.sleep(1)
                timeout -= 1
                if timeout == 0:
                    break

            if self.molecuObj.CommunicationStatus.USARStat == CommStatusValues.COMM_Disconnected:
                raise RuntimeError("Connection failed. Check the COM port and IPV4 configuration and try initializing the gateway again.")

            status.update("[yellow]Initializing gateway...[/yellow]")
            # Initialize the gateway device
            self.molecuObj.ResetRackEx(InitMasterMode.IMMNoPostPing)

            while (self.molecuObj.AppState != Status.ST_Active):
                time.sleep(1)

        console.print("[bold green]✓ Gateway initialized successfully[/bold green]")

    def wake_up_sensors(self):
        """
        Sends a wake-up command to the sensors and waits for the enabled sensors' response. A successful response sets the sensor's status (molecuObj.Sensors[i].Status) to ST_Configured. Otherwise unreachable sensors, due to low battery or range, will have a status of ST_Error.
        After sensors are activated, checks and reports any housekeeping issues (low battery or low memory).

        Returns:
            None
        """
        with RichStatus("[yellow]Activating sensors...[/yellow]", spinner="dots", console=console) as status:
            self.molecuObj.TestConfiguration.TestType = TestMode.TT_RECORD
            self.molecuObj.ActivateSensors()

            while (self.molecuObj.AppState != Status.ST_Active):
                time.sleep(1)

            # Check if all of the sensors have been configured.
            configured_count = 0
            for sensor in list(self.molecuObj.Sensors)[:7]:
                    if sensor.Enabled:
                        sensor_id = f"{sensor.SensorID:04X}"
                        if str(sensor.Status) != 'ST_Configured':
                            console.print("⚠ Sensor [cyan]{}[/cyan] is enabled but could not be configured. Sensor unreachable (low battery, out of range, ...).".format(sensor_id), highlight=False)  
                        else:
                            console.print("✓ Sensor [cyan]{}[/cyan] configured successfully".format(sensor_id), highlight=False)
                            configured_count += 1

            if configured_count == 0:
                raise RuntimeError(
                    "No sensors responded. Verify that the sensor and rack IDs in "
                    f"{os.path.join(Moleculib_path, 'cfg', 'SensorIds.txt')} and "
                    f"{os.path.join(Moleculib_path, 'cfg', 'RackIds.txt')} "
                    "match the physical hardware, and that the sensors are powered on and within range."
                )

            self.molecuObj.SaveChannelData()
        console.print()  # Add blank line after spinner completes
        
        # Check housekeeping status after sensors are activated
        housekeeping_issues = self.check_housekeeping_status()
        if housekeeping_issues:
            console.print("[bold yellow]⚠ Housekeeping Warnings Detected:[/bold yellow]")
            for sensor_id, issue_type, value in housekeeping_issues:
                if issue_type == 'unreachable':
                    console.print(f"  • Sensor [cyan]{sensor_id}[/cyan]: Enabled but unreachable (low battery, out of range, ...).", highlight=False)
                elif issue_type == 'battery':
                    console.print(f"  • Sensor [cyan]{sensor_id}[/cyan]: Low battery level ({value})", highlight=False)
                elif issue_type == 'memory':
                    console.print(f"  • Sensor [cyan]{sensor_id}[/cyan]: Memory remaining below 10% ({value})", highlight=False)
            console.print()  # Add blank line
    
    def get_records(self):
        """
        Retrieves a list of the records from the database without printing.
        Oldest records first. The records are stored in the Molecu object and can be accessed through molecuObj.MeasurementList.items().
        Returns:
            list: A list of tuples, where each tuple contains the record ID and the corresponding measurement object (MolecuAPINetStd.db.RecordSensorData).
        """
        self.molecuObj.RecordsDBRefresh()

        # List of all the measurements on database
        measurements = self.molecuObj.MeasurementList.items()

        # use this for safety 
        self.molecuObj.EndSession()
        
        return measurements
    
    def records(self):
        """
        Retrieves a list of the records on database and displays them using a rich formatted table.
        Oldest records first. The records are stored in the Molecu object and can be accessed through molecuObj.MeasurementList.items().
        Returns:
            list: A list of tuples, where each tuple contains the record ID and the corresponding measurement object (MolecuAPINetStd.db.RecordSensorData).
        """
        measurements = self.get_records()

        # Create a rich table
        table = Table(title="Records")
        table.add_column("Id", style="cyan", no_wrap=True)
        table.add_column("Name", style="white", no_wrap=True)
        table.add_column("Date", style="white", no_wrap=True)
        table.add_column("Dur", style="white", justify="right", no_wrap=True)
        table.add_column("SR", style="white", justify="right", no_wrap=True)
        table.add_column("#S", style="white", justify="center", no_wrap=True)
        table.add_column("Status", style="white", no_wrap=True)
        table.add_column("FFT", style="white", no_wrap=True)
        table.add_column("Sync", style="white", no_wrap=True)
        table.add_column("RecFile", style="white")
        table.add_column("FFT File", style="white")

        # Populate the table with measurement data
        for id, measurement in measurements:
            # Get sensor info list
            sensors_info = list(measurement.SensorInfo) if measurement.SensorInfo else []
            num_sensors = len(sensors_info)
            
            # Get recording date - formatted as MM/dd/yyyy HH:mm:ss
            recording_date = measurement.RecordingDate.ToString("MM/dd/yyyy HH:mm:ss")
            
            # Get duration
            duration = str(measurement.Duration)
            
            # Get sampling rate
            sampling_rate = str(measurement.SamplingRate)
            
            # Get test name
            test_name = measurement.TestName
            
            # Get status (Success if all sensors have Success status, OnDisk if TestFileName exists, empty otherwise)
            if sensors_info and all(sensor.Status == "Success" for sensor in sensors_info):
                rec_status = "Success"
            elif measurement.TestFileName:
                rec_status = "OnDisk"
            else:
                rec_status = ""
            
            # Get first sensor for FFT and Sync status
            first_sensor = sensors_info[0] if sensors_info else None
            
            # Get FFT status - OnDisk if RecFile FFT exists, else check sensor FFT status
            if measurement.TestFileNameFFT:
                rec_status_fft = "OnDisk"
            elif first_sensor and first_sensor.FFTTestNumber > 0:
                rec_status_fft = "Sensor FFT"
            elif sensors_info:
                rec_status_fft = "No FFT"
            else:
                rec_status_fft = ""
            
            # Get sync status
            rec_sync_status = "On Sensor" if sensors_info else ""
            
            # Show path from logs folder, truncate common filename prefix
            test_file_name = ""
            if measurement.TestFileName:
                p = measurement.TestFileName
                logs_idx = p.find('logs' + os.sep)
                rel = p[logs_idx:] if logs_idx >= 0 else p
                d, b = os.path.dirname(rel), os.path.basename(rel)
                test_file_name = os.path.join(d, b[:15] + "…") if len(b) > 15 else rel
            
            test_file_name_fft = ""
            if measurement.TestFileNameFFT:
                p = measurement.TestFileNameFFT
                logs_idx = p.find('logs' + os.sep)
                rel = p[logs_idx:] if logs_idx >= 0 else p
                d, b = os.path.dirname(rel), os.path.basename(rel)
                test_file_name_fft = os.path.join(d, b[:15] + "…") if len(b) > 15 else rel
            
            table.add_row(
                str(id),
                test_name,
                recording_date,
                duration,
                sampling_rate,
                str(num_sensors),
                rec_status,
                rec_status_fft,
                rec_sync_status,
                test_file_name,
                test_file_name_fft
            )

        # Print the table
        console.print(table)

        return measurements
    
    def incomplete_recording_sensors(self, measurement):
        """
        Returns the ids of sensors that did not complete the recording. These sensors reported a single segment while the rest of the sensors have more, meaning they stopped recording and hold no data for this measurement.
        Args:
            measurement: The measurement object, accessed through the second member of the tuples in molecuObj.MeasurementList.items().
        Returns:
            list: Sensor ids with a single segment.
        """
        totals = []
        for sensorInfo in measurement.SensorInfo:
            s = self.molecuObj.Sensors.GetBySensorId(sensorInfo.SensorId)
            data = s.measurementTestData
            totals.append((s.SensorID, data.EndAddress - data.StartAddress + 1))

        # Sensors with 1 segment are only flagged if the others have recorded more than 1
        if not any(total > 1 for _, total in totals):
            return []
        return [sensor_id for sensor_id, total in totals if total == 1]

    def downloaded_percentages(self, measurement):
        """
        Retrieves the download progress for the measurement. Sensors that did not complete the recording are excluded (see incomplete_recording_sensors()).
        The measurement's SensorInfo holds the sensor ids. The sensor is accessed using molecuObj.Sensors.GetBySensorId() and the Sensor.measurementTestData.SegOk field is used in combination with Sensor.measurementTestData.SegTotalDownload to calculate the downloaded percentage. 
        Args:
            measurement: The measurement object for which to retrieve the download progress, accessed through the second member of the tuples in molecuObj.MeasurementList.items().
        Returns:
            list: A list of tuples, where each tuple contains the sensor ID and the corresponding download percentage.
        """

        recSensorInfo = list(measurement.SensorInfo)
        recSensorIDs = [sensorInfo.SensorId for sensorInfo in recSensorInfo]
        sensors = [self.molecuObj.Sensors.GetBySensorId(id) for id in recSensorIDs]
        skipped = self.incomplete_recording_sensors(measurement)

        percentages = []
        for s in sensors:
            if s.SensorID in skipped:
                continue
            segOk = s.measurementTestData.SegOk
            segDwld = s.measurementTestData.SegTotalDownload
            segTotal = s.measurementTestData.EndAddress - s.measurementTestData.StartAddress + 1
            completedRatio = segOk / (segTotal) * 100.0
            percentages.append((s.SensorID, completedRatio))
        return percentages

    def missing_segments(self, measurement):
        """
        Retrieves the number of segments remaining to be downloaded for each sensor in the measurement. Sensors that did not complete the recording are excluded (see incomplete_recording_sensors()).
        The measurement's SensorInfo holds the sensor ids. The sensor is accessed using molecuObj.Sensors.GetBySensorId() and the Sensor.measurementTestData.SegOk field is used in combination with Sensor.measurementTestData.SegTotalDownload to calculate the number of segments remaining.
        Args:
            measurement: The measurement object for which to retrieve the download progress, accessed through the second member of the tuples in molecuObj.MeasurementList.items().
        Returns:
            list: A list of tuples, where each tuple contains the sensor ID and the corresponding number
            of segments remaining to be downloaded.
        """
        recSensorInfo = list(measurement.SensorInfo)
        recSensorIDs = [sensorInfo.SensorId for sensorInfo in recSensorInfo]
        sensors = [self.molecuObj.Sensors.GetBySensorId(id) for id in recSensorIDs]
        skipped = self.incomplete_recording_sensors(measurement)

        segments = []
        for s in sensors:
            if s.SensorID in skipped:
                continue
            segOk = s.measurementTestData.SegOk
            segDwld = s.measurementTestData.SegTotalDownload
            segTotal = s.measurementTestData.EndAddress - s.measurementTestData.StartAddress + 1
            segsRemaining = segTotal - segOk
            segments.append((s.SensorID, segsRemaining))
        return segments

    def _create_progress_table(self, measurement):
        """
        Creates a table with progress bars for each sensor.
        Args:
            measurement: The measurement object being processed.
        Returns:
            table: A Rich Table object with sensor IDs and visual progress bars.
        """
        percentages = self.downloaded_percentages(measurement)
        segments = dict(self.missing_segments(measurement))
        
        BAR_WIDTH = 20

        table = Table(box=None, padding=(0, 1))
        table.add_column("Sensor", style="white", no_wrap=True)
        table.add_column("", width=BAR_WIDTH + 2, no_wrap=True)   # bar
        table.add_column("", justify="right", width=6, no_wrap=True)   # percentage
        table.add_column("Remaining", justify="right", width=9, no_wrap=True)
        
        for sensor_id, percentage in percentages:
            sensor_id_hex = f"{sensor_id:04X}"
            remaining = segments.get(sensor_id, 0)
            done = percentage == 100

            # Bar: green when complete, yellow while in progress
            bar_color = "green" if done else "white"
            filled = round(percentage / 100 * BAR_WIDTH)
            empty = BAR_WIDTH - filled
            bar = f"[on {bar_color}]{' ' * filled}[/on {bar_color}][on grey30]{' ' * empty}[/on grey30]"

            pct_str = f"[green]{percentage:.1f}%[/green]" if done else f"[grey70]{percentage:.1f}%[/grey70]"
            remaining_str = "[green]✓[/green]" if remaining == 0 else f"[grey50]{remaining}[/grey50]"
            sensor_id_display = f"[green]{sensor_id_hex}[/green]" if done else f"[cyan]{sensor_id_hex}[/cyan]"

            table.add_row(sensor_id_display, bar, pct_str, remaining_str)
        
        return table

    def _create_live_renderable(self, measurement, mode="Downloading"):
        """Creates a Group with a status spinner showing the mode and the progress table."""
        spinner = Spinner("dots", text=f"[yellow] {mode}...[/yellow]")
        table = self._create_progress_table(measurement)
        return Group(spinner, table)

    def download(self, measurement, FFT, live=None, mode_label="Downloading"):
        """
        Downloads the measurement data (timeseries or FFT) from the sensors. The measurement must have been selected using molecuObj.RefreshTestInfo() before calling this method. 

        Note:
        The user should check the downloaded segments and percentages using the downloaded_segments() and downloaded_percentages() methods, respectively and decide the best download mode accordingly. 
        
        There are two download modes:
        1. Serial transmission of all samples split into segments (molecuObj.StartDownload()). Requires one command to trigger. Making it faster for a large number of missing segments.
        2. Selected transission of missing segments (molecuObj.StartCorrection()). Requires one command per missing segment to trigger. Making it slower for a large number of missing segments.
        
        Args:
            measurement: The measurement object to download, accessed through the second member of the tuples in molecuObj.MeasurementList.items().
            FFT: A boolean indicating whether to download the FFT data (True) or the timeseries data (False).
        Returns:
            None
        """
        # Start the download
        self.molecuObj.StartDownload(measurement, FFT)
        
        # Wait for data to start flowing (remaining segments begin decreasing)
        initial_segments = sum(x[1] for x in self.missing_segments(measurement))
        data_flowing = False
        if live is None:
            with RichStatus("[yellow]Requesting data...[/yellow]", spinner="dots", console=console):
                timeout = 30
                while self.molecuObj.AppState != Status.ST_Active and timeout > 0:
                    time.sleep(0.1)
                    timeout -= 0.1
                    current_segments = sum(x[1] for x in self.missing_segments(measurement))
                    if current_segments < initial_segments:
                        data_flowing = True
                        break
        else:
            timeout = 30
            while self.molecuObj.AppState != Status.ST_Active and timeout > 0:
                time.sleep(0.1)
                timeout -= 0.1
                current_segments = sum(x[1] for x in self.missing_segments(measurement))
                live.update(self._create_live_renderable(measurement, "Requesting data"))
                if current_segments < initial_segments:
                    data_flowing = True
                    break
        
        if not data_flowing and self.molecuObj.AppState != Status.ST_Active:
            console.print("[yellow]⚠ No data received. Sensors may be unreachable (out of range, low battery, or shut down).[/yellow]")

        if live is None:
            # Display live progress table with spinner
            with Live(self._create_live_renderable(measurement, mode_label), console=console, refresh_per_second=10) as local_live:
                while self.molecuObj.AppState != Status.ST_Active:
                    time.sleep(0.1)
                    local_live.update(self._create_live_renderable(measurement, mode_label))

            console.print("[bold green]✓ Download finished[/bold green]")
        else:
            while self.molecuObj.AppState != Status.ST_Active:
                time.sleep(0.1)
                live.update(self._create_live_renderable(measurement, mode_label))

    def correct(self, measurement, live=None, mode_label="Correcting"):
        """
        Starts the correction process for the measurement. The measurement must have been selected using molecuObj.RefreshTestInfo() before calling this method.

        Note:
        The wireless communication layer is not offering reliable data transfer, meaning the download may not be complete. The user should check the downloaded segments and percentages using the downloaded_segments() and downloaded_percentages() methods, respectively and decide the best download mode accordingly.

        Args:
            measurement: The measurement object to correct, accessed through the second member of the tuples in molecuObj.MeasurementList.items().
        Returns:
            None
        """
        # Start the correction
        self.molecuObj.StartCorrection(measurement)
        
        # Wait for data to start flowing (remaining segments begin decreasing)
        initial_segments = sum(x[1] for x in self.missing_segments(measurement))
        data_flowing = False
        if live is None:
            with RichStatus("[yellow]Requesting data...[/yellow]", spinner="dots", console=console):
                timeout = 30
                while self.molecuObj.AppState != Status.ST_Active and timeout > 0:
                    time.sleep(0.1)
                    timeout -= 0.1
                    current_segments = sum(x[1] for x in self.missing_segments(measurement))
                    if current_segments < initial_segments:
                        data_flowing = True
                        break
        else:
            timeout = 30
            while self.molecuObj.AppState != Status.ST_Active and timeout > 0:
                time.sleep(0.1)
                timeout -= 0.1
                current_segments = sum(x[1] for x in self.missing_segments(measurement))
                live.update(self._create_live_renderable(measurement, "Requesting data"))
                if current_segments < initial_segments:
                    data_flowing = True
                    break
        
        if not data_flowing and self.molecuObj.AppState != Status.ST_Active:
            console.print("[yellow]⚠ No data received. Sensors may be unreachable (out of range, low battery, or shut down).[/yellow]")

        if live is None:
            # Display live progress table with spinner
            with Live(self._create_live_renderable(measurement, mode_label), console=console, refresh_per_second=10) as local_live:
                while self.molecuObj.AppState != Status.ST_Active:
                    time.sleep(0.1)
                    local_live.update(self._create_live_renderable(measurement, mode_label))

            console.print("[bold green]✓ Correction finished[/bold green]")
        else:
            while self.molecuObj.AppState != Status.ST_Active:
                time.sleep(0.1)
                live.update(self._create_live_renderable(measurement, mode_label))
        return 

    def complete_download_and_save(self, measurement, max_remaining_segments=400, FFT=False, max_combined_attempts=10):
        """ 
        Downloads the measurement data (timeseries or FFT) from the sensors and saves it to disk. Uses a combination of downloading and correcting the data until all sensors are at 100% or the maximum number of combined attempts is reached.
        The download strategy is as follows:

        1. Download the data using molecuObj.StartDownload() for the first time.
        2. Check the downloaded segments and percentages using downloaded_segments() and downloaded_percentages().
        3. If all sensors are at 100%, the download is complete.
        4. If all sensors have less than max_remaining_segments segments remaining, correct the data using molecuObj.StartCorrection().
        5. If any sensor has more than max_remaining_segments segments remaining, download the data using molecuObj.StartDownload() again.

        Args:
            measurement: The measurement object to download, accessed through the second member of the tuples in molecuObj.MeasurementList.items().
            max_remaining_segments: The maximum number of segments remaining for a sensor to be considered for correction. Default is 400.
            FFT: A boolean indicating whether to download the FFT data (True) or the timeseries data (False).
            max_combined_attempts: The maximum number of combined attempts to download and correct the data. Default is 6.

        Returns:
            None
        Raises:
            Warning: If the download is not completed successfully, a warning is raised indicating that some sensors have missing segments. Try increasing the number of attempts through the max_combined_attempts argument.
        """

        # Select the measurement
        self.molecuObj.RefreshTestInfo(measurement, FFT)

        for sensor_id in self.incomplete_recording_sensors(measurement):
            console.print(f"[yellow]⚠ Sensor {sensor_id:04X} did not complete the recording (1 segment) and has no data from this recording.[/yellow]")

        download_attempts = 0
        correction_attempts = 0

        # Keep one live progress table for the whole strategy run.
        with Live(self._create_live_renderable(measurement, "Preparing transfer"), console=console, refresh_per_second=10) as live:
            # Initial Download
            download_attempts += 1
            self.download(measurement, FFT, live=live, mode_label=f"Downloading [#{download_attempts}]")

            failed_to_reduce_missing_segments = 0
            total_missing_segments = sum([x[1] for x in self.missing_segments(measurement)])

            for i in range(max_combined_attempts):
                #Stop downloading when all sensors are at 100%
                if all([x[1] == 100 for x in self.downloaded_percentages(measurement)]):
                    console.print("[bold green]✓ Download completed[/bold green]")
                    break

                # Attempt a correction if all have less than segs remaining, otherwise download
                if all([(x[1] < max_remaining_segments) or (x[1] == 0) for x in self.missing_segments(measurement)]):
                    correction_attempts += 1
                    self.correct(measurement, live=live, mode_label=f"Correcting [#{correction_attempts}]")

                    # Save the measurement to disk at each correction attempt
                    gtype = ExportGraphType.GT_FFT if FFT else ExportGraphType.GT_RECORD
                    self.molecuObj.ExportDataToDisk(measurement, gtype)
                    
                    current_missing_segments = sum([x[1] for x in self.missing_segments(measurement)])
                    if current_missing_segments < total_missing_segments:
                        total_missing_segments = current_missing_segments
                    else:
                        failed_to_reduce_missing_segments += 1 
                        console.print(f"[yellow]Failed to reduce missing segments count. Current: {current_missing_segments}, Previous: {total_missing_segments}[/yellow]")
                    if failed_to_reduce_missing_segments >= 10:
                        console.print(f"[yellow]Stopping further correction attempts, failed to reduce ({failed_to_reduce_missing_segments}) times.[/yellow]")
                        break
                else:
                    download_attempts += 1
                    self.download(measurement, FFT, live=live, mode_label=f"Downloading [#{download_attempts}]")

        # Save the measurement to disk
        gtype = ExportGraphType.GT_FFT if FFT else ExportGraphType.GT_RECORD
        self.molecuObj.ExportDataToDisk(measurement, gtype)

        # Warn about incomplete downloads
        completed = True
        for segments in self.missing_segments(measurement):
            if segments[1] != 0:
                console.print(f"[yellow]⚠ Incomplete download for sensor {hex(segments[0])[-2:].upper()} - remaining segments: {segments[1]}[/yellow]")
                completed = False

        if completed:
            console.print("[bold green]✓ All sensors downloaded successfully[/bold green]")
        else:
            raise Warning("Incomplete download. Sensors with missing segments. The wireless transmission might be hindered by distance, obstacles or interference. Try increasing the number of attempts by modifying the download strategy.")
        
        return

    def downloadMeasurements(self, ids=[0], N=0, max_remaining_segments=400, FFT=False):
        """
        Downloads the last N measurements from the database and saves them to disk using the complete_download_and_save() method.

        Args:
            ids: Measurement IDs to download in a list.
            N: The number of measurements to download and save.
            max_remaining_segments: The maximum number of segments remaining for a sensor to be considered for correction. Default is 400.
            FFT: A boolean indicating whether to download the FFT data (True) or the timeseries data (False).
        Returns:
            None
        """

        if N != 0:
            # Download latest N measurements
            for i in range(N):
                self.molecuObj.RecordsDBRefresh()

                # List of all the measurements on database
                measurements = self.molecuObj.MeasurementList.items()[:]

                id, measurement = measurements[-(i+1)]

                console.print(f"\n[bold]({i+1}/{N})[/bold] [cyan]{measurement.TestName}[/cyan] (id:{id})", highlight=False)
                console.rule(style="dim")
                self.complete_download_and_save(measurement, max_remaining_segments, FFT)
                console.print(f"[bold green]✓ ({i+1}/{N}) Complete[/bold green]")

                self.molecuObj.EndSession()    
        else:
            for i, id in enumerate(ids):
                self.molecuObj.RecordsDBRefresh()

                # List of all the measurements on database
                measurements = self.molecuObj.MeasurementList.items()[:]

                id, measurement = measurements[id-1]

                console.print(f"\n[bold]({i+1}/{len(ids)})[/bold] [cyan]{measurement.TestName}[/cyan] (id:{id})", highlight=False)
                console.rule(style="dim")
                self.complete_download_and_save(measurement, max_remaining_segments, FFT)
                console.print(f"[bold green]✓ ({i+1}/{len(ids)}) Complete[/bold green]")

                self.molecuObj.EndSession()  

        return
    
    def measurement_sensors(self, measurement):
        """
        Retrieves the sensors associated with a given measurement. The measurement's SensorInfo holds the sensor ids. The sensor is accessed using molecuObj.Sensors.GetBySensorId().
        Args:
            measurement: The measurement object for which to retrieve the sensors, accessed through the second member of
            the tuples in molecuObj.MeasurementList.items().
        Returns:
            list: A list of sensor objects (MolecuAPINetStd.Sensor) associated with the measurement.
        """

        # Returns the measurement's sensors as a list
        recSensorInfo = list(measurement.SensorInfo)
        recSensorIDs = [sensorInfo.SensorId for sensorInfo in recSensorInfo]
        sensors = [self.molecuObj.Sensors.GetBySensorId(id) for id in recSensorIDs]
        return sensors

    def load_timeseries(self, recordId):
        """
        Loads the measurement data for a given record ID. The data is loaded from the uff file and returned as a numpy array. The shape of the array is (num_sensors, num_samples, 3), where num_sensors is the number of sensors in the measurement, num_samples is the number of samples per sensor, and 3 represents the x, y, z axes.
        Args:
            recordId: The ID of the record to load.
        Returns:
            tuple: (data_load, sensors) A tuple containing the measurement data as a numpy array and the list of sensors associated with the measurement.
            The numpy array has the shape (num_sensors, num_samples, 3).
        """
        np = _ensure_numpy()

        # Returns the measurement data as a numpy array. The shape is (num_sensors, num_samples, 3)

        measurement = self.select_record(recordId)

        recording_date = measurement.RecordingDate.ToString("MM/dd/yyyy HH:mm:ss")
        print(f'{recording_date} {measurement.TestFileName}')

        # Load the time series from the uff file
        self.molecuObj.ImporttDataFromDisk(measurement, ExportGraphType.GT_RECORD)

        # Get the measurement's sensors
        sensors = self.measurement_sensors(measurement)

        # Retrieve the Record Buffers
        bufferPointers = []
        recLen = measurement.SamplingRate*measurement.Duration

        for sensor in sensors:
            dataBuffer = self.molecuObj.GetRecordBuffer(sensor.SensorID)
            bufferPointers.append(dataBuffer.ToInt64()) 

        # Create a list to hold deeparray_list for each sensor
        all_deeparray_lists = []

        for data_buffer in bufferPointers:
            # Allocate a Python array to hold the copied data for the current sensor
            deeparray = (ctypes.c_short * (recLen * 3))()

            # Copy data from the unmanaged buffer to the Python array
            ctypes.memmove(deeparray, data_buffer, ctypes.sizeof(deeparray))

            # Convert the ctypes array to a Python list
            deeparray_list = list(deeparray)

            # Append the deeparray_list to the main list
            all_deeparray_lists.append(deeparray_list)
        
        data_load = np.array(all_deeparray_lists, dtype=np.float32)

        data_load = data_load.reshape((len(data_load),len(data_load[0])//3, 3))

        # divide x, y, z axis with sensitivities for each sensor
        for i, sensor in enumerate(sensors):
            data_load[i, :, 0] = data_load[i, :, 0] * 9.81 / sensor.housekeepingMemory.SX
            data_load[i, :, 1] = data_load[i, :, 1] * 9.81 / sensor.housekeepingMemory.SY
            data_load[i, :, 2] = data_load[i, :, 2] * 9.81 / sensor.housekeepingMemory.SZ

        return data_load, sensors
    
    def load_FFT(self, recordId):
        """
        Loads the measurement data for a given record ID. The data is loaded from the uff file and returned as a numpy array. The shape of the array is (num_sensors, num_samples, 3), where num_sensors is the number of sensors in the measurement, num_samples is the number of samples per sensor, and 3 represents the x, y, z axes.
        Args:
            recordId: The ID of the record to load.
        Returns:
            tuple: (data_load, sensors) A tuple containing the measurement data as a numpy array and the list of sensors associated with the measurement.
            The numpy array has the shape (num_sensors, num_samples, 3).
        """
        np = _ensure_numpy()

        x = np.arange(0, 4097)

        # Returns the measurement data as a numpy array. The shape is (num_sensors, num_samples, 3)

        measurement = self.select_record(recordId, FFT=True)

        recording_date = measurement.RecordingDate.ToString("MM/dd/yyyy HH:mm:ss")
        print(f'{recording_date} {measurement.TestFileName}')

        # Load the time series from the uff file
        self.molecuObj.ImporttDataFromDisk(measurement, ExportGraphType.GT_FFT)

        # Get the measurement's sensors
        sensors = self.measurement_sensors(measurement)

        # Retrieve the Record Buffers
        bufferPointers = []
        recLen = measurement.SamplingRate*measurement.Duration

        for sensor in sensors:
            dataBuffer = self.molecuObj.GetRecordFFTBuffer(sensor.SensorID)
            bufferPointers.append(dataBuffer.ToInt64()) 

        # Create a list to hold deeparray_list for each sensor
        all_deeparray_lists = []

        for data_buffer in bufferPointers:
            # Allocate a Python array to hold the copied data for the current sensor
            deeparray = (ctypes.c_float * (recLen * 3))()

            # Copy data from the unmanaged buffer to the Python array
            ctypes.memmove(deeparray, data_buffer, ctypes.sizeof(deeparray))

            # Convert the ctypes array to a Python list
            deeparray_list = list(deeparray)

            # Append the deeparray_list to the main list
            all_deeparray_lists.append(deeparray_list)
        
        data_load = np.array(all_deeparray_lists)

        data_load = data_load.reshape((len(data_load),len(data_load[0])//3, 3))

        x = x * (measurement.SamplingRate / (8 * 1024))

        # Keep only the first len(x) samples
        data_load = data_load[:, :len(x), :]

        # divide x, y, z axis with sensitivities for each sensor
        for i, sensor in enumerate(sensors):
            data_load[i, :, 0] = data_load[i, :, 0] / sensor.housekeepingMemory.SX
            data_load[i, :, 1] = data_load[i, :, 1] / sensor.housekeepingMemory.SY
            data_load[i, :, 2] = data_load[i, :, 2] / sensor.housekeepingMemory.SZ

        return x, data_load, sensors
    
    def save_timeseries_to_csv(self, recordId, filename):
        """
        Saves the measurement data for a given record ID to a CSV file. The data is loaded using the load_measurement() method and saved to a CSV file in the output directory.
        Args:
            recordId: The ID of the record to load and save.
            filename: The name of the CSV file to save the data to.
        Returns:
            None
        """
        pd = _ensure_pandas()

        # Create output folder if it doesn't exist
        if not os.path.exists(output_path):
            os.makedirs(output_path)

        # Save the measurement data to a CSV file

        data_load, sensors = self.load_timeseries(recordId)
        sensorIDs = [sensor.SensorID for sensor in sensors]

        data_df = pd.DataFrame()

        for i, (data, sensorID) in enumerate(zip(data_load, sensorIDs)):
            cols = ["x", "y", "z"]
            cols = [f"{hex(sensorID)[-2:].upper()} {col}" for col in cols]
            sensor_data = pd.DataFrame(data, columns=cols)
            data_df = pd.concat([data_df, sensor_data], axis=1)

        data_df.index.name='sample'   

        filename = os.path.join(output_path, filename)
        data_df.to_csv(filename)
    
    def plot_timeseries_matplotlib(self, recordId, filename=None):
        """
        Plots the timeseries of the measurement for a given record ID using Matplotlib. The data is loaded using the load_measurement() method and plotted for each sensor in separate subplots. The figure can be saved to a file if a filename is provided.
        Args:
            recordId: The ID of the record to load and plot.
            filename: The name of the file to save the plot to. If None, the plot is not saved.
        Returns:
            fig: The Matplotlib figure object containing the plotted timeseries data.
        """
        plt = _ensure_matplotlib()

        # Plot the timeseries of the measurement and optionally save the figure

        measurement = self.select_record(recordId)
        print(f'{measurement.RecordingDate} {measurement.TestFileName}')

        data_load, sensors = self.load_timeseries(recordId)
        sensorIDs = [sensor.SensorID for sensor in sensors]

        fig, ax = plt.subplots((data_load.shape[0]), figsize=(36,36))
        for i, (data, sensorID) in enumerate(zip(data_load, sensorIDs)):
            ax[i].set_prop_cycle('color', ('red' ,'green', 'blue'))
            ax[i].plot(data)
            ax[i].set_title(f"ID: {hex(sensorID)[-2:].upper()}")
            ax[i].set_ylabel("m/s^2")
            ax[i].set_xlabel("Count")

        plt.show()

        if filename is not None:
            filename = os.path.join(output_path, filename)
            fig.savefig(filename)
        return fig
    
    def plot_FFT_plotly(self, recordId):
        """
        Plots the timeseries of the measurement for a given record ID using Plotly. The data is loaded using the load_measurement() method and plotted for each sensor in separate subplots. The figure is displayed in the browser.
        Args:
            recordId: The ID of the record to load and plot.
        Returns:
            fig: The Plotly figure object containing the plotted timeseries data.
        """

        # Plot the timeseries of the measurement and optionally save the figure
        measurement = self.select_record(recordId)
        print(f'{measurement.RecordingDate} {measurement.TestFileName}')

        x, data_load, sensors = self.load_FFT(recordId)
        sensorIDs = [sensor.SensorID for sensor in sensors]

        # Plotly timeseries
        from plotly.subplots import make_subplots
        import plotly.graph_objects as go

        TestName = measurement.TestName

        fig = make_subplots(rows=7, cols=1,
                            subplot_titles=[f"ID: {hex(sensorID)[-2:].upper()}" for sensorID in sensorIDs],
                            vertical_spacing=0.02)

        for i, (data, sensorID) in enumerate(zip(data_load, sensorIDs)):
            fig.append_trace(go.Scatter(
                            x=x,
                            name='x',
                            y=data[:, 0],
                            line = dict(
                            color = ('red'))
                            ), 
                            row=i+1, col=1)
            fig.append_trace(go.Scatter(
                            x=x,
                            name='y',
                            y=data[:, 1],
                                line = dict(
                                color = ('green'))
                            ), 
                            row=i+1, col=1)
            fig.append_trace(go.Scatter(
                            x=x,
                            name='z',
                            y=data[:, 2],
                                line = dict(
                                color = ('blue'))
                            ), 
                            row=i+1, col=1)
            fig.update_xaxes(title_text="Frequency (Hz)", row=i+1, col=1)
            fig.update_yaxes(title_text="m/s^2", type="log", row=i+1, col=1)

        fig.update_layout(height=7*600, width=3*600, title_text=f"FFT: {TestName}", showlegend = False)
        fig.show()

        return fig
    
    def plot_FFT_matplotlib(self, recordId, filename=None):
        """
        Plots the FFT of the measurement for a given record ID using Matplotlib. The data is loaded using the load_FFT() method and plotted for each sensor in separate subplots. The figure can be saved to a file if a filename is provided.
        Args:
            recordId: The ID of the record to load and plot.
            filename: The name of the file to save the plot to. If None, the plot is not saved.
        Returns:
            fig: The Matplotlib figure object containing the plotted FFT data.
        """
        plt = _ensure_matplotlib()

        # Plot the FFT of the measurement and optionally save the figure

        measurement = self.select_record(recordId)
        print(f'{measurement.RecordingDate} {measurement.TestFileName}')

        x, data_load, sensors = self.load_FFT(recordId)
        sensorIDs = [sensor.SensorID for sensor in sensors]

        fig, ax = plt.subplots((data_load.shape[0]), figsize=(36,36))
        for i, (data, sensorID) in enumerate(zip(data_load, sensorIDs)):
            ax[i].set_prop_cycle('color', ('red' ,'green', 'blue'))
            for j in range(data.shape[1]):
                ax[i].plot(x, data[:, j])
            ax[i].set_title(f"ID: {hex(sensorID)[-2:].upper()}")
            ax[i].set_ylabel("m/s^2")
            ax[i].set_xlabel("Frequency (Hz)")
            ax[i].set_yscale('log')
            ax[i].grid(True)
            ax[i].set_xlim([x[2], x[-1]])
            ax[i].set_ylim([min(data[2:, :].flatten())*0.5, max(data[2:, :].flatten())*2])
  
        plt.show()

        if filename is not None:
            filename = os.path.join(output_path, filename)
            fig.savefig(filename)

        return fig

    def plot_timeseries_plotly(self, recordId):
        """
        Plots the timeseries of the measurement for a given record ID using Plotly. The data is loaded using the load_measurement() method and plotted for each sensor in separate subplots. The figure is displayed in the browser.
        Args:
            recordId: The ID of the record to load and plot.
        Returns:
            fig: The Plotly figure object containing the plotted timeseries data.
        """

        # Plot the timeseries of the measurement and optionally save the figure
        measurement = self.select_record(recordId)
        print(f'{measurement.RecordingDate} {measurement.TestFileName}')

        data_load, sensors = self.load_timeseries(recordId)
        sensorIDs = [sensor.SensorID for sensor in sensors]

        # Plotly timeseries
        from plotly.subplots import make_subplots
        import plotly.graph_objects as go

        TestName = measurement.TestName

        fig = make_subplots(rows=7, cols=1,
                            subplot_titles=[f"ID: {hex(sensorID)[-2:].upper()}" for sensorID in sensorIDs],
                            vertical_spacing=0.02)

        for i, (data, sensorID) in enumerate(zip(data_load, sensorIDs)):
            fig.append_trace(go.Scatter(
                            x=np.arange(data.shape[0]),
                            name='x',
                            y=data[:, 0],
                            line = dict(
                            color = ('red'))
                            ), 
                            row=i+1, col=1)
            fig.append_trace(go.Scatter(
                            x=np.arange(data.shape[0]),
                            name='y',
                            y=data[:, 1],
                                line = dict(
                                color = ('green'))
                            ), 
                            row=i+1, col=1)
            fig.append_trace(go.Scatter(
                            x=np.arange(data.shape[0]),
                            name='z',
                            y=data[:, 2],
                                line = dict(
                                color = ('blue'))
                            ), 
                            row=i+1, col=1)
            fig.update_xaxes(title_text="Count", row=i+1, col=1)
            fig.update_yaxes(title_text="m/s^2", row=i+1, col=1)

        fig.update_layout(height=7*600, width=3*600, title_text=f"Timeseries: {TestName}", showlegend = False)
        fig.show()

        return fig
    
    def sensor_state(self):
        """
        Retrieves the state of the enabled sensors. The state is determined by the SensorID and the Enabled and Status fields of each sensor in the molecuObj.Sensors list.

        Note:
        The SDK can mark a sensor as Disabled (sensor.Enabled == False). In this case it will not be included in the recorded measurements. It will also not download the data from the sensor, even if it was enabled during the measurement. Making it possible to download only a subset of the sensors in a measurement for faster download times.
        Returns:
            list: A list of tuples, where each tuple contains the sensor ID (as a hexadecimal string) and the corresponding state (Enabled and Status).
        """

        # Returns the status of the enabled sensors.
        status = []
        print('SensorId', 'Enabled', 'Status')
        for sensor in list(self.molecuObj.Sensors)[:7]:
            status.append((f"{sensor.SensorID:04X}", sensor.Status))
            print(f"{sensor.SensorID:04X}", sensor.Enabled, sensor.Status)

        return status
    
    def set_enabled_sensors(self, sensorIDs):
        """
        Sets the enabled state of the sensors based on the provided sensor IDs. The sensor IDs should
        be provided as a list of hexadecimal strings (e.g., ['101', '102', ...]). The method iterates through the sensors and enables or disables them based on the provided IDs.
        Args:
            sensorIDs: A list of hexadecimal strings representing the sensor IDs to be enabled.
        Returns:
            None
        """

        # Enable the sensors with the given sensor IDs
        for sensor in list(self.molecuObj.Sensors)[:7]:
            if f"{sensor.SensorID:04X}" in sensorIDs:
                sensor.Enabled = True
            else:
                sensor.Enabled = False

        self.molecuObj.SaveChannelData()

    def enable_all_sensors(self):
        """
        Enables all sensors by setting the Enabled field of each sensor in the molecuObj.Sensors list to True. This method allows all sensors to be included in the recorded measurements and downloaded data.
        Returns:
            None
        """

        # Enable all sensors
        for sensor in list(self.molecuObj.Sensors)[:7]:
            sensor.Enabled = True

        self.molecuObj.SaveChannelData()
    
    def arm(self, samplingFrequency, duration, autoFFT, testName="Untitled"):
        """
        Arms the sensors for measurement with the specified parameters. The method sets the measurement parameters, configures the ADC settings based on the sampling frequency, and communicates the parameters to the sensors. It waits until all sensors are configured and armed before proceeding. After this the sensors are synchronised and ready to record data.
        Args:
            samplingFrequency: The sampling frequency for the measurement.
            duration: The duration of the measurement in seconds.
            autoFFT: A boolean indicating whether to automatically compute the FFT (True) or not (False).
            testName: The name of the test for the measurement.
        Returns:
            None. Returns early without arming if an enabled sensor lacks enough free flash memory (see warning printed).
        Raises:
            ValueError: If the sampling frequency is not one of the supported values (512, 1024, 2048, 4096).
            Exception: If the sensors fail to arm after the configuration.

        """

        # Configure and Arm the sensors for measurement

        # Setting the measurement parameters
        self.molecuObj.TestConfiguration.AutoFFT = autoFFT
        self.molecuObj.TestConfiguration.Duration = duration
        self.molecuObj.TestConfiguration.SamplingFrequency = samplingFrequency
        self.molecuObj.TestConfiguration.TestName = testName

        # Set CL, CK values (ADC configuration)
        if samplingFrequency == 512:
            self.molecuObj.TestConfiguration.CL = 32
            self.molecuObj.TestConfiguration.CK = 1
        elif samplingFrequency == 1024:
            self.molecuObj.TestConfiguration.CL = 33
            self.molecuObj.TestConfiguration.CK = 1
        elif samplingFrequency == 2048:
            self.molecuObj.TestConfiguration.CL = 34
            self.molecuObj.TestConfiguration.CK = 1
        elif samplingFrequency == 4096:
            self.molecuObj.TestConfiguration.CL = 36
            self.molecuObj.TestConfiguration.CK = 1
        else:
            raise ValueError("Invalid sampling frequency.")

        # Warn and abort if the recording won't fit in a sensor's remaining flash memory.
        # FFT doesn't measurably add to this - battery-profile testing showed record-stage
        # MemoryRemaining dropped by about the same amount with and without autoFFT.
        required_bits = samplingFrequency * duration * BITS_PER_SAMPLE_XYZ
        insufficient_sensors = []
        for sensor in list(self.molecuObj.Sensors)[:7]:
            if sensor.Enabled:
                capacity_bits = FLASH_SIZE_BITS.get(sensor.housekeepingMemory.FlashSize)
                if capacity_bits is None:
                    continue
                required_percent = required_bits / capacity_bits * 100.0
                if required_percent > sensor.housekeepingMemory.MemoryRemaining:
                    insufficient_sensors.append((
                        f"{sensor.SensorID:04X}", required_percent, sensor.housekeepingMemory.MemoryRemaining
                    ))

        if insufficient_sensors:
            console.print("[bold yellow]⚠ Not enough memory for this recording on:[/bold yellow]")
            for sensor_id, required_percent, free_percent in insufficient_sensors:
                console.print(
                    f"  • Sensor [cyan]{sensor_id}[/cyan]: needs ~{required_percent:.1f}%, only {free_percent:.0f}% free",
                    highlight=False
                )
            console.print(
                "[yellow]Recording without enough memory discards ALL recordings on the sensor, including the one "
                "that overflows it. Download any recordings you still need, then erase the sensor's memory "
                "(erase_sensors_memory()) before arming again.[/yellow]",
                highlight=False
            )
            return
        
        # Communicating the parameters to the sensors with status updates
        with RichStatus("[yellow]Configuring sensors...[/yellow]", spinner="dots", console=console) as status:
            self.molecuObj.InitSensors()
            
            # Wait for configuration to complete
            while (self.molecuObj.AppState != Status.ST_Active):
                status.update(f"[yellow]Configuring sensors...[/yellow]")
                time.sleep(1)

        console.print("[bold green]✓ Sensors configured successfully[/bold green]")
        
        # Arm the sensors with status updates
        with RichStatus("[yellow]Arming sensors...[/yellow]", spinner="dots", console=console) as status:
            self.molecuObj.Arm()
            
            # Wait for arming to complete
            while (self.molecuObj.AppState != Status.ST_Armed):
                status.update(f"[yellow]Arming sensors...[/yellow]")
                time.sleep(1)

        if self.molecuObj.AppState != Status.ST_Armed:
            raise Exception("Failed to arm the sensors.")
        
        console.print("[bold green]✓ Sensors armed successfully[/bold green]")

    def record(self):
        """
        Starts the measurement by sending a command to the sensors to begin recording data. The method checks the application state to ensure that the sensors are armed before starting the measurement. It waits until the application state changes to ST_Active, indicating that the measurement and FFT calculation is complete. After recording, checks the status of all enabled sensors and reports any that failed to respond.
        Raises:
            Exception: If the application state is not ST_Armed when attempting to start the measurement.
        Returns:
            None
        """

        # Start the measurement 
        if self.molecuObj.AppState != Status.ST_Armed:
            raise Exception("App state is not 'Armed'. Measurement cannot start.")

        # Get the duration and FFT settings from test configuration
        duration = self.molecuObj.TestConfiguration.Duration
        auto_fft = self.molecuObj.TestConfiguration.AutoFFT
        
        self.molecuObj.StartMeasurement()
        
        # Create a progress bar counting up to the duration
        dur_mm, dur_ss = divmod(int(duration), 60)
        dur_str = f"{dur_mm:02d}:{dur_ss:02d}"
        with Progress(
            TextColumn("[cyan]Recording...[/cyan]"),
            BarColumn(complete_style="yellow", finished_style="bold green"),
            TextColumn("[grey50]{task.fields[elapsed_str]}/{task.fields[total_str]}[/grey50]"),
            TextColumn("[grey50]{task.percentage:>3.0f}%[/grey50]"),
            console=console
        ) as progress:
            task = progress.add_task("recording", total=duration, elapsed_str="00:00", total_str=dur_str)
            
            elapsed = 0
            while elapsed < duration and self.molecuObj.AppState != Status.ST_Active:
                time.sleep(1)
                elapsed += 1
                el_mm, el_ss = divmod(elapsed, 60)
                progress.update(task, completed=elapsed, elapsed_str=f"{el_mm:02d}:{el_ss:02d}")
        
        console.print("[bold green]✓ Recording completed[/bold green]")
        
        # If FFT is enabled, show spinner while calculating FFT
        if auto_fft:
            # Calculate FFT time based on sampling frequency
            # For 4096 Hz, FFT takes approximately half the duration
            sampling_freq = self.molecuObj.TestConfiguration.SamplingFrequency
            fft_time = (duration / 2.0) * (sampling_freq / 4096.0)
            
            with RichStatus("[yellow]Calculating FFT...[/yellow]", spinner="dots", console=console) as status:
                elapsed_fft = 0
                while elapsed_fft < fft_time and self.molecuObj.AppState != Status.ST_Active:
                    time.sleep(1)
                    elapsed_fft += 1
        
            console.print("[bold green]✓ FFT calculation completed[/bold green]")
        
        # Wait for sensor responses to gateway (AppState returns to ST_Active)
        console.print()  # Blank line for readability
        with RichStatus("[cyan]Awaiting sensor responses...[/cyan]", spinner="dots", console=console) as status:
            while self.molecuObj.AppState != Status.ST_Active:
                time.sleep(0.5)
        
        # Check each sensor's status after recording
        sensors_with_issues = []
        for sensor in list(self.molecuObj.Sensors)[:7]:
            if sensor.Enabled:
                sensor_id = f"{sensor.SensorID:04X}"
                # After recording completes, sensors should return to a "ready" state (ST_Configured or ST_Active)
                # If they don't respond, their Status will indicate an error or unexpected state
                if str(sensor.Status) not in ['ST_Configured', 'ST_Active']:
                    sensors_with_issues.append((sensor_id, str(sensor.Status)))
        
        # Report sensor status results
        console.print()  # Blank line for readability
        if sensors_with_issues:
            for sensor_id, status_str in sensors_with_issues:
                console.print(f"[yellow]⚠ Sensor {sensor_id}:[/yellow] No response detected (Status: {status_str}). Sensor may be out of range, low battery, or shut down. Data from this recording is still available for download.", highlight=False)
        else:
            console.print("[bold green]✓ All sensors responded successfully[/bold green]")

    def disarm(self):
        """
        Disarms the sensors and stops the measurement. The method sends a command to disarm the sensors and waits until the application state changes to ST_Active, indicating that the disarm operation is complete.
        Returns:
            None
        """

        self.molecuObj.DisArm()

        while (self.molecuObj.AppState != Status.ST_Active):
            time.sleep(3)

    def update_housekeeping(self):
        """
        Updates the housekeeping information of the sensors by sending a command to retrieve the latest housekeeping data.
        The method checks the application state to ensure that the sensors are active before retrieving the housekeeping information. It waits until the application state changes to ST_Active, indicating that the housekeeping data has been successfully retrieved.
        Returns:
            None
        """

        # Get Housekeeping information from the sensors
        self.molecuObj.GetHouseKeepingInfo()

        with RichStatus("[yellow]Updating housekeeping data...[/yellow]", spinner="dots", console=console):
            while (self.molecuObj.AppState != Status.ST_Active):
                time.sleep(0.1)

        self.molecuObj.SaveChannelData()

    def update_recordings_count(self):
        """
        Updates the number of total saved recordings from sensors by sending a command to retrieve the latest value.
        The method checks the application state to ensure that the sensors are active before retrieving the housekeeping information. It waits until the application state changes to ST_Active, indicating that the recordings count has been retrieved.
        Returns:
            None
        """
        # Get the number of total saved recordings from the sensors
        self.molecuObj.GetTestCountAll()

        while (self.molecuObj.AppState != Status.ST_Active):
            time.sleep(0.1)

        self.molecuObj.SaveChannelData()

    def check_housekeeping_status(self):
        """
        Checks the housekeeping status of all enabled sensors and returns a list of issues found.
        Issues include: low battery or memory remaining less than 10%.
        Returns:
            list: A list of tuples (sensor_id, issue_type, value) where issue_type is 'battery' or 'memory'
        """
        issues = []
        for sensor in list(self.molecuObj.Sensors)[:7]:
            if sensor.Enabled:
                sensor_id = f"{sensor.SensorID:04X}"

                # Unreachable sensors report meaningless (zeroed) battery/memory values - flag separately
                if str(sensor.Status) != 'ST_Configured':
                    issues.append((sensor_id, 'unreachable', None))
                    continue

                battery_level = sensor.housekeepingMemory.BatteryLevel
                memory_remaining = sensor.housekeepingMemory.MemoryRemaining
                
                # Check for low battery (below 15%)
                if battery_level < 15:
                    issues.append((sensor_id, 'battery', f"{battery_level:.1f}"))
                
                # Check for memory below 10%
                if memory_remaining < 10:
                    issues.append((sensor_id, 'memory', f"{memory_remaining:.1f}%"))
        
        return issues

    def print_housekeeping(self):
        """
        Prints the housekeeping information of the enabled sensors, including sensitivity, recordings count, memory remaining, battery
        level, battery voltage, and temperature. Highlights sensors with low battery (status not 'Good'/'OK') or memory remaining below 10%.
        The method iterates through the sensors and retrieves the housekeeping memory information for each enabled sensor.
        Returns:
            None
        """

        # Update recordings count before displaying
        self.update_recordings_count()

        # Create a rich table
        table = Table(title="Housekeeping Information")
        table.add_column("Sensor ID", style="white")
        table.add_column("Sensitivity xyz", style="white", justify="right")
        table.add_column("Recordings", style="white", justify="right")
        table.add_column("Memory Free (%)", style="white", justify="right")
        table.add_column("Battery Level", style="white")
        table.add_column("Battery (mV)", style="white", justify="right")
        table.add_column("Temperature (°C)", style="white", justify="right")
        table.add_column("Memory", style="white", justify="right")

        # Track sensors with issues for summary at the end
        sensors_with_issues = []

        # Access the housekeeping information of the sensors
        for sensor in list(self.molecuObj.Sensors)[:7]:
                if sensor.Enabled:
                    sensor_id = f"{sensor.SensorID:04X}"
                    battery_level = sensor.housekeepingMemory.BatteryLevel
                    memory_remaining = sensor.housekeepingMemory.MemoryRemaining
                    flash_size_raw = sensor.housekeepingMemory.FlashSize
                    flash_size_label = FLASH_SIZE_GB.get(flash_size_raw, "N/A")

                    # Unreachable sensors report meaningless (zeroed) values - highlight the whole row instead
                    if str(sensor.Status) != 'ST_Configured':
                        sensors_with_issues.append((sensor_id, "Enabled but unreachable (low battery, out of range, ...)."))
                        table.add_row(
                            f"[yellow]{sensor_id}[/yellow]",
                            f"[yellow]{sensor.housekeepingMemory.SX}, {sensor.housekeepingMemory.SY}, {sensor.housekeepingMemory.SZ}[/yellow]",
                            f"[yellow]{sensor.RecordingsCount}[/yellow]",
                            f"[yellow]{memory_remaining:3.0f}[/yellow]",
                            f"[yellow]{battery_level:.1f}[/yellow]",
                            f"[yellow]{sensor.housekeepingMemory.BatteryVoltage:.2f}[/yellow]",
                            f"[yellow]{sensor.housekeepingMemory.Temperature:.2f}[/yellow]",
                            f"[yellow]{flash_size_label}[/yellow]",
                        )
                        continue

                    # Color code battery and memory columns based on warnings
                    battery_color = "yellow" if battery_level < 15 else "white"
                    memory_color = "yellow" if memory_remaining < 10 else "white"
                    
                    # Track issues for summary
                    if battery_color == "yellow" or memory_color == "yellow":
                        issue_parts = []
                        if battery_color == "yellow":
                            issue_parts.append("Low battery")
                        if memory_color == "yellow":
                            issue_parts.append("Low memory")
                        sensors_with_issues.append((sensor_id, " & ".join(issue_parts)))

                    table.add_row(
                        f"[cyan]{sensor_id}[/cyan]",
                        f"{sensor.housekeepingMemory.SX}, {sensor.housekeepingMemory.SY}, {sensor.housekeepingMemory.SZ}",
                        str(sensor.RecordingsCount),
                        f"[{memory_color}]{memory_remaining:3.0f}[/{memory_color}]",
                        f"[{battery_color}]{battery_level:.1f}[/{battery_color}]",
                        f"{sensor.housekeepingMemory.BatteryVoltage:.2f}",
                        f"{sensor.housekeepingMemory.Temperature:.2f}",
                        flash_size_label
                    )
        
        console.print(table)
        
        # Print warnings if issues found (no message when everything is fine)
        if sensors_with_issues:
            console.print()  # Blank line
            console.print("[bold yellow]⚠ Housekeeping Warnings:[/bold yellow]")
            for sensor_id, message in sensors_with_issues:
                console.print(f"  • Sensor [cyan]{sensor_id}[/cyan]: {message}", highlight=False)
            console.print()  # Blank line
    
    def housekeeping_dictionary(self):
        """
        Dictionary containing the housekeeping information of the enabled sensors, including sensitivity, recordings count, memory remaining, battery level, battery voltage, and temperature.
        Returns:
            dict: A dictionary where the keys are the sensor IDs (as hexadecimal strings) and the values are dictionaries containing the housekeeping information for each sensor.
        """
        housekeeping_info = {}

        for sensor in list(self.molecuObj.Sensors)[:7]:
                if sensor.Enabled:
                    housekeeping_info[f"{sensor.SensorID:04X}"] = {
                        'SensitivityX': sensor.housekeepingMemory.SX,
                        'SensitivityY': sensor.housekeepingMemory.SY,
                        'SensitivityZ': sensor.housekeepingMemory.SZ,
                        'Recordings': sensor.RecordingsCount,
                        'MemoryRemaining': sensor.housekeepingMemory.MemoryRemaining,
                        'BatteryLevel': sensor.housekeepingMemory.BatteryLevel,
                        'BatteryVoltage_mV': sensor.housekeepingMemory.BatteryVoltage,
                        'Temperature_C': sensor.housekeepingMemory.Temperature
                    }
        
        return housekeeping_info
    
    def erase_sensors_memory(self):
        """
        Erases the memory of the enabled sensors by sending a command to clear the stored data. The method checks the application state to ensure that the sensors are active before erasing the memory. It waits until the application state changes to ST_Active, indicating that the memory erase operation is complete.
        Returns:
            None
        """

        # Erase the memory of the enabled sensors
        self.molecuObj.EaseAllData()

        with RichStatus("[yellow]Erasing sensor memory...[/yellow]", spinner="dots", console=console):
            while (self.molecuObj.AppState != Status.ST_Active):
                time.sleep(1)


    def select_record(self, recordId, FFT=False):
        """
        Selects a specific record entry in the database by its ID and refreshes the test information
        Args:
            recordId: The ID of the record to select.
            FFT: A boolean indicating whether to refresh the FFT data (True) or the timeseries data (False).
        Returns:
            selectedRecordEntry: The selected record entry (MolecuAPINetStd.db.RecordSensorData) from the database.
        """
        
        # Get records without printing (use get_records instead of records)
        # Get records without printing (use get_records instead of records)
        measurements = self.get_records()
        selectedRecordEntry = measurements[recordId-1][1]

        self.molecuObj.RefreshTestInfo(selectedRecordEntry, FFT)
        return selectedRecordEntry
    

def main():

    # Initialize the MolecuPython class
    molecu_python = MolecuPython()

    print(molecu_python.molecuObj.getVersion())

    # List the records in the database
    molecu_python.records()

    # Initialize the gateway device
    molecu_python.init_gateway()

    # Enable all sensors
    molecu_python.enable_all_sensors()

    # Wake up the sensors
    molecu_python.wake_up_sensors()

    # Print the housekeeping information of the sensors
    molecu_python.print_housekeeping()

    # Arm
    molecu_python.arm(4096, 15, True, 'API recording')

    # Record
    molecu_python.record()

    # Download
    molecu_python.downloadMeasurements(N=1, FFT=False)

    # List the records in the database
    molecu_python.records()

    # Plot
    molecu_python.plot_timeseries_plotly(0)

    # Save to CSV
    molecu_python.save_timeseries_to_csv(0, 'timeseries_data.csv')

if __name__ == "__main__":
    main()