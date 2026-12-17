from src.MolecuPython import MolecuPython
'''
Export one of the downloaded measurements to a CSV file.
'''

# Initialize the MolecuPython class
molecu_python = MolecuPython()

# List the records in the database
molecu_python.records()

# Save to CSV by choosing the Record ID of the measurement you want to export
# The second argument is the filename for the CSV file
molecu_python.save_timeseries_to_csv(0, 'timeseries_data.csv')