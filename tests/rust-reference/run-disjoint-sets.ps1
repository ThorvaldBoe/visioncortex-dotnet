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
    use super::disjoint_sets::{group_by, group_by_cached_key, Forests, Label};

    #[test]
    fn public_label_debug_order_and_usize_conversion_match_the_baseline() {
        let label = Label::from(7usize);
        assert_eq!(format!("{:?}", label), "Label(7)");
        assert!(Label::from(2usize) < Label::from(3usize));
        #[cfg(target_pointer_width = "64")]
        {
            assert_eq!(format!("{:?}", Label::from((1usize << 32) + 7)), "Label(7)");
            assert_eq!(format!("{:?}", Label::from(usize::MAX)), "Label(4294967295)");
        }
    }

    #[test]
    fn full_group_outputs_and_cached_key_evaluation_match_the_baseline() {
        let values: Vec<i32> = vec![0, 1, 2, 9, 10, 20, 20];
        let expected = vec![vec![20, 20], vec![10, 9], vec![2, 1, 0]];
        let groups = group_by(values.clone(), |a, b| (a - b).abs() <= 1);
        assert_eq!(groups, expected);
        let calls = std::cell::Cell::new(0);
        let cached = group_by_cached_key(values, |value| { calls.set(calls.get() + 1); *value }, |a, b| (a - b).abs() <= 1);
        assert_eq!(cached, expected);
        assert_eq!(calls.get(), 7);
    }

    #[test]
    fn duplicate_sets_unknown_unions_and_missing_group_items_match_the_baseline() {
        let mut forest = Forests::new();
        forest.make_set(5); forest.make_set(5); forest.make_set(8);
        forest.union(&5, &99); forest.union(&99, &8);
        assert_eq!(forest.count_sets(), 2);
        assert_ne!(forest.find_set(&5), forest.find_set(&8));
        let mut groups = forest.group_items(&[5, 99, 8, 99]);
        groups.sort_by_key(|group| group[0]);
        assert_eq!(groups, vec![vec![0], vec![1, 3], vec![2]]);
    }

    #[test]
    fn deterministic_union_sequence_pins_all_representatives_and_memberships() {
        let mut forest = Forests::new();
        for item in 0..16usize { forest.make_set(item); }
        let mut state = 0x00c0ffeeu32;
        for _ in 0..40 {
            state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
            let a = (state % 16) as usize;
            state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
            let b = (state % 16) as usize;
            forest.union(&a, &b);
        }
        let roots = (0..16usize).map(|item| format!("{:?}", forest.find_set(&item).unwrap())).collect::<Vec<_>>();
        println!("roots={roots:?}");
        assert_eq!(roots, vec!["Label(0)", "Label(12)", "Label(2)", "Label(6)", "Label(4)", "Label(0)", "Label(6)", "Label(10)", "Label(8)", "Label(4)", "Label(10)", "Label(14)", "Label(12)", "Label(8)", "Label(14)", "Label(2)"]);
        let mut groups = forest.group_items(&(0..16usize).collect::<Vec<_>>());
        for group in groups.iter_mut() { group.sort_unstable(); }
        groups.sort();
        println!("groups={groups:?}");
        assert_eq!(groups, vec![vec![0, 5], vec![1, 12], vec![2, 15], vec![3, 6], vec![4, 9], vec![7, 10], vec![8, 13], vec![11, 14]]);
    }
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned disjoint-set tests' }
& $testExecutable --nocapture
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex disjoint-set tests failed' }
