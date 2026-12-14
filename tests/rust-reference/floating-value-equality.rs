use visioncortex::{ColorF64, ColorHsv, Point2, Polar2, PolarF64};
fn main(){
 let d=Point2::<f64>::new(f64::NAN,1.0); let f=Point2::<f32>::new(f32::NAN,1.0);
 let d0=Point2::<f64>::new(-0.0,0.0); let d1=Point2::<f64>::new(0.0,-0.0);
 let f0=Point2::<f32>::new(-0.0,0.0); let f1=Point2::<f32>::new(0.0,-0.0);
 let p64=PolarF64{a:f64::NAN,r:1.0}; let p32=Polar2::<f32>{a:f32::NAN,r:1.0};
 let c=ColorF64{r:1.0,g:f64::NAN,b:3.0}; let h=ColorHsv{h:1.0,s:f64::NAN,v:3.0};
 println!("point2-f64|nan-self={}|signed-zero-equal={}",d==d,d0==d1);
 println!("point2-f32|nan-self={}|signed-zero-equal={}",f==f,f0==f1);
 println!("polar-f64|nan-self={}|ordinary-equal={}",p64==p64,PolarF64{a:1.0,r:2.0}==PolarF64{a:1.0,r:2.0});
 println!("polar-f32|nan-self={}|ordinary-equal={}",p32==p32,Polar2::<f32>{a:1.0,r:2.0}==Polar2::<f32>{a:1.0,r:2.0});
 println!("color-f64|nan-self={}|ordinary-equal={}",c==c,ColorF64{r:1.0,g:2.0,b:3.0}==ColorF64{r:1.0,g:2.0,b:3.0});
 println!("color-hsv|nan-self={}|ordinary-equal={}",h==h,ColorHsv{h:1.0,s:2.0,v:3.0}==ColorHsv{h:1.0,s:2.0,v:3.0});
}
