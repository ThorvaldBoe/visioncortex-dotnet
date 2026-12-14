mod baseline_cases {
    #[path = "../../../target/rust-reference/color-cluster-full-output-cases.rs"]
    mod cases;

    pub fn emit_all() { cases::emit_all(); }
}

fn main() { baseline_cases::emit_all(); }
