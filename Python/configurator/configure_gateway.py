#!/usr/bin/env python3
"""
Interactive console app for configuring gateway and sensor IDs.

Guides users through:
1. Choosing configuration path (MolecuLib cfg or GUI cfg)
2. Choosing gateway type (4 or 8 channels)
3. Inputting Sensor IDs
4. Selecting gateway channels from available frequencies

Writes configuration to either:
- MolecuLib/cfg/RackIds.txt and MolecuLib/cfg/SensorIds.txt
- C:\\Users\\{User}\\AppData\\Local\\Hottinger Brüel & Kjær\\Molecu Sensors Demo GUI\\cfg\\RackIds.txt/SensorIds.txt
"""

from typing import List, Tuple
from pathlib import Path
import random
import sys
from rich.console import Console
from rich.table import Table
from rich.panel import Panel
from rich.prompt import Prompt, Confirm
from rich.text import Text

try:
    import pyi_splash
except ImportError:
    pyi_splash = None

# Available frequencies (DEC in MHz)
# Format: (frequency_MHz, display_hex)
AVAILABLE_FREQUENCIES = [
    (2400, "960"),
    (2404, "964"),
    (2408, "968"),
    (2412, "96C"),
    (2416, "970"),
    (2420, "974"),
    (2424, "978"),
    (2428, "97C"),
    (2432, "980"),
    (2436, "984"),
    (2440, "988"),
    (2444, "98C"),
    (2448, "990"),
    (2452, "994"),
    (2456, "998"),
    (2460, "99C"),
    (2464, "9A0"),
    (2468, "9A4"),
    (2472, "9A8"),
    (2476, "9AC"),
    (2480, "9B0"),
]

console = Console()

def get_exe_dir() -> Path:
    """Get the directory of the actual executable (works with PyInstaller onefile & onedir)."""
    # For PyInstaller onefile, sys.argv[0] points to the exe
    # For PyInstaller onedir or script, __file__ works but so does sys.argv[0]
    try:
        exe_path = Path(sys.argv[0]).resolve()
        if exe_path.is_file():
            return exe_path.parent
    except:
        pass
    
    # Fallback to __file__
    return Path(__file__).resolve().parent

# Default configuration file paths (exe folder / cfg)
EXE_DIR = get_exe_dir()
DEFAULT_CFG_PATH = EXE_DIR / "cfg"
RACKIDS_PATH = DEFAULT_CFG_PATH / "RackIds.txt"
SENSORIDS_PATH = DEFAULT_CFG_PATH / "SensorIds.txt"

# GUI configuration file paths
GUI_CFG_PATH = Path.home() / "AppData" / "Local" / "Hottinger Brüel & Kjær" / "Molecu Sensors Demo GUI" / "cfg"
# Installs of the GUI before the company folder rename
LEGACY_GUI_CFG_PATH = Path.home() / "AppData" / "Local" / "HBK" / "Molecu Sensors Demo GUI" / "cfg"


