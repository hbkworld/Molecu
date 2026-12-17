"""
Test: arm sensors, disarm, ping, and verify all sensor statuses return to configured.

Verifies that:
1. Sensors can be armed
2. Disarm command properly resets sensors
3. Ping confirms all enabled sensors respond
4. Sensor statuses return to ST_Configured after disarm

Run from the Python/ directory:
    uv run pytest tests/test_disarm.py -v
"""

import time
import pytest


def test_disarm_restores_sensor_status(molecu):
    """
    Arm sensors, disarm them, ping, and verify all enabled sensors
    return to ST_Configured status.
    """
    from MolecuAPINetStd import Status

    # 1. Arm the sensors (minimal duration, no FFT)
    molecu.arm(
        samplingFrequency=512,
        duration=5,
        autoFFT=False,
        testName="Disarm Test"
    )
    
    # Verify armed state
    assert molecu.molecuObj.AppState == Status.ST_Armed, (
        f"Expected ST_Armed, got {molecu.molecuObj.AppState}"
    )

    # 2. Disarm
    molecu.disarm()
    
    # Verify app state returns to active
    assert molecu.molecuObj.AppState == Status.ST_Active, (
        f"Expected ST_Active after disarm, got {molecu.molecuObj.AppState}"
    )

    # 3. Ping all sensors
    molecu.molecuObj.PingAll()
    
    # Wait for ping responses (avoid hanging indefinitely)
    deadline = time.monotonic() + 10
    while molecu.molecuObj.AppState != Status.ST_Active and time.monotonic() < deadline:
        time.sleep(0.5)
    assert molecu.molecuObj.AppState == Status.ST_Active, "PingAll did not return to ST_Active within 10s"
    # 4. Assert all enabled sensors have ST_Configured status
    enabled_sensors = [
        sensor for sensor in list(molecu.molecuObj.Sensors)[:7]
        if sensor.Enabled
    ]
    
    assert len(enabled_sensors) > 0, "No enabled sensors found"
    
    failed_sensors = []
    for sensor in enabled_sensors:
        sensor_id = f"{sensor.SensorID:04X}"
        status_str = str(sensor.Status)
        if status_str != 'ST_Configured':
            failed_sensors.append((sensor_id, status_str))
    
    assert not failed_sensors, (
        f"Sensors with unexpected status after disarm+ping: {failed_sensors}"
    )
