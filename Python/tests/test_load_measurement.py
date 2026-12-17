"""
Compatibility test: load the latest measurement from database across all
supported Python versions. No gateway or sensor hardware is required.

Verifies that the MolecuLib DLL initialises correctly and that measurement
data can be read back from the database and loaded from disk.

Run from the Python/ directory:
    uv run pytest tests/test_load_measurement.py -v
"""

import os
import pytest


def test_load_latest_measurement():
    """
    Instantiate MolecuPython, fetch records from the database, and load the
    timeseries data of the most recent measurement.

    Asserts:
        - At least one record exists in the database.
        - The latest measurement has a non-empty TestFileName (saved to disk).
        - load_timeseries returns a numpy array with the expected shape.
    """
    from src.MolecuPython import MolecuPython

    mp = MolecuPython()

    # 1. Retrieve records from database
    measurements = mp.get_records()
    assert len(measurements) > 0, "No records found in the database"

    # 2. Check the latest measurement has been saved to disk
    record_id, measurement = measurements[-1]
    assert measurement.TestFileName, (
        f"Latest record (id={record_id}) has no TestFileName — "
        "measurement was not saved to disk"
    )
    assert os.path.exists(measurement.TestFileName), (
        f"TestFileName points to a missing file: {measurement.TestFileName}"
    )

    # 3. Load timeseries data
    data, sensors = mp.load_timeseries(len(measurements))  # 1-indexed

    num_sensors = len(list(measurement.SensorInfo))
    expected_samples = measurement.SamplingRate * measurement.Duration

    assert data.shape[0] == num_sensors, (
        f"Expected {num_sensors} sensors, got {data.shape[0]}"
    )
    assert data.shape[1] == expected_samples, (
        f"Expected {expected_samples} samples, got {data.shape[1]}"
    )
    assert data.shape[2] == 3, (
        f"Expected 3 axes (x, y, z), got {data.shape[2]}"
    )
