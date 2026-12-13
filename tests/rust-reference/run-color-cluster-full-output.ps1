$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$source = Join-Path $repoRoot 'target\rust-reference\source-0062088c89645aac76c00e066deb7e8f53980dd7\tests\color_clusters_parity.rs'
$fixtureDirectory = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\ColorClusters'
$wrapperSource = Join-Path $repoRoot 'target\rust-reference\color-cluster-full-output-cases.rs'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
if (-not (Test-Path -LiteralPath $source)) { throw 'Run tests/rust-reference/run.ps1 first to archive the exact pinned VisionCortex source.' }

$wrapper = @'

pub fn emit_all() {
    for (name, image, config, _) in cases() {
        let clusters = Runner::new(config, image).run();
        let view = clusters.view();
        println!("@@BEGIN|{name}");
        println!("case {name}");
        println!("size {}x{}", view.width, view.height);
        println!("output_len {}", view.clusters_output.len());
        println!("cluster_indices {}", view.cluster_indices.iter()
            .map(|index| index.0.to_string()).collect::<Vec<_>>().join(","));
        let raster = view.to_color_image();
        println!("raster_rgba {}", raster.pixels.iter()
            .map(|byte| format!("{byte:02x}")).collect::<String>());
        println!("clusters:");
        for (ordinal, cluster) in view.iter().enumerate() {
            let color = cluster.color();
            let residue = cluster.residue_color();
            println!(
                "  {}: area={} color={},{},{},{} residue={},{},{},{} rect={},{},{},{} depth={} holes={} num_holes={}",
                ordinal,
                cluster.area(),
                color.r, color.g, color.b, color.a,
                residue.r, residue.g, residue.b, residue.a,
                cluster.rect.left, cluster.rect.top, cluster.rect.right, cluster.rect.bottom,
                cluster.depth,
                cluster.holes.len(),
                cluster.num_holes,
            );
        }
        println!("@@END");
    }
}
'@
$sourceText = [System.IO.File]::ReadAllText($source)
$sourceText = [regex]::Replace($sourceText, '(?m)^    v\r?\n}', @'
    // Cross the u16 pixel-count boundary with one complete, nonempty image.
    v.push(("solid_257_area_boundary".into(), img_solid(257, 257, Color::new(90, 140, 190)), base_config(), false));

    v
}

// ---------------------------------------------------------------------------
// Golden file plumbing
'@)
[System.IO.File]::WriteAllText($wrapperSource, $sourceText + $wrapper, [System.Text.UTF8Encoding]::new($false))

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'color-cluster-full-output')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned $profile full color-cluster oracle failed" }

    $currentName = $null
    $currentLines = [System.Collections.Generic.List[string]]::new()
    foreach ($line in $lines) {
        if ($line.StartsWith('@@BEGIN|')) {
            if ($null -ne $currentName) { throw "Nested color-cluster snapshot before end of $currentName" }
            $currentName = $line.Substring(8)
            $currentLines.Clear()
        } elseif ($line -eq '@@END') {
            if ($null -eq $currentName) { throw 'Color-cluster snapshot end marker without begin marker' }
            $actual = [string]::Join("`n", $currentLines) + "`n"
            $fixture = Join-Path $fixtureDirectory "$currentName.snap"
            if ($profile -eq 'debug') {
                [System.IO.File]::WriteAllText("$fixture.$profile", $actual, [System.Text.UTF8Encoding]::new($false))
            } else {
                $debug = [System.IO.File]::ReadAllText("$fixture.debug").Replace("`r`n", "`n")
                if ($debug -cne $actual) { throw "Rust Debug/Release full outputs differ for $currentName" }
                if ($args -contains '-UpdateFixture') {
                    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
                } else {
                    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
                    if ($expected -cne $actual) { throw "Pinned Rust full output differs for $currentName" }
                }
                Remove-Item -LiteralPath "$fixture.debug"
            }
            $currentName = $null
        } elseif ($null -ne $currentName) {
            $currentLines.Add([string]$line)
        }
    }
    if ($null -ne $currentName) { throw "Missing end marker for color-cluster snapshot $currentName" }
}

if ($args -contains '-UpdateFixture') {
    Write-Host 'Updated all 29 complete color-cluster snapshots from pinned Rust Debug/Release outputs.'
} else {
    Write-Host 'All 29 complete color-cluster snapshots match pinned Rust Debug and Release.'
}
