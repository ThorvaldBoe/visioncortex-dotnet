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

    #[test]
    fn native_sized_indices_keep_large_linear_values_and_out_of_range_semantics() {
        let mut field = Field::with_initial(3, 2, 7i32);
        let y = 1_500_000_000usize;
        let index = field.index_at(0, y);
        assert_eq!(index, 4_500_000_000usize);
        assert_eq!(field.locate(index), (0, y));
        assert_eq!(field.peek(index), None);
        assert_eq!(field.peek_mut(index), None);
        assert_eq!(field.get(index), None);
        assert_eq!(field.replace(index, 9), None);
        field.set(index, &9);
        assert_eq!(field.peek(0), Some(&7));
    }
}
'@
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

rustc --edition=2018 --test $sourceFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned field tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex field tests failed' }
