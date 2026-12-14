use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{Color, ColorSum};
fn capture(f: impl FnOnce() -> String) -> String { match catch_unwind(AssertUnwindSafe(f)) { Ok(v)=>v, Err(_)=>"panic".into() } }
fn show(s: ColorSum)->String { format!("{},{},{},{},{}",s.r,s.g,s.b,s.a,s.counter) }
fn next(s:&mut u64)->u64 { *s=s.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);*s }
fn u(s:&mut u64,n:usize)->u32 { let r=next(s); match n%5 {0=>r as u32,1=>u32::MAX-(r as u32%4096),2=>[0,1,2,u32::MAX-1,u32::MAX][r as usize%5],3=>(r%65536) as u32,_=>(r%512) as u32} }
fn byte(s:&mut u64)->u8 {next(s) as u8}
fn main(){ std::panic::set_hook(Box::new(|_|{})); let mut state=0xC010_5A11_5EED_2026u64;
for i in 0..1024usize {
 let a=ColorSum{r:u(&mut state,i),g:u(&mut state,i+1),b:u(&mut state,i+2),a:u(&mut state,i+3),counter:u(&mut state,i+4)};
 let c=Color::new_rgba(byte(&mut state),byte(&mut state),byte(&mut state),byte(&mut state));
 let b=ColorSum{r:u(&mut state,i+5),g:u(&mut state,i+6),b:u(&mut state,i+7),a:u(&mut state,i+8),counter:u(&mut state,i+9)};
 let before=show(a);
 let add=capture(||{let mut v=a;v.add(&c);show(v)});
 let sub=capture(||{let mut v=a;v.sub(&c);show(v)});
 let merge=capture(||{let mut v=a;v.merge(&b);show(v)});
 let unmerge=capture(||{let mut v=a;v.unmerge(&b);show(v)});
 let avg=capture(||{let color=a.average();format!("{},{},{},{}",color.r,color.g,color.b,color.a)});
 println!("case={i:03}|sum={before}|color={},{},{},{}|other={}|add={add}|sub={sub}|merge={merge}|unmerge={unmerge}|average={avg}",c.r,c.g,c.b,c.a,show(b));
}
}

