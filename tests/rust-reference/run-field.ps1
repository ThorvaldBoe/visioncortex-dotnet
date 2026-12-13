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

    #[test]
    fn native_dimensions_are_preserved_for_empty_fields() {
        let width = i32::MAX as usize + 1;
        let field = Field::<i32>::with_vec(width, 0, Vec::new()).unwrap();
        assert_eq!(field.width(), width);
        assert_eq!(field.height(), 0);
        assert_eq!(field.index_at(0, 1), width);
        assert_eq!(field.locate(width), (0, 1));
        assert!(Field::<i32>::with_vec(width, 1, Vec::new()).is_none());

        let initialized = Field::with_initial(width, 0, 7i32);
        let defaults = Field::<i32>::with_default(width, 0);
        assert_eq!(initialized.width(), width);
        assert_eq!(defaults.width(), width);
        assert_eq!(initialized.iter().count(), 0);
        assert_eq!(defaults.iter().count(), 0);

        let maximum_width = Field::<i32>::with_vec(usize::MAX, 0, Vec::new()).unwrap();
        assert_eq!(maximum_width.width(), usize::MAX);
        assert_eq!(maximum_width.index_at(0, 1), usize::MAX);
    }

    #[cfg(debug_assertions)]
    #[test]
    #[should_panic]
    fn native_dimension_product_overflow_panics_in_debug() {
        let _ = Field::<i32>::with_vec(usize::MAX, 2, Vec::new());
    }

    #[cfg(not(debug_assertions))]
    #[test]
    fn native_dimension_product_wraps_in_release() {
        assert!(Field::<i32>::with_vec(usize::MAX, 2, Vec::new()).is_none());
    }

    #[cfg(debug_assertions)]
    #[test]
    #[should_panic]
    fn native_sized_index_multiplication_overflow_panics_in_debug() {
        let field = Field::with_initial(3, 2, 7i32);
        let _ = field.index_at(0, usize::MAX);
    }

    #[cfg(not(debug_assertions))]
    #[test]
    fn native_sized_index_multiplication_wraps_in_release() {
        let field = Field::with_initial(3, 2, 7i32);
        assert_eq!(field.index_at(0, usize::MAX), usize::MAX - 2);
    }

    #[cfg(debug_assertions)]
    #[test]
    #[should_panic]
    fn native_sized_index_addition_overflow_panics_in_debug() {
        let field = Field::with_initial(3, 2, 7i32);
        let _ = field.index_at(1, usize::MAX / 3);
    }

    #[cfg(not(debug_assertions))]
    #[test]
    fn native_sized_index_addition_wraps_in_release() {
        let field = Field::with_initial(3, 2, 7i32);
        assert_eq!(field.index_at(1, usize::MAX / 3), 0);
    }
}
'@
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

$debugExecutable = Join-Path $targetRoot 'field-tests-debug.exe'
$releaseExecutable = Join-Path $targetRoot 'field-tests-release.exe'
rustc --edition=2018 --test $sourceFile -o $debugExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned Field Debug tests' }
& $debugExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Field Debug tests failed' }

rustc --edition=2018 --test -C opt-level=3 -C debug-assertions=no $sourceFile -o $releaseExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned Field Release tests' }
& $releaseExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Field Release tests failed' }
