# Gateway & Sensor Configuration Tool

Interactive console application for configuring gateway and sensor IDs for the Molecu accelerometer system.

## Features

- **Smart Path Detection**: Automatically finds cfg folder if located next to the executable
- **GUI Fallback**: Prompts user to select between MolecuLib or Molecu Sensors Demo GUI configuration paths
- **Guided Configuration**:
  - Choose gateway type (4 or 8 channels)
  - Input sensor IDs with validation (max 4 hexadecimal characters)
  - Select gateway channels from available frequencies
  - Visual configuration summary

- **Sensor ID Validation**: Only accepts valid hexadecimal IDs (0-9, A-F)
- **ASCII Art Guide**: Displays sensor layout to help users identify the correct ID digits
- **Splash Screen**: Loading screen during application startup

## Building the Executables

All commands should be run from the `Python/configurator` directory.

### GUI Configurator (MolecuConfiguration.exe)

Build with Nuitka (recommended):

```powershell
uv run python -m nuitka --standalone --onefile --enable-plugin=tk-inter --windows-console-mode=disable --windows-icon-from-ico=icon.ico --output-filename=MolecuConfiguration.exe configure_gateway_gui.py
```

Output: `MolecuConfiguration.exe` (standalone)

### Console Configurator (configure_gateway.exe)

Build with PyInstaller (includes splash screen):

```powershell
uv run pyinstaller --onefile --console configure_gateway.py --icon=icon.png --splash=splash.png
```

Output: `dist\configure_gateway.exe`

Build with Nuitka (alternative):

```powershell
uv run python -m nuitka --standalone --onefile --enable-plugin=rich --windows-console-mode=force --windows-icon-from-ico=icon.ico --output-filename=configure_gateway.exe configure_gateway.py
```

Output: `configure_gateway.exe`

### Installation

Place the generated `configure_gateway.exe` in the same directory as a `cfg` folder:

```
your-directory/
├── configure_gateway.exe
└── cfg/
    ├── RackIds.txt
    └── SensorIds.txt
```

## Usage

### Default Behavior

If the `cfg` folder exists in the same directory as the exe, the tool will automatically use it without prompting.

### Custom Configuration Path

If the `cfg` folder is not found locally, the tool will:
1. Check for the Molecu Sensors Demo GUI cfg folder (`%LOCALAPPDATA%\Hottinger Brüel & Kjær\Molecu Sensors Demo GUI\cfg`, then the legacy `%LOCALAPPDATA%\HBK\...` folder)
2. If found, ask if you want to use it
3. If not found, prompt you to provide the path to your cfg folder

### Step-by-Step Configuration

1. **Choose Gateway Type**
   - Option 1: 4 Channel Gateway (max 3 sensors)
   - Option 2: 8 Channel Gateway (max 7 sensors)

2. **Input Sensor IDs**
   - Read the last 4 digits from the ID printed on each sensor
   - Enter only hexadecimal characters (0-9, A-F)
   - Example: From sensor ID "XXXX0170", enter `0170`
   - Press Enter with empty input when done adding sensors

3. **Select Gateway Channels**
   - Choose 3 or 7 frequencies (depending on gateway type) from available 2.4GHz channels
   - Press Enter to randomly select remaining channels
   - Frequencies displayed: 2400-2480 MHz

4. **Review Configuration**
   - Summary table shows all selected parameters
   - Confirm to save to RackIds.txt and SensorIds.txt

## Configuration File Formats

### RackIds.txt

Transceiver (gateway) channel configuration. First channel is always fixed.

```
#Rack Transceivers Ids v1
01 00 10 00 00
[additional channels...]
```

### SensorIds.txt

Sensor configuration with frequency and sensitivity assignments.

```
#Rack Sensors Ids
# Format II II QQ QQ QQ SS SS
[sensor entries...]
```

## Supported Frequencies

Available 2.4GHz channels:
- 2400, 2404, 2408, 2412, 2416, 2420, 2424, 2428
- 2432, 2436, 2440, 2444, 2448, 2452, 2456, 2460
- 2464, 2468, 2472, 2476, 2480 MHz

## Requirements

- Python 3.10+
- PyInstaller (for building)
- Rich (console output library)

## Building from Source

If you need to modify the configurator:

```bash
# Install development dependencies (already in project)
uv pip install pyinstaller rich

# Run the Python script directly (without bundling)
uv run python configurator/configure_gateway.py

# Build the executable
uv run pyinstaller --onefile --console configurator/configure_gateway.py --splash=configurator/smaller_sensors_System_configuration.dark.loading.screen.png
```

## Troubleshooting

### Configuration files not found
- Ensure `cfg` folder exists in the same directory as the executable
- Or provide the full path to an existing MolecuLib/cfg or GUI cfg directory

### Invalid sensor ID
- Only hexadecimal characters (0-9, A-F) are allowed
- Maximum 4 characters per sensor ID
- Read the last 4 digits from the sensor label

### Cannot save configuration
- Ensure the target cfg folder has write permissions
- Check that the path is not read-only

