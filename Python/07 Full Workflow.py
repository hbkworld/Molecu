from src.MolecuPython import MolecuPython
'''
Complete measurement workflow: connect to the gateway, wake up the sensors,
record a measurement, download the data, plot the timeseries, and export to CSV.

This is the same workflow as the MolecuPython.main() entry point.
'''

# Initialize the MolecuPython class (COM port is auto-detected)
molecu_python = MolecuPython()

print(molecu_python.molecuObj.getVersion())

# List the records in the database
molecu_python.records()

# Initialize the gateway device
molecu_python.init_gateway()

# Enable all sensors
molecu_python.enable_all_sensors()

# Wake up the sensors
molecu_python.wake_up_sensors()

# Print the housekeeping information of the sensors
molecu_python.print_housekeeping()

# Arm the sensors: 4096 Sa/s, 15 seconds, with on-board FFT
molecu_python.arm(4096, 15, True, 'API recording')

# Record
molecu_python.record()

# Download the latest measurement
molecu_python.downloadMeasurements(N=1, FFT=False)

# List the records in the database
molecu_python.records()

# Plot the timeseries using Plotly (opens in browser)
molecu_python.plot_timeseries_plotly(0)

# Save to CSV
molecu_python.save_timeseries_to_csv(0, 'timeseries_data.csv')
