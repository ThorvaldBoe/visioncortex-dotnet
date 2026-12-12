$ErrorActionPreference = 'Stop'

$runners = Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'run-*.ps1' -File |
    Where-Object { $_.Name -ne 'run-standalone.ps1' } |
    Sort-Object Name

if ($runners.Count -eq 0) { throw "No standalone Rust reference runners found in $PSScriptRoot" }

foreach ($runner in $runners) {
    Write-Host "==> $($runner.Name)"
    & $runner.FullName
    if ($LASTEXITCODE -ne 0) { throw "Standalone Rust reference runner failed: $($runner.Name)" }
}

Write-Host "All $($runners.Count) standalone Rust reference runners passed."
