use visioncortex::disjoint_sets::Forests;

fn main() {
    for seed in [0x00c0ffeeu32, 0x12345678, 0xdeadbeef, 0x0badf00d] {
        let mut forest = Forests::new();
        for item in 0..512u32 { forest.make_set(item); }
        let mut state = seed;
        for operation in 0..4096u32 {
            state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
            let mut a = state % 512;
            state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
            let mut b = state % 512;
            if operation % 31 == 0 { a += 512; }
            if operation % 47 == 0 { b += 512; }
            forest.union(&a, &b);
        }
        let roots = (0..512u32)
            .map(|item| format!("{:?}", forest.find_set(&item).unwrap()))
            .collect::<Vec<_>>();
        let query = (0..512u32).chain([9000, 9001, 9000]).collect::<Vec<_>>();
        let mut groups = forest.group_items(&query);
        for group in groups.iter_mut() { group.sort_unstable(); }
        groups.sort();
        let groups = groups.iter().map(|group| group.iter().map(usize::to_string).collect::<Vec<_>>().join(",")).collect::<Vec<_>>().join(";");
        println!("[seed={seed:08x}] sets={}", forest.count_sets());
        println!("roots={}", roots.join(","));
        println!("groups={groups}");
    }

    let mut forest = Forests::new();
    for item in 0..1024u32 { forest.make_set(item); }
    let mut state = 0xa551_1024u32;
    for operation in 0..16384u32 {
        state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
        let mut a = state % 1024;
        state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
        let mut b = state % 1024;
        if operation % 17 == 0 { a += 1024; }
        if operation % 29 == 0 { b += 1024; }
        forest.union(&a, &b);
    }
    let roots = (0..1024u32).map(|item| format!("{:?}", forest.find_set(&item).unwrap())).collect::<Vec<_>>();
    let query = (0..1024u32).chain([9000, 9001, 9000]).collect::<Vec<_>>();
    let mut groups = forest.group_items(&query);
    for group in groups.iter_mut() { group.sort_unstable(); }
    groups.sort();
    let groups = groups.iter().map(|group| group.iter().map(usize::to_string).collect::<Vec<_>>().join(",")).collect::<Vec<_>>().join(";");
    println!("[seed=a5511024] sets={}", forest.count_sets());
    println!("roots={}", roots.join(","));
    println!("groups={groups}");

    let mut forest = Forests::new();
    for item in 0..4096u32 { forest.make_set(item); }
    let mut state = 0x4c41_5247u32;
    for operation in 0..65536u32 {
        state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
        let mut a = state % 4096;
        state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
        let mut b = state % 4096;
        if operation % 13 == 0 { a += 4096; }
        if operation % 23 == 0 { b += 4096; }
        forest.union(&a, &b);
    }
    let roots = (0..4096u32).map(|item| format!("{:?}", forest.find_set(&item).unwrap())).collect::<Vec<_>>();
    let query = (0..4096u32).chain([9000, 9001, 9000]).collect::<Vec<_>>();
    let mut groups = forest.group_items(&query);
    for group in groups.iter_mut() { group.sort_unstable(); }
    groups.sort();
    let groups = groups.iter().map(|group| group.iter().map(usize::to_string).collect::<Vec<_>>().join(",")).collect::<Vec<_>>().join(";");
    println!("[seed=large4096] sets={}", forest.count_sets());
    println!("roots={}", roots.join(","));
    println!("groups={groups}");

    let mut forest = Forests::new();
    for item in 0..16384u32 { forest.make_set(item); }
    let mut state = 0x4341_5031u32;
    for operation in 0..262144u32 {
        state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
        let mut a = state % 16384;
        state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
        let mut b = state % 16384;
        if operation % 31 == 0 { a += 16384; }
        if operation % 47 == 0 { b += 16384; }
        forest.union(&a, &b);
    }
    let roots = (0..16384u32).map(|item| format!("{:?}", forest.find_set(&item).unwrap())).collect::<Vec<_>>();
    let query = (0..16384u32).chain([9000, 9001, 9000]).collect::<Vec<_>>();
    let mut groups = forest.group_items(&query);
    for group in groups.iter_mut() { group.sort_unstable(); }
    groups.sort();
    let groups = groups.iter().map(|group| group.iter().map(usize::to_string).collect::<Vec<_>>().join(",")).collect::<Vec<_>>().join(";");
    println!("[seed=capacity16384] sets={}", forest.count_sets());
    println!("roots={}", roots.join(","));
    println!("groups={groups}");
}
