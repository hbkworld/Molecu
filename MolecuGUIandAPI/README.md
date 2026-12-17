# Molecu GUI and API

Molecu graphical user interface (GUI) serves as an example of how to utilize the Molecu API with Microsoft's Windows Presentation Foundation (WPF) with .NET.

The GUI features many of the API's rich functionalities to operate Molecu Wireless Vibration System hardware:

- **Hardware Overview**: Battery procentage, memory space, internal temperature etc..
- **Hardware Configuration**: Selective sampling frequency + recording length.
- **Measurement Database**: Full overview of the conducted measurements made with Molecu Wireless Vibration System.

## Contents

- **MolecuAPINetStd/**: .NET Standard class library that wraps the native Molecu DLL. Implements the application state machine ([`AppStateMachine.cs`](MolecuAPINetStd/AppStateMachine.cs)), the command/operation queue ([`OperationRunner.cs`](MolecuAPINetStd/OperationRunner.cs)), and the P/Invoke wrapper ([`DllWrapper.cs`](MolecuAPINetStd/DllWrapper.cs)) used to communicate with the gateway and sensors.
- **MolecuGUIDLL/**: WPF (.NET Framework) desktop application that is the main GUI. Built with the MVVM pattern (`ViewModel/`, `Converters/`, `Controls/`), it consumes `MolecuAPINetStd` to show hardware status, configure sampling settings, and browse the measurement database.
- **MolecuSensorsGUI/**: Visual Studio Installer project (`.vdproj`) that packages `MolecuGUIDLL` into a Windows installer (MSI).

## Prerequisites

- Windows 11
- Visual Studio 2026 (Stable: 18.8.1)
- .NET Framework 4.7.1
- Microsoft Visual Studio Installer Projects 2022 (Stable: 3.0.0)

## Getting Started

1. **Open the solution**: Open [`MolecuGUIandAPI.sln`](MolecuGUIandAPI.sln) in Visual Studio.
2. **Restore NuGet packages**
3. **Select the startup project**: MolecuGUIDLL
4. **Configure build configuration/platform**: Debug, Any CPU
5. **Update the working directory**: [`Debug/`](Debug/)
6. **Build the solution**: Build > Build Solution
7. **Run the application**: Make sure the Molecu hardware is correctly connected to the PC (e.g. cfg files, gateway connection). Press F5 / Start.

## Configuration

For the Molecu GUI to operate with the appropriate hardware, please make sure to update the [`SensorIds.txt`](Debug/cfg/SensorIds.txt) with the desired sensor ids (last 4 digits of the sensor serial number).

## Project Details

### MolecuAPINetStd

Wraps the native Molecu DLL and exposes a managed API for controlling the hardware and processing recordings.

- [`AppStateMachine.cs`](MolecuAPINetStd/AppStateMachine.cs): Implements the state machine (`AppState`, `TestStates`, `MasterStates`) that drives configuration, measurement, and download sequences for each sensor.  
- [`OperationRunner.cs`](MolecuAPINetStd/OperationRunner.cs): Runs long-running hardware operations asynchronously and reports success/error status back to the caller via `IOperationRunnerContext`.
- [`DllWrapper.cs`](MolecuAPINetStd/DllWrapper.cs) / [`MolecuAPIObj.cs`](MolecuAPINetStd/MolecuAPIObj.cs): P/Invoke bindings to the native library and the `Molecu` class that ties sensors, communication status, and test configuration together.
- [`GlobalDefs.cs`](MolecuAPINetStd/GlobalDefs.cs): Shared constants (e.g. `MAX_SENSORS`, command timing).
- [`db/`](MolecuAPINetStd/db): LiteDB-backed repository for storing and querying recorded measurements.

### MolecuGUIDLL

The WPF desktop application. Built with MVVM (CommonServiceLocator + MvvmLight):

- [`MainWindow.xaml`](MolecuGUIDLL/MainWindow.xaml) / [`MainWindow.xaml.cs`](MolecuGUIDLL/MainWindow.xaml.cs): Main window shell; wires up the `MainViewModel`, a UI status timer, and logging.
- [`ViewModel/`](MolecuGUIDLL/ViewModel): `MainViewModel.cs` (application state binding), `SensorHW.cs`/`SensorDownloadData.cs` (per-sensor data), `RecordingsEntity.cs`/`MeasurementData.cs` (measurement records), and `ViewModelLocator.cs` (DI wiring).
- [`Controls/`](MolecuGUIDLL/Controls): User controls for each GUI panel — `Hardware Setup`, `MeasurementSetup`, `MonitorControl`, `Record`, `DownloadPanel`/`DownloadDetails`, `MaintenanceControl`, and `WizardSetup`.
- [`Settings.cs`](MolecuGUIDLL/Settings.cs) / [`App.config`](MolecuGUIDLL/App.config): Application settings (e.g. paths, defaults).
- [`Utilities/`](MolecuGUIDLL/Utilities) and [`Converters/`](MolecuGUIDLL/Converters): Helper classes and WPF value converters used by the views.

### MolecuSensorsGUI

Visual Studio Installer project that produces the MSI installer for `MolecuGUIDLL`.

- [`MolecuSensorsGUI.vdproj`](MolecuSensorsGUI/MolecuSensorsGUI.vdproj): Defines the installer's file layout, shortcuts, and registry entries. Requires the "Microsoft Visual Studio Installer Projects" extension to build.
- Build output (`.msi`) is placed under `Debug/`/`Release/` depending on the selected configuration.

## Troubleshooting

- **Can not find MolekuComNet.dll**: Remember to select [`Debug/`](Debug/) as the working directory for MolecuGUIDLL; <P>Solution explore > MolecuGUIDLL > {Right click} Properties > Debug > Working directory</p>
- **Make sure all NuGet packages and dependencies are installed**: Should automatically be added.

**For further support**: molecu.support@hbkworld.com

## Related Documentation

- [Main repository README](../README.md)
