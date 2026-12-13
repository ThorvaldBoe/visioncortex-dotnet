$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$scratch = Join-Path $repoRoot 'target\rust-reference\sampler-overflow'
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
$sourcePath = Join-Path $scratch 'sampler.rs'
$source = & git -C $sourceRepo show "${baseline}:src/sampler.rs"
if ($LASTEXITCODE -ne 0) { throw 'Could not read pinned VisionCortex sampler.rs' }
[System.IO.File]::WriteAllText($sourcePath, [string]::Join("`n", $source) + "`n", [System.Text.UTF8Encoding]::new($false))
$sourceInclude = $sourcePath.Replace('\', '/')
$wrapper = @"
#[derive(Clone, Copy, Default)]
pub struct Pixel { pub r: u8 }
#[derive(Clone, Copy, Default)]
pub struct BoundingRect { pub left: i32, pub top: i32, pub right: i32, pub bottom: i32 }
impl BoundingRect {
    pub fn width(&self) -> i32 { self.right - self.left }
    pub fn height(&self) -> i32 { self.bottom - self.top }
    pub fn is_empty(&self) -> bool { self.width() <= 0 || self.height() <= 0 }
    pub fn new_x_y_w_h(x: i32, y: i32, w: i32, h: i32) -> Self { Self { left:x, top:y, right:x+w, bottom:y+h } }
}
#[derive(Clone)]
pub struct BinaryImage { pub width: usize, pub height: usize, pixels: Vec<bool> }
impl BinaryImage {
    pub fn new_w_h(width: usize, height: usize) -> Self { Self { width, height, pixels: vec![false; width*height] } }
    pub fn get_pixel(&self, x: usize, y: usize) -> bool { self.pixels[y*self.width+x] }
    pub fn get_pixel_safe(&self, x: i32, y: i32) -> bool { x >= 0 && y >= 0 && (x as usize) < self.width && (y as usize) < self.height && self.get_pixel(x as usize,y as usize) }
    pub fn set_pixel(&mut self, x: usize, y: usize, value: bool) { self.pixels[y*self.width+x]=value; }
    pub fn crop_with_rect(&self, rect: BoundingRect) -> Self { let mut out=Self::new_w_h(rect.width() as usize,rect.height() as usize); for y in 0..out.height { for x in 0..out.width { out.set_pixel(x,y,self.get_pixel_safe(rect.left+x as i32,rect.top+y as i32)); } } out }
    pub fn bounding_rect(&self) -> BoundingRect { BoundingRect::new_x_y_w_h(0,0,self.width as i32,self.height as i32) }
}
pub struct ColorImage { pub width: usize, pub height: usize, pixels: Vec<Pixel> }
impl ColorImage {
    pub fn new_w_h(width: usize, height: usize) -> Self { Self { width, height, pixels: vec![Pixel::default();width*height] } }
    pub fn get_pixel_at(&self, i: usize) -> Pixel { self.pixels[i] }
    pub fn get_pixel(&self, x: usize, y: usize) -> Pixel { self.pixels[y*self.width+x] }
}
#[path = "$sourceInclude"] mod sampler;
use sampler::{BinaryImageSampler, GrayscaleSampler};
use std::panic::{catch_unwind, AssertUnwindSafe};
fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let size=4105usize;
    let image=ColorImage::new_w_h(size,size);
    let sampler=GrayscaleSampler::new_with_size(&image,size);
    let result=catch_unwind(AssertUnwindSafe(|| sampler.sample(0,0,size,size)));
    match result { Ok(value)=>println!("sample={value}"), Err(_)=>println!("sample=panic") }
    let mut tiny=BinaryImage::new_w_h(1,1);
    tiny.set_pixel(0,0,true);
    let wide_crop=BoundingRect::new_x_y_w_h(0,0,i32::MAX,i32::MAX);
    let result=catch_unwind(AssertUnwindSafe(|| BinaryImageSampler::resample_square_image(&tiny,wide_crop,3)));
    match result { Ok(image)=>println!("wide-crop={}",image.pixels.iter().map(|p| if *p { '*' } else { '-' }).collect::<String>()), Err(_)=>println!("wide-crop=panic") }
    let mut destination=BinaryImage::new_w_h(3,3);
    let result=catch_unwind(AssertUnwindSafe(|| BinaryImageSampler::resample_image_with_crop_to_image(&tiny,wide_crop,&mut destination,BoundingRect::new_x_y_w_h(0,0,3,3))));
    match result { Ok(())=>println!("wide-source={}",destination.pixels.iter().map(|p| if *p { '*' } else { '-' }).collect::<String>()), Err(_)=>println!("wide-source=panic") }

    let asymmetric_crops = [
        ("wide-axis", BoundingRect::new_x_y_w_h(0,0,i32::MAX,1)),
        ("tall-axis", BoundingRect::new_x_y_w_h(0,0,1,i32::MAX)),
        ("wide-offset", BoundingRect::new_x_y_w_h(-100,50,i32::MAX,1)),
        ("tall-offset", BoundingRect::new_x_y_w_h(50,-100,1,i32::MAX)),
    ];
    for (name,crop) in asymmetric_crops {
        let result=catch_unwind(AssertUnwindSafe(|| BinaryImageSampler::resample_square_image(&tiny,crop,3)));
        match result { Ok(image)=>println!("square-{name}={}",image.pixels.iter().map(|p| if *p { '*' } else { '-' }).collect::<String>()), Err(_)=>println!("square-{name}=panic") }
        let mut destination=BinaryImage::new_w_h(3,3);
        let result=catch_unwind(AssertUnwindSafe(|| BinaryImageSampler::resample_image_with_crop_to_image(&tiny,crop,&mut destination,BoundingRect::new_x_y_w_h(0,0,3,3))));
        match result { Ok(())=>println!("source-{name}={}",destination.pixels.iter().map(|p| if *p { '*' } else { '-' }).collect::<String>()), Err(_)=>println!("source-{name}=panic") }
    }
}
"@
$wrapperPath = Join-Path $scratch 'main.rs'
[System.IO.File]::WriteAllText($wrapperPath, $wrapper, [System.Text.UTF8Encoding]::new($false))
$updateFixture = $args -contains '-UpdateFixture'
foreach ($configuration in @('debug', 'release')) {
    $binary = Join-Path $scratch "sampler-overflow-$configuration.exe"
    $rustFlags = if ($configuration -eq 'debug') { @('-C', 'overflow-checks=yes') } else { @('-C', 'opt-level=3', '-C', 'overflow-checks=no') }
    & rustc $wrapperPath @rustFlags '-o' $binary
    if ($LASTEXITCODE -ne 0) { throw "Could not compile pinned sampler overflow $configuration oracle" }
    $lines = @(& $binary)
    if ($LASTEXITCODE -ne 0) { throw "Pinned sampler overflow $configuration oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    $fixture = Join-Path $repoRoot "tests\VisionCortex.Tests\Fixtures\Samplers\overflow-$configuration.snap"
    if ($updateFixture) {
        New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
        if ($actual -cne $expected) { throw "Grayscale sampler overflow differs from $fixture" }
    }
}
Write-Host 'Pinned grayscale sampler sum overflow matches Rust Debug and Release.'
