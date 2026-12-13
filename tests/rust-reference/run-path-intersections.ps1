$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\path-intersections'
$sourceFile = Join-Path $targetRoot 'util.rs'
$wrapperFile = Join-Path $targetRoot 'path-intersections-reference.rs'
$executable = Join-Path $targetRoot 'path-intersections.exe'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Paths\intersections.snap'

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/path/util.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read path/util.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8
$includePath = $sourceFile.Replace('\', '/')
$wrapper = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot 'path-intersections.rs')).Replace('__PINNED_PATH_UTIL__', $includePath)
[System.IO.File]::WriteAllText($wrapperFile, $wrapper, [System.Text.UTF8Encoding]::new($false))

rustc --edition=2018 $wrapperFile -o $executable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile pinned path/util.rs intersection oracle' }
$lines = @(& $executable)
if ($LASTEXITCODE -ne 0) { throw 'Pinned path intersection oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"

if ($args -contains '-UpdateFixture') {
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
    exit 0
}

$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw "Pinned path intersection output differs from $fixture" }
Write-Host 'Seeded and edge-case path intersection outputs match exact-baseline util.rs.'
