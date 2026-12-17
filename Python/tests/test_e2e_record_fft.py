"""
End-to-end test: record at each supported sampling frequency with FFT and verify
timeseries sample counts on all axes by inspecting the UFF 58b header of the saved .bunv file.

The .bunv format is Universal File Format (UFF) Dataset 58, binary variant.
Each axis of each sensor is stored as a separate dataset. Every dataset header contains
a 'numpt' field (header line 7, character columns 10-19) that records the number of
samples. Each sample is a 4-byte float32.

Run from the Python/ directory:
    uv run pytest tests/test_e2e_record_fft.py
    uv run pytest tests/test_e2e_record_fft.py --com-port 15
"""

import os
import pytest

DURATION_S = 15       # seconds
BYTES_PER_SAMPLE = 4  # float32

# All sampling frequencies supported by arm()
SUPPORTED_SAMPLING_RATES = [512, 1024, 2048, 4096]


def _read_bunv_numpts(filepath):
    """
    Parse a .bunv (UFF 58b) file and return the list of sample counts, one per
    channel (axis) dataset found in the file.

    The .bunv format uses UFF Dataset 58b (binary variant). Datasets are separated
    by back-to-back '    -1' delimiter lines. The type line immediately after the
    delimiters has the form:

        58b  <n>  <ordDataType>  <nHeaderLines>  <byteCount>  ...

    where byteCount = numSamples × bytesPerSample (4 for float32, 8 for float64).
    """
    numpts = []
    with open(filepath, 'rb') as f:
        while True:
            raw = f.readline()
            if not raw:
                break
            line = raw.decode('latin-1', errors='ignore').rstrip('\r\n')
            if line.strip() != '-1':
                continue

            # Found a '-1' delimiter – read forward until a non-(-1) line is found;
            # that is the dataset type line (handles back-to-back -1 separators).
            type_line = ''
            while True:
                raw2 = f.readline()
                if not raw2:
                    break
                type_line = raw2.decode('latin-1', errors='ignore').rstrip('\r\n')
                if type_line.strip() != '-1':
                    break
                type_line = ''

            if not type_line:
                break

            tokens = type_line.split()
            if not tokens or not tokens[0].startswith('58'):
                continue

            # Type line: 58b <n> <ordDataType> <nHeaderLines> <byteCount> ...
            try:
                ord_type = int(tokens[2])   # 2 = float32, 4 = float64
                num_bytes = int(tokens[4])
                n_header = int(tokens[3])
            except (IndexError, ValueError):
                continue

            bytes_per_sample = 4 if ord_type == 2 else 8
            numpt = num_bytes // bytes_per_sample
            numpts.append(numpt)

            # Skip ASCII header lines, then seek past the binary data block
            for _ in range(n_header):
                f.readline()
            f.seek(num_bytes, os.SEEK_CUR)

    return numpts


@pytest.mark.parametrize("sampling_rate", SUPPORTED_SAMPLING_RATES)
def test_timeseries_axis_sample_counts(molecu, sampling_rate):
    """
    Record at the given sampling rate with FFT enabled, download the timeseries .bunv file,
    and assert that:
      1. The file contains num_sensors × 3 datasets (one per axis per sensor).
      2. Every axis dataset header reports exactly sampling_rate × DURATION_S samples.
    """
    expected_samples = sampling_rate * DURATION_S

    molecu.arm(sampling_rate, DURATION_S, True, f"E2E {sampling_rate}Sa/s Test")
    molecu.record()
    molecu.downloadMeasurements(N=1, FFT=False)

    measurements = molecu.get_records()
    _, measurement = measurements[-1]

    bunv_path = measurement.TestFileName
    assert bunv_path, "TestFileName is empty — measurement was not saved to disk"

    numpts = _read_bunv_numpts(bunv_path)
    assert numpts, f"No UFF 58 datasets found in {bunv_path}"

    num_sensors = len(measurement.SensorInfo)
    expected_datasets = num_sensors * 3  # x, y, z per sensor
    assert len(numpts) == expected_datasets, (
        f"[{sampling_rate} Sa/s] Expected {expected_datasets} datasets "
        f"({num_sensors} sensors × 3 axes), got {len(numpts)}"
    )

    for i, numpt in enumerate(numpts):
        assert numpt == expected_samples, (
            f"[{sampling_rate} Sa/s] Dataset {i} (axis): "
            f"{numpt} samples ({numpt * BYTES_PER_SAMPLE} bytes) in file, "
            f"expected {expected_samples} ({expected_samples * BYTES_PER_SAMPLE} bytes)"
        )
