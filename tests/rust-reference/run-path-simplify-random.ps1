$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\path-simplify-random'
$sourceFile = Join-Path $targetRoot 'simplify.rs'
$wrapperFile = Join-Path $targetRoot 'path-simplify-random.rs'

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/path/simplify.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read path/simplify.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8
$includePath = $sourceFile.Replace('\', '/')
$wrapper = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot 'path-simplify-random.rs')).Replace('__PINNED_SIMPLIFY__', $includePath)
[System.IO.File]::WriteAllText($wrapperFile, $wrapper, [System.Text.UTF8Encoding]::new($false))

foreach ($profile in @('debug', 'release')) {
    $fixture = Join-Path $repoRoot "tests\VisionCortex.Tests\Fixtures\Paths\simplify-random-$profile.snap"
    $executable = Join-Path $targetRoot "path-simplify-random-$profile.exe"
    $flags = if ($profile -eq 'debug') { @('-C', 'debug-assertions=yes', '-C', 'overflow-checks=yes') } else { @('-C', 'opt-level=3', '-C', 'debug-assertions=no', '-C', 'overflow-checks=no') }
    & rustc --edition=2018 @flags $wrapperFile -o $executable
    if ($LASTEXITCODE -ne 0) { throw "Could not compile pinned path simplification $profile oracle" }
    $lines = @(& $executable)
    if ($LASTEXITCODE -ne 0) { throw "Pinned path simplification $profile oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($args -contains '-UpdateFixture') {
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
        if ($actual -cne $expected) { throw "Path simplification $profile output differs from $fixture" }
    }
}

if ($args -contains '-UpdateFixture') { Write-Host 'Updated pinned Rust path simplification fixtures.' }
else { Write-Host 'Seeded path simplification outputs and panic outcomes match pinned Rust Debug and Release.' }
