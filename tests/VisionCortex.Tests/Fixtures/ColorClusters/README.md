# Color-cluster Rust parity fixtures

These 28 `.snap` files are copied from `tests/parity/` at VisionCortex 0.9.3 source commit `0062088c89645aac76c00e066deb7e8f53980dd7` (the commit recorded by the published crate; it is not tagged `0.9.3`). The C# parity tests reproduce each procedural image and `RunnerConfig` case from `tests/color_clusters_parity.rs` at that same source object.

Each C# test compares the complete ordered cluster summary, a hash over every raw pixel-to-cluster label, and a hash over every rendered RGBA byte. Two upstream snapshots also include SVG path text; this current clustering slice compares their complete color-clustering section and leaves SVG parity for the path port.
