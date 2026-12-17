from src.MolecuPython import MolecuPython
'''
Plot the on-board FFT of the recorded measurements from the sensors using Plotly or matplotlib.
'''

# Instantiate the MolecuPython class
molecu_python = MolecuPython()

# List the records in the database. Note the Record ID of the measurement's FFT you want to plot
molecu_python.records()

# You can use either Plotly or matplotlib for plotting
# Uncomment one of the following lines to choose the plotting library

molecu_python.plot_FFT_plotly(0)
# molecu_python.plot_FFT_matplotlib(0)

