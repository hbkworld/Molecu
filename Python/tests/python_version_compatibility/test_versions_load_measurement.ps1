# Test that the latest measurement loads correctly across all supported Python versions.
# No gateway or sensor hardware is required — only the MolecuLib database.
# Each version gets a clean venv and editable install from pyproject.toml.
#
# Usage:
#   cd Python
#   .\test_versions_load_measurement.ps1

$versions = @('3.11', '3.12', '3.13', '3.14')
$testVenv = ".venv-test"
$failed = @()

# Pre-install all Python versions via uv (no elevation needed)
Write-Host "Installing Python versions..." -ForegroundColor Cyan
uv python install $versions
if ($LASTEXITCODE -ne 0) {
    Write-Host "Failed to install Python versions" -ForegroundColor Red
    exit 1
}

foreach ($v in $versions) {
    Write-Host "`n=== Python $v ===" -ForegroundColor Cyan

    # Create a fresh venv
    uv venv $testVenv --python $v --clear --quiet
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Failed to create venv for Python $v" -ForegroundColor Red
        $failed += $v
        continue
    }

    # Clean editable install + pytest + numpy (needed for load_timeseries)
    uv pip install -e . pytest numpy --python $testVenv --quiet
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Failed to install dependencies for Python $v" -ForegroundColor Red
        $failed += $v
        continue
    }

    # Run the load measurement test
    & "$testVenv\Scripts\python" -m pytest tests/test_load_measurement.py -v
    if ($LASTEXITCODE -ne 0) {
        $failed += $v
    }

    Write-Host "Python $v result: $(if ($LASTEXITCODE -eq 0) {'PASS'} else {'FAIL'})" `
        -ForegroundColor $(if ($LASTEXITCODE -eq 0) {'Green'} else {'Red'})
}

# Cleanup
if (Test-Path $testVenv) {
    Remove-Item -Recurse -Force $testVenv
}

# Summary
Write-Host "`n=== Summary ===" -ForegroundColor Cyan
if ($failed.Count -eq 0) {
    Write-Host "All versions passed" -ForegroundColor Green
} else {
    Write-Host "Failed versions: $($failed -join ', ')" -ForegroundColor Red
    exit 1
}