def find_or_ask_cfg_path() -> Path:
    """
    Try to find the cfg directory using multiple search strategies:
    1. Check relative to Python file: ../../MolecuLib/cfg
    2. Check cfg folder in current working directory
    3. Check GUI default path (C:\\Users\\{User}\\AppData\\Local\\Hottinger Brüel & Kjær\\Molecu Sensors Demo GUI\\cfg),
       then the legacy ...\\AppData\\Local\\HBK\\Molecu Sensors Demo GUI\\cfg
    4. If not found, prompt user for path
    
    Returns:
        Path: Path to the cfg directory
    """
    global RACKIDS_PATH, SENSORIDS_PATH
    
    cfg_search_paths = []
    
    # Strategy 1: Check relative to Python file: ../../MolecuLib/cfg
    script_cfg = Path(__file__).parent.parent.parent / "MolecuLib" / "cfg"
    script_cfg_resolved = script_cfg.resolve()
    script_rackids = script_cfg / "RackIds.txt"
    rackids_exists = script_rackids.exists()
    
    console.print("[yellow]Searching for cfg directory...[/yellow]")
    console.print(f"Strategy 1 - Script location (../../MolecuLib/cfg): {script_cfg_resolved}")
    console.print(f"  RackIds.txt exists: {rackids_exists}")
    
    if script_cfg.exists() and rackids_exists:
        console.print(f"[green]✓ Found cfg relative to script: {script_cfg_resolved}[/green]\n")
        RACKIDS_PATH = script_cfg / "RackIds.txt"
        SENSORIDS_PATH = script_cfg / "SensorIds.txt"
        return script_cfg
    cfg_search_paths.append(("Script location (../../MolecuLib/cfg)", script_cfg_resolved))
    
    # Strategy 2: Check cfg folder in current working directory
    cwd_cfg = Path.cwd() / "cfg"
    console.print(f"Strategy 2 - Current working directory (cfg/): {cwd_cfg.resolve()}")
    console.print(f"  cfg folder exists: {cwd_cfg.exists()}, RackIds.txt exists: {(cwd_cfg / 'RackIds.txt').exists()}")
    
    if cwd_cfg.exists() and (cwd_cfg / "RackIds.txt").exists():
        console.print(f"[green]✓ Found cfg in current directory: {cwd_cfg.resolve()}[/green]\n")
        RACKIDS_PATH = cwd_cfg / "RackIds.txt"
        SENSORIDS_PATH = cwd_cfg / "SensorIds.txt"
        return cwd_cfg
    cfg_search_paths.append(("Current working directory (cfg/)", cwd_cfg.resolve()))
    
    # Strategy 3: Check GUI default path
    for label, gui_cfg in (("GUI default", GUI_CFG_PATH), ("GUI legacy (HBK)", LEGACY_GUI_CFG_PATH)):
        gui_rackids = gui_cfg / "RackIds.txt"
        console.print(f"Strategy 3 - {label} path: {gui_cfg}")
        console.print(f"  Path exists: {gui_cfg.exists()}, RackIds.txt exists: {gui_rackids.exists()}")

        if gui_cfg.exists() and gui_rackids.exists():
            console.print(f"[green]✓ Found cfg at GUI location: {gui_cfg}[/green]\n")
            RACKIDS_PATH = gui_rackids
            SENSORIDS_PATH = gui_cfg / "SensorIds.txt"
            return gui_cfg
        cfg_search_paths.append((label, gui_cfg))
    
    # Strategy 4: Ask user for path
    console.print("\n[yellow]Cannot find MolecuLib/cfg directory![/yellow]")
    console.print("Paths checked:")
    for name, path in cfg_search_paths:
        console.print(f"  • {name}: {path}")
    console.print()
    
    while True:
        cfg_path_input = Prompt.ask("Enter path to cfg directory (e.g., C:\\path\\to\\MolecuLib\\cfg)")
        cfg_path = Path(cfg_path_input)
        
        if not cfg_path.exists():
            console.print("[red]✗ Path does not exist. Please try again.[/red]")
            continue
        
        if not (cfg_path / "RackIds.txt").exists():
            console.print("[red]✗ RackIds.txt not found in this directory. Please verify the path.[/red]")
            continue
        
        # Update global paths
        RACKIDS_PATH = cfg_path / "RackIds.txt"
        SENSORIDS_PATH = cfg_path / "SensorIds.txt"
        console.print(f"[green]✓ Using path: {cfg_path}[/green]\n")
        return cfg_path


def freq_to_hex_bytes(freq_mhz: int) -> str:
    """
    Convert frequency in MHz to hex byte representation for config files.
    
    Formula: value = 0x0960 + (freq_MHz - 2400)
    
    Args:
        freq_mhz: Frequency in MHz
    
    Returns:
        Hex byte string in format "HH LL"
    """
    base = 0x0960
    offset = freq_mhz - 2400
    value = base + offset
    
    high = (value >> 8) & 0xFF
    low = value & 0xFF
    
    return f"{high:02X} {low:02X}"


def display_header():
    """Display the application header."""
    title = Text("GATEWAY & SENSOR CONFIGURATION", justify="center", style="bold cyan")
    console.print(Panel(title, border_style="cyan"))


def choose_gateway_type() -> int:
    """
    Guide user to choose gateway type.
    
    Returns:
        int: Number of channels (4 or 8)
    """
    console.print("\n[bold]Step 1: Choose Gateway Type[/bold]")
    console.print("Available options:")
    console.print("  [cyan]1[/cyan] - 4 Channel Gateway")
    console.print("  [cyan]2[/cyan] - 8 Channel Gateway")
    
    while True:
        choice = Prompt.ask("Enter your choice", choices=["1", "2"])
        if choice == "1":
            console.print("[green]✓ Selected: 4 Channel Gateway[/green]\n")
            return 4
        else:
            console.print("[green]✓ Selected: 8 Channel Gateway[/green]\n")
            return 8


