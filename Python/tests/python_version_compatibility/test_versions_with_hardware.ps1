# Test 512 Sa/s end-to-end recording across all supported Python versions.
# Each version gets a clean venv and editable install from pyproject.toml.
#
# Usage:
#   cd Python
#   .\tests\python_version_compatibility\test_versions_with_hardware.ps1
#   .\tests\python_version_compatibility\test_versions_with_hardware.ps1 -ComPort 15

param(
    [int]$ComPort
)

$versions = @('3.11', '3.12', '3.13', '3.14')
$testVenv = ".venv-test"
$failed = @()

$comPortArgs = @()
if ($ComPort) {
    $comPortArgs = @("--com-port", $ComPort)
}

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

    # Clean editable install + pytest (like a user would)
    uv pip install -e . pytest --python $testVenv --quiet
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Failed to install dependencies for Python $v" -ForegroundColor Red
        $failed += $v
        continue
    }

    # Run the 512 Sa/s test
    & "$testVenv\Scripts\python" -m pytest tests/test_e2e_record_fft.py -k "512" -v @comPortArgs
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
