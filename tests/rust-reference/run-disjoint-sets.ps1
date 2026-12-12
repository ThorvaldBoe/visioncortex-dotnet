$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\disjoint-sets'
$sourceFile = Join-Path $targetRoot 'disjoint_sets.rs'
$wrapperFile = Join-Path $targetRoot 'disjoint_sets_reference.rs'
$testExecutable = Join-Path $targetRoot 'disjoint-sets-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/disjoint_sets.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read disjoint_sets.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

@'
#[path = "disjoint_sets.rs"]
mod disjoint_sets;

#[cfg(test)]
mod label_tests {
    use super::disjoint_sets::Label;

    #[test]
    fn public_label_debug_order_and_usize_conversion_match_the_baseline() {
        let label = Label::from(7usize);
        assert_eq!(format!("{:?}", label), "Label(7)");
        assert!(Label::from(2usize) < Label::from(3usize));
    }
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned disjoint-set tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex disjoint-set tests failed' }
