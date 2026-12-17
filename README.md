# Molecu - Wireless Vibration System

<p align="center">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="Images\herobanner_light.png">
      <source media="(prefers-color-scheme: light)" srcset="Images\herobanner_dark.png">
      <img alt="Shows a black logo in light color mode and a white one in dark color mode." src="Images\herobanner.png">
    </picture>
</p>

Molecu is a wireless accelerometer system. It helps you quickly position up to 7 wireless triaxial accelerometers for fast measurements.
You can control it using the Windows application, the Python API (molecupython) or by integrating it through the MolecuLib SDK.

## Contents

- **MolecuGUIandAPI/**: Visual Studio project files of a graphical user interface for interacting with the Molecu Wireless Vibration System. It is also possible to download the GUI as a desktop application [^1].
- **MolecuLib/**: The software development kit (SDK) for interacting with the Molecu system. The SDK is a set of configuration files, dynamic link libraries and database files. Many languages support loading the DLL and enable custom feature development.
- **Python/**: Includes example scripts demonstrating how to load and use the SDK DLLs in Python. This folder also provides convenience functions for common use cases and setup instructions for running the Python examples.

[^1]: MolecuGUIandAPI\MolecuSensorsGUI\Debug\MolecuSensorsGUI.msi

## System description

### Hardware Components

- Wireless Sensors with onboard battery and memory capable of onboard FFT calculation.
- Gateway device that relays control commands and data between the computer and the sensors.

### Software Components

- **SDK**: Manages the recordings database, implements the state machine, and handles communication between the sensors and the gateway.
- **GUI Application**: Built on top of the SDK, this application allows users to configure the system, record measurements, and visualize data. It also serves as a reference implementation for using the SDK in C#.
- **Molecu Python API**: Provides convenient functions for downloading multiple measurements and generating plots. Includes example scripts demonstrating how to load and use the SDK in Python and extend its functionality.

### SDK and recording lifecycle

Each recording is identified by two integer IDs: the sensor record ID and the SDK record ID. Both IDs increment with each new recording. Because the system does not support querying the list of IDs directly from a sensor, records can only be downloaded using the same SDK installation that was used to create them.

## Getting Started

1. **Configure the IPv4 address** of the Ethernet adapter connected to the gateway (the GUI does this when you click **Connect**, the Python API in `init_gateway()`):

   ```
   192.168.0.4
   ```

2. **Configure the channels and sensors** using the gateway configurator. You will need the last 4 hex digits printed on each sensor.
   - **Option A** – Download `configure_gateway.exe` from the GitHub releases page, place it next to the `MolecuLib` folder, and run it.
   - **Option B** – From `Python/configurator`, run `uv run configure_gateway.py`.

   The configurator generates [`SensorIds.txt`](MolecuLib/cfg/SensorIds.txt) and [`RackIds.txt`](MolecuLib/cfg/RackIds.txt) in the [`cfg`](MolecuLib/cfg) folder. See the full setup guide for manual configuration details (visit Documentation -> Quickstart).

3. **Controlling the Molecu system**: Refer to the documentation in each folder to run the examples. If supported you can also load the DLLs in your preferred programming language to control the Molecu system.
   - [`Python`](Python)

## Troubleshooting

### FileLoad Exception when adding the DLL reference with

```
clr.AddReference("DLL/MolecuAPINetStd")
```

raises the following exception

```
NotSupportedException: An attempt was made to load an assembly from a network location which would have caused the assembly to be sandboxed in previous versions of the .NET Framework. This release of the .NET Framework does not enable CAS policy by default, so this load may be dangerous. If this load is not intended to sandbox the assembly, please enable the loadFromRemoteSources switch. See http://go.microsoft.com/fwlink/?LinkId=155569 for more information.
```

This is caused because Windows has marked 'MolecuAPINetStd.DLL' as unsafe during download from GitHub.

You can mark it as safe by right clicking and opening the properties of the file, then selecting 'Unblock' and clicking 'Apply'

## License

The Windows application, Molecu Python API and MolecuLib SDK are licensed under the [MIT License](LICENSE).

The documentation UI bundle located in `docs/antora-docs/ui/` is licensed under the [Mozilla Public License 2.0](docs/antora-docs/ui/LICENSE).
