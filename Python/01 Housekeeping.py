from src.MolecuPython import MolecuPython
'''
Each sensor's memory and battery percentage can be accessed through the housekeeping information.
The housekeeping information holds the latest values but is not updated live. Issue the update_housekeeping() method to refresh the data.
'''

# Instantiate the MolecuPython class
molecu_python = MolecuPython()
print(molecu_python.molecuObj.getVersion())

# Initialize the gateway device
molecu_python.init_gateway()

# Wake up the sensors
molecu_python.wake_up_sensors()

# Request the latest housekeeping information
molecu_python.update_housekeeping()

molecu_python.update_recordings_count()

# Print the housekeeping information
molecu_python.print_housekeeping()