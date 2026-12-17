## Getting started

This guide follows from the configuration steps of [README.md](../README.md). Please ensure MolecuLib is setup before moving on to the following steps. 

You can choose between uv and pip for managing the python dependencies (uv is recommended due to its speed and ease of use).

### Using uv
---

1. Install uv using PowerShell (https://docs.astral.sh/uv/getting-started/installation/#__tabbed_1_2)
   ```PowerShell
   powershell -ExecutionPolicy ByPass -c "irm https://astral.sh/uv/install.ps1 | iex"
   ```

2. Navigate to the `Python` folder
3. Right click and select `Open in Terminal`
4. You are now ready to run the examples. 
   ```
   uv run '01 Housekeeping.py'
   ```
5. Or run the main class workflow consisting of the following steps:
   1. auto-detect the gateway COM port (falls back to user input if not found)
   2. record a 15s measurement
   3. download the measurement
   4. plot the recording (viewed in the browser)
   5. export the recording as a csv (saved at `Python/output/`)

> **Note:** Sensor and rack IDs are configured using the gateway configurator tool (`Python/configurator/configure_gateway.py`). See the setup guide for details (visit Documentation -> Quickstart).
   ```Terminal
   uv run src\MolecuPython.py
   ```

### Running the tests
---

End-to-end tests are located in `Python/tests/`. They require a gateway device and sensors to be physically connected.

Run all tests:
```PowerShell
uv run pytest tests/ -v
```

Run a specific test file:
```PowerShell
uv run pytest tests/test_e2e_record_fft.py -v
```

Run a single parametrized case (e.g. 4096 Sa/s only):
```PowerShell
uv run pytest "tests/test_e2e_record_fft.py::test_timeseries_axis_sample_counts[4096]" -v
```

### Using pip
---

1. Install a supported Python version (see `Python/pyproject.toml` for supported range): https://www.python.org/downloads/
2. Clone this repository
3. Launch a terminal and navigate to `molecu-SW/Python`
4. Create a new virtual environment. Make sure `python` refers to a supported version (`python --version`):
   ```
   python -m venv .venv
   ```
   or 
   ```
   /yourpath/Python/Python311/python.exe -m venv .venv
   ```
5. Activate the virtual environment:
   ```
   .venv\Scripts\Activate.ps1
   ```
6. Install the package in editable mode:
   ```
   pip install -e .
   ```
7. You are now ready to run the examples. 
   ```
   python '01 Housekeeping.py'
   ```