def input_sensor_ids(gateway_type: int) -> List[str]:
    """
    Guide user to input Sensor IDs.
    
    Args:
        gateway_type: Number of channels (4 or 8)
    
    Returns:
        List[str]: List of sensor IDs entered by the user
    """
    max_sensors = 3 if gateway_type == 4 else 7
    console.print(f"[bold]Step 2: Input Sensor IDs[/bold]")
    console.print(f"Enter sensor IDs one by one (max {max_sensors} sensors). Press Enter with empty input when done.\n")
    
    # Display sensor image and instructions
    console.print("[cyan]How to read the Sensor ID:[/cyan]")
    
    sensor_ascii = """
    .═════════════.
    ║ ^ HBK() ══  ║
    ║ │ XXX-X-XXX ║
    ║ │ XXXX0170  ║
    ║ 0─────────> ║
    ║  █ (____) █ ║
    °═════════════°
    
    Note the last 4 digits of the ID printed on the sensor.
    Example: From 'XXXX0170', enter: [bold]0170[/bold]
    """
    console.print(sensor_ascii)
    
    sensor_ids = []
    counter = 1
    
    while True:
        # Check if we've reached max before asking for input
        if len(sensor_ids) >= max_sensors:
            console.print(f"[green]✓ Maximum {max_sensors} sensor(s) reached![/green]\n")
            break
        
        sensor_id = Prompt.ask(f"Sensor ID {counter}", default="")
        
        if not sensor_id.strip():
            if sensor_ids:
                break
            else:
                console.print(f"[yellow]Please enter at least one sensor ID.[/yellow]")
                continue
        
        # Validate sensor ID: up to 4 hex characters
        sensor_id = sensor_id.strip().upper()
        
        if len(sensor_id) > 4:
            console.print(f"[red]✗ Sensor ID must be max 4 hexadecimal characters. You entered {len(sensor_id)} characters.[/red]")
            continue
        
        try:
            int(sensor_id, 16)
        except ValueError:
            console.print(f"[red]✗ Invalid hexadecimal format: '{sensor_id}'. Use only 0-9 and A-F.[/red]")
            continue
        
        # Check for duplicates
        if sensor_id in sensor_ids:
            console.print(f"[red]✗ Sensor ID '{sensor_id}' already added.[/red]")
            continue
        
        sensor_ids.append(sensor_id)
        console.print(f"[green]✓ Added: {sensor_id}[/green]")
        counter += 1
    
    console.print(f"\n[green]✓ Configured {len(sensor_ids)} sensor(s)[/green]\n")
    return sensor_ids


def display_frequency_table():
    """Display available frequencies in a rich table."""
    table = Table(title="Available Gateway Channels", show_header=True, header_style="bold cyan")
    table.add_column("Index", style="cyan", width=8)
    table.add_column("Frequency (MHz)", justify="right", style="white", width=18)
    table.add_column("Frequency (HEX)", style="white", width=18)
    
    for idx, (dec_freq, hex_freq) in enumerate(AVAILABLE_FREQUENCIES, 1):
        table.add_row(str(idx), str(dec_freq), hex_freq)
    
    console.print(table)


def choose_gateway_channels(num_channels: int) -> List[Tuple[int, str]]:
    """
    Guide user to select gateway channels.
    
    Note: The first channel is always fixed as "01 00 10 00 00", so user selects (num_channels - 1) channels.
    
    Args:
        num_channels: Number of total channels (4 or 8)
    
    Returns:
        List[Tuple[int, str]]: Selected channels with (frequency_dec, frequency_hex)
    """
    # User selects num_channels - 1 because the first channel is always fixed
    channels_to_select = num_channels - 1
    
    console.print(f"[bold]Step 3: Choose {channels_to_select} Gateway Channel(s)[/bold]")
    console.print("(The first channel is always 01 00 10 00 00)\n")
    console.print("Choose from the available frequencies below:\n")
    
    display_frequency_table()
    
    selected_channels = []
    selected_indices = set()
    
    console.print(f"\nSelect {channels_to_select} channel(s). Enter frequency index (1-{len(AVAILABLE_FREQUENCIES)}).")
    console.print("[yellow]Tip: Press Enter without input to randomly select remaining channels[/yellow]\n")
    
    for channel_num in range(1, channels_to_select + 1):
        # Check if we've already selected all channels (e.g., via random selection)
        if len(selected_channels) >= channels_to_select:
            break
            
        while True:
            try:
                index_input = Prompt.ask(f"Channel {channel_num}", default="")
                
                # If empty input, randomly select channels
                if not index_input.strip():
                    remaining = channels_to_select - channel_num + 1
                    available_indices = [i for i in range(len(AVAILABLE_FREQUENCIES)) if i not in selected_indices]
                    
                    if len(available_indices) < remaining:
                        console.print("[red]Not enough unique channels available.[/red]")
                        continue
                    
                    random_indices = random.sample(available_indices, remaining)
                    for i, rand_idx in enumerate(random_indices):
                        freq_dec, freq_hex = AVAILABLE_FREQUENCIES[rand_idx]
                        selected_channels.append((freq_dec, freq_hex))
                        selected_indices.add(rand_idx)
                        current_channel_num = channel_num + i
                        console.print(f"[green]✓ Channel {current_channel_num}: {freq_dec} MHz ({freq_hex}) [auto-selected][/green]")
                    
                    break
                
                index = int(index_input) - 1  # Convert to 0-based index
                
                if index < 0 or index >= len(AVAILABLE_FREQUENCIES):
                    console.print(f"[yellow]Invalid index. Please enter a number between 1 and {len(AVAILABLE_FREQUENCIES)}.[/yellow]")
                    continue
                
                if index in selected_indices:
                    console.print("[yellow]This frequency has already been selected. Choose a different one.[/yellow]")
                    continue
                
                freq_dec, freq_hex = AVAILABLE_FREQUENCIES[index]
                selected_channels.append((freq_dec, freq_hex))
                selected_indices.add(index)
                console.print(f"[green]✓ Channel {channel_num}: {freq_dec} MHz ({freq_hex})[/green]")
                break
                
            except ValueError:
                console.print("[red]Invalid input. Please enter a number.[/red]")
    
    console.print()
    return selected_channels


