use visioncortex::{Color, ColorImage};
fn color(c: Option<Color>) -> String { match c { Some(c)=>format!("{},{},{},{}",c.r,c.g,c.b,c.a),None=>"none".into() } }
fn main(){
 let mut image=ColorImage::new_w_h(3,2);
 let colors=[Color::new_rgba(1,2,3,4),Color::new_rgba(10,20,30,40),Color::new_rgba(11,0,0,255),Color::new_rgba(12,1,2,0),Color::new_rgba(200,150,100,7),Color::new_rgba(0,0,0,255)];
 for (i,c) in colors.iter().enumerate(){image.set_pixel_at(i,c);}
 let mut iter=image.iter(); let mut out=Vec::new(); for _ in 0..8 {out.push(color(iter.next()));}
 println!("image-3x2={}",out.join(";"));
 for (width,height) in [(0,0),(0,2),(2,0),(usize::MAX,0),(0,usize::MAX),(1usize<<32,0)] {let empty=ColorImage::new_w_h(width,height);let mut i=empty.iter();println!("empty-{width}x{height}={};{}",color(i.next()),color(i.next()));}
}
