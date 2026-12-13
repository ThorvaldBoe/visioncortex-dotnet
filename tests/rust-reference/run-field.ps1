$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\field'
$sourceFile = Join-Path $targetRoot 'field.rs'
$testExecutable = Join-Path $targetRoot 'field-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/field.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read field.rs from VisionCortex $baseline" }
$source += @'

#[cfg(test)]
mod parity_tests {
    use super::Field;

    #[test]
    fn large_native_dimension_product_does_not_overflow_i32() {
        assert!(Field::<i32>::with_vec(i32::MAX as usize, i32::MAX as usize, Vec::new()).is_none());
    }
}
'@
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

rustc --edition=2018 --test $sourceFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned field tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex field tests failed' }
