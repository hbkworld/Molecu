from src.MolecuPython import MolecuPython
'''
Having established the connection to the sensors and after checking that there is enough memory and battery,
we can now proceed with recording.
'''

# Initialize the MolecuPython class
molecu_python = MolecuPython()

# List the records in the database. This will show the records on the database.
molecu_python.records()

# Initialize the gateway device
molecu_python.init_gateway()

# Wake up the sensors
molecu_python.wake_up_sensors()

# Arm
# Configuring the sampling frequency, duration, and whether to perform FFT on sensor. 
molecu_python.arm(4096, 15, False, 'API recording')

# Record
molecu_python.record()

# See the details of the newly recorded measurement
molecu_python.records()