def display_configuration(gateway_type: int, sensor_ids: List[str], channels: List[Tuple[int, str]]):
    """
    Display the final configuration summary.
    
    Args:
        gateway_type: Number of total channels
        sensor_ids: List of sensor IDs
        channels: List of selected channels (user-selected, not including the fixed first one)
    """
    config_table = Table(title="Configuration Summary", show_header=False, padding=(1, 2))
    
    config_table.add_row("[bold cyan]Gateway Type[/bold cyan]", f"[white]{gateway_type} Channel[/white]")
    config_table.add_row("[bold cyan]Number of Sensors[/bold cyan]", f"[white]{len(sensor_ids)}[/white]")
    config_table.add_row("[bold cyan]Sensor IDs[/bold cyan]", f"[white]{', '.join(sensor_ids)}[/white]")
    
    # Display all channels (fixed + user-selected) in a column
    channels_panel = "[white]"
    channels_panel += f"Channel 1: Fixed\n"
    for i, (dec, hex) in enumerate(channels, 2):
        channels_panel += f"Channel {i}: {dec} MHz ({hex})\n"
    channels_panel = channels_panel.rstrip("\n") + "[/white]"
    
    config_table.add_row("[bold cyan]Selected Channels[/bold cyan]", channels_panel)
    
    console.print("\n")
    console.print(config_table)


def write_rackids_file(gateway_type: int, channels: List[Tuple[int, str]], rackids_path: Path):
    """
    Write RackIds.txt configuration file.
    
    Args:
        gateway_type: Number of channels (4 or 8)
        channels: List of selected channels (freq_dec, freq_hex)
        rackids_path: Path to RackIds.txt file
    """
    try:
        # Ensure parent directory exists
        rackids_path.parent.mkdir(parents=True, exist_ok=True)
        
        lines = ["#Rack Transceivers Ids v1\n"]
        
        # First entry is always "01 00 10 00 00"
        lines.append("01 00 10 00 00\n")
        
        # Add entries for each selected channel
        for i, (freq_dec, freq_hex) in enumerate(channels, start=2):
            hex_bytes = freq_to_hex_bytes(freq_dec)
            line = f"{i:02X} {hex_bytes} 00 00\n"
            lines.append(line)
        
        # Write to file
        with open(rackids_path, "w") as f:
            f.writelines(lines)
        
        return True
    except Exception as e:
        console.print(f"[red]✗ Error writing RackIds.txt: {e}[/red]")
        return False


