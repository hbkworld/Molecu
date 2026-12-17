from src.MolecuPython import MolecuPython
'''
Plot the recorded measurements from the sensors using Plotly or matplotlib.
'''

# Instantiate the MolecuPython class
molecu_python = MolecuPython()

# List the records in the database.  Note the Record ID of the measurement you want to plot
molecu_python.records()

# Plot by selecting the Record ID of the measurement you want to visualize
# You can use either Plotly or matplotlib for plotting
# Uncomment one of the following lines to choose the plotting library

molecu_python.plot_timeseries_plotly(0)
# molecu_python.plot_timeseries_matplotlib(0)