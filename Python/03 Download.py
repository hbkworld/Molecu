from src.MolecuPython import MolecuPython
'''
Download the recorded measurements from the sensors and save them to a .bunv file for use with signal analysis tools like BK Connect and Matlab.
'''

# Initialize the MolecuPython class
molecu_python = MolecuPython()

# List the records in the database.
molecu_python.records()

# Initialize the gateway device
molecu_python.init_gateway()

# Wake up the sensors
molecu_python.wake_up_sensors()

# Downloading the latest measurement
molecu_python.downloadMeasurements(N=1, FFT=False)

# The latest measurement is now downloaded (On Disk) and can be used for further analysis.
molecu_python.records()
