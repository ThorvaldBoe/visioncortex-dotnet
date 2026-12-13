use visioncortex::PointF64;
fn main(){
 let points=[
  PointF64::new(0.0,0.0),PointF64::new(-0.0,0.0),
  PointF64::new(f64::INFINITY,1.0),PointF64::new(f64::INFINITY,1.0),
  PointF64::new(f64::NEG_INFINITY,1.0),PointF64::new(f64::NAN,1.0),
  PointF64::new(f64::from_bits(0x7ff8000000000001),1.0),
  PointF64::new(1.0,f64::NAN),PointF64::new(1.0,f64::from_bits(0xfff8000000000001)),
  PointF64::new(1.0,2.0),PointF64::new(1.0,2.0),
 ];
 for (i,a) in points.iter().enumerate(){ for (j,b) in points.iter().enumerate(){println!("{i}|{j}|{}",a==b);} }
}
