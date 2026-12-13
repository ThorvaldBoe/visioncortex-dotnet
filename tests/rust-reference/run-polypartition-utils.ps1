$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\polypartition-utils'
$wrapperFile = Join-Path $targetRoot 'polypartition_utils_reference.rs'
$testExecutable = Join-Path $targetRoot 'polypartition-utils-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) { throw "VisionCortex full clone not found at $sourceRepo" }
New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$includes = @{}
foreach ($file in @('general_util', 'monotone_util', 'ear_clipping_util', 'optimal_dp_util')) {
    $contents = git -C $sourceRepo show "${baseline}:src/polypartition/util/$file.rs"
    if ($LASTEXITCODE -ne 0) { throw "Could not read $file.rs from VisionCortex $baseline" }
    $path = Join-Path $targetRoot "$file.rs"
    Set-Content -LiteralPath $path -Value $contents -Encoding utf8
    $includes[$file] = $path.Replace('\', '/')
}

@"
#![allow(dead_code)]
use std::ops::{Add,Sub,Div};
#[derive(Clone,Copy,Debug,Default,PartialEq)] pub struct PointF64 { pub x:f64,pub y:f64 }
impl PointF64 { pub fn new(x:f64,y:f64)->Self{Self{x,y}} pub fn norm(&self)->f64{(self.x*self.x+self.y*self.y).sqrt()} pub fn dot(&self,o:Self)->f64{self.x*o.x+self.y*o.y} }
impl Add for PointF64 {type Output=Self;fn add(self,o:Self)->Self{Self::new(self.x+o.x,self.y+o.y)}}
impl Sub for PointF64 {type Output=Self;fn sub(self,o:Self)->Self{Self::new(self.x-o.x,self.y-o.y)}}
impl Div<f64> for PointF64 {type Output=Self;fn div(self,d:f64)->Self{Self::new(self.x/d,self.y/d)}}
pub mod polypartition {
    use crate::PointF64;
    #[derive(Clone,Copy,Debug,Default,PartialEq)] pub enum VertexType { #[default] Null, Regular, Start, End, Split, Merge }
    #[derive(Clone,Debug,Default,PartialEq)] pub struct PartitionVertexInfo { pub is_active:bool,pub is_convex:bool,pub is_ear:bool,pub p:PointF64,pub angle:f64 }
    #[derive(Clone,Debug,Default,PartialEq)] pub struct PartitionVertex { pub info:PartitionVertexInfo,pub previous:usize,pub next:usize }
    impl PartitionVertex { pub fn get_info(&self)->PartitionVertexInfo{self.info.clone()} }
    pub mod util {
        include!(r#"$($includes['general_util'])"#);
        pub mod monotone { include!(r#"$($includes['monotone_util'])"#); }
        pub mod ear { include!(r#"$($includes['ear_clipping_util'])"#); }
        pub mod optimal { include!(r#"$($includes['optimal_dp_util'])"#); }
        pub use monotone::*; pub use ear::*; pub use optimal::*;
    }
}
#[cfg(test)] mod tests {
    use crate::PointF64;
    use crate::polypartition::util::{EdgeVec,ScanLineEdge,add_diagonal,is_above,Diagonal,DPState};
    use crate::polypartition::{VertexType};
    use crate::polypartition::util::MonotoneVertex;
    #[test] fn edge_vector_duplicate_and_removal_contract() {
        let mut edges=EdgeVec::default();
        let low=ScanLineEdge{index:1,p1:PointF64::new(0.,0.),p2:PointF64::new(0.,3.)};
        let high=ScanLineEdge{index:4,p1:PointF64::new(0.,4.),p2:PointF64::new(0.,7.)};
        assert!(edges.insert(low.clone()).is_some()); assert!(edges.insert(high.clone()).is_some());
        assert!(edges.insert(ScanLineEdge{index:2,..low.clone()}).is_none());
        assert_eq!(edges.len(),2); assert!(edges.find(&low).is_ok());
        assert_eq!(edges.lower_bound(&ScanLineEdge{index:0,p1:PointF64::new(0.,8.),p2:PointF64::new(0.,9.)}),2);
        edges.remove(&high); assert_eq!(edges.len(),1);
    }
    #[test] fn public_sweep_and_optimal_helpers_are_available() {
        assert!(is_above(&PointF64::new(1.,0.),&PointF64::new(2.,0.)));
        assert_eq!(Diagonal::new(3,7).index_1,3);
        assert!(!DPState::default().visible);
    }
    #[test] fn add_diagonal_updates_both_cycles_and_edge_indices() {
        let mut vertices=vec![MonotoneVertex::default();6];
        for i in 0..4 { vertices[i].p=PointF64::new(i as f64,(i%2) as f64);vertices[i].previous=(i+3)%4;vertices[i].next=(i+1)%4; }
        let mut count=4;let mut kinds=vec![VertexType::Regular;6];
        let mut pointers=vec![None;6];let mut helpers=vec![10,11,12,13,0,0];
        add_diagonal(&mut vertices,&mut count,0,2,&mut kinds,&mut pointers,&mut helpers);
        assert_eq!(count,6);assert_eq!(vertices[0].next,5);assert_eq!(vertices[2].next,4);
        assert_eq!(vertices[1].previous,4);assert_eq!(vertices[3].previous,5);
        assert_eq!(vertices[4].p,vertices[0].p);assert_eq!(vertices[5].p,vertices[2].p);
        assert_eq!(helpers[4],10);assert_eq!(helpers[5],12);
    }
    #[test] fn general_predicates_match_collinear_boundary_and_nonfinite_rules() {
        use crate::polypartition::util::{is_convex,is_reflex,is_inside,is_in_cone,intersects,distance,normalize};
        let a=PointF64::new(0.,0.);let b=PointF64::new(4.,0.);let c=PointF64::new(0.,4.);
        assert!(is_convex(&a,&b,&c));assert!(!is_reflex(&a,&b,&c));
        assert!(is_inside(&a,&b,&c,&PointF64::new(1.,1.)));
        assert!(!is_inside(&a,&b,&c,&PointF64::new(2.,0.)));
        assert!(!is_inside(&a,&b,&c,&PointF64::new(4.,4.)));
        assert!(is_in_cone(&a,&b,&c,&PointF64::new(3.,0.5)));
        assert!(is_in_cone(&a,&b,&c,&PointF64::new(2.,0.)));
        assert!(intersects(&PointF64::new(0.,0.),&PointF64::new(4.,4.),&PointF64::new(0.,4.),&PointF64::new(4.,0.)));
        assert!(!intersects(&a,&b,&b,&c));
        assert!(!intersects(&a,&PointF64::new(f64::NAN,1.),&b,&c));
        assert_eq!(distance(&a,&PointF64::new(3.,4.)),5.);
        assert_eq!(normalize(&PointF64::default()),PointF64::default());
        assert!(normalize(&PointF64::new(f64::INFINITY,1.)).x.is_nan());
        assert!(is_convex(&a,&b,&PointF64::new(2.,0.)));
        assert!(!is_reflex(&a,&b,&PointF64::new(2.,0.)));
    }
}
"@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned polygon utility tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex polygon utility tests failed' }