def write_sensorids_file(sensor_ids: List[str], channels: List[Tuple[int, str]], sensorids_path: Path):
    """
    Write SensorIds.txt configuration file.
    
    Format: [SENSOR_ID_HIGH] [SENSOR_ID_LOW] [FREQ_HIGH] [FREQ_LOW] 00 00 00 [SENSITIVITY]
    
    Args:
        sensor_ids: List of sensor IDs (as hex strings, e.g., "252" becomes "02 52")
        channels: List of selected channels (freq_dec, freq_hex)
        sensorids_path: Path to SensorIds.txt file
    """
    try:
        # Ensure parent directory exists
        sensorids_path.parent.mkdir(parents=True, exist_ok=True)
        
        lines = [
            "#Rack Sensors Ids\n",
            "# Format II II QQ QQ QQ SS SS\n",
            "# II II - senor id\n",
            "# QQ QQ QQ  - sensor frequency \n",
            "# SS SS - sensor sensitivity\n",
            "\n"
        ]
        
        # Add one entry per sensor
        # Each sensor is assigned to a channel in order (round-robin if more sensors than channels)
        for sensor_idx, sensor_id_str in enumerate(sensor_ids, start=1):
            # Assign sensor to a channel (round-robin)
            channel_idx = sensor_idx % len(channels) if channels else 0
            if channel_idx == 0:
                channel_idx = len(channels)
            
            freq_dec, freq_hex = channels[channel_idx - 1]
            hex_bytes = freq_to_hex_bytes(freq_dec)
            
            # Parse sensor ID from hex string (e.g., "252" -> 0x0252 -> "02 52")
            try:
                sensor_id_value = int(sensor_id_str, 16) if len(sensor_id_str) <= 4 else int(sensor_id_str)
            except ValueError:
                sensor_id_value = sensor_idx  # Fallback to index if invalid
            
            sensor_id_high = (sensor_id_value >> 8) & 0xFF
            sensor_id_low = sensor_id_value & 0xFF
            
            # Format: [SENSOR_ID_HIGH] [SENSOR_ID_LOW] [FREQ_HIGH] [FREQ_LOW] 00 00 00 [SENSITIVITY]
            line = f"{sensor_id_high:02X} {sensor_id_low:02X} {hex_bytes} 00 00 00 F8 \n"
            lines.append(line)
        
        # Write to file
        with open(sensorids_path, "w") as f:
            f.writelines(lines)
        
        return True
    except Exception as e:
        console.print(f"[red]✗ Error writing SensorIds.txt: {e}[/red]")
        return False


def save_configuration(gateway_type: int, sensor_ids: List[str], channels: List[Tuple[int, str]], rackids_path: Path, sensorids_path: Path) -> bool:
    """
    Save configuration to RackIds.txt and SensorIds.txt files.
    
    Args:
        gateway_type: Number of channels
        sensor_ids: List of sensor IDs
        channels: List of selected channels
        rackids_path: Path to RackIds.txt file
        sensorids_path: Path to SensorIds.txt file
    
    Returns:
        bool: True if configuration was saved, False if cancelled
    """
    if not Confirm.ask("\n[bold]Save configuration to files?[/bold]"):
        console.print("\n[red]Configuration cancelled.[/red]\n")
        return False
    
    console.print("\n[cyan]Writing configuration files...[/cyan]")
    
    # Write RackIds.txt
    if write_rackids_file(gateway_type, channels, rackids_path):
        console.print(f"[green]✓ RackIds.txt saved[/green]")
    else:
        return False
    
    # Write SensorIds.txt
    if write_sensorids_file(sensor_ids, channels, sensorids_path):
        console.print(f"[green]✓ SensorIds.txt saved[/green]")
    else:
        return False
    
    console.print(f"\n[green]✓ Configuration saved to {rackids_path.parent}[/green]\n")
    return True


def main():
    """Main application entry point."""
    try:
        # Close the splash screen now that the app has started
        if pyi_splash is not None and pyi_splash.is_alive():
            pyi_splash.close()

        display_header()
        
        # Step 0: Find or ask for configuration path
        cfg_dir = find_or_ask_cfg_path()
        rackids_path = cfg_dir / "RackIds.txt"
        sensorids_path = cfg_dir / "SensorIds.txt"
        
        # Step 1: Choose gateway type
        gateway_type = choose_gateway_type()
        
        # Step 2: Input sensor IDs (with limit based on gateway type)
        sensor_ids = input_sensor_ids(gateway_type)
        
        # Step 3: Choose gateway channels
        channels = choose_gateway_channels(gateway_type)
        
        # Display configuration summary
        display_configuration(gateway_type, sensor_ids, channels)
        
        # Ask to save configuration
        if save_configuration(gateway_type, sensor_ids, channels, rackids_path, sensorids_path):
            console.print("[bold green]✓ Configuration complete![/bold green]\n")
        
    except KeyboardInterrupt:
        console.print("\n[red]Configuration cancelled.[/red]\n")
    except Exception as e:
        console.print(f"\n[red]An error occurred: {e}[/red]\n")


if __name__ == "__main__":
    main()
