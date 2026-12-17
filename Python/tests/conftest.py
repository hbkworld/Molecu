import pytest
import sys
import os

sys.path.insert(0, os.path.dirname(__file__))


@pytest.fixture(scope="module")
def molecu():
    """Module-scoped fixture: initialises the gateway and wakes up sensors once per test module."""
    from src.MolecuPython import MolecuPython

    mp = MolecuPython()
    mp.init_gateway()
    mp.wake_up_sensors()
    return mp
