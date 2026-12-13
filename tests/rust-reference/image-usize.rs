use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{BinaryImage, Color, ColorImage, MonoImage, ScalarField};

fn capture(action: impl FnOnce()) -> String {
    catch_unwind(AssertUnwindSafe(action)).map(|_| "returned".to_owned()).unwrap_or_else(|_| "panic".to_owned())
}

fn color(value: Color) -> String { format!("{},{},{},{}",value.r,value.g,value.b,value.a) }
fn capture_value(action: impl FnOnce() -> String) -> String {
    catch_unwind(AssertUnwindSafe(action)).unwrap_or_else(|_| "panic".to_owned())
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut binary=BinaryImage::new_w_h(2,2);
    binary.set_pixel(1,1,true);
    binary.set_pixel_index(1,true);
    let invalid = capture(||{binary.get_pixel(usize::MAX,0);});
    let invalid_set = capture(||{binary.set_pixel_index(usize::MAX,true);});
    println!("binary={}x{};pixels={},{},{};invalid={};invalid_set={}",binary.width,binary.height,binary.get_pixel(1,1),binary.get_pixel(1,0),binary.get_pixel(0,0),invalid,invalid_set);

    let mut image=ColorImage::new_w_h(2,1);
    image.set_pixel(1,0,&Color::new_rgba(7,8,9,10));
    image.set_pixel_at(0,&Color::new_rgba(1,2,3,4));
    println!("color={}x{};pixels={},{};invalid={}",image.width,image.height,color(image.get_pixel(1,0)),color(image.get_pixel_at(0)),capture(||{image.get_pixel_at(usize::MAX);}));
    let empty_binary=BinaryImage::new_w_h(usize::MAX,0);
    let empty_color=ColorImage::new_w_h(0,usize::MAX);
    println!("empty-binary={}x{};empty-color={}x{}",empty_binary.width,empty_binary.height,empty_color.width,empty_color.height);

    let mut scalar=ScalarField::<u16>::new_w_h(3,2);
    scalar.set_pixel(1,1,514);
    scalar.set_pixel(3,0,73); // x == width aliases the next row through linear indexing.
    scalar.set_pixel(usize::MAX,0,99); // failed Field::replace is ignored by set_pixel.
    println!("scalar=alias:{};row:{};stored:{};default:{}",scalar.get_pixel(3,0),scalar.get_pixel(0,1),scalar.get_pixel(1,1),scalar.get_pixel(0,0));
    let empty=ScalarField::<u8>::new_w_h(usize::MAX,0);
    println!("scalar-empty-access={}",capture(|| { empty.get_pixel(0,0); }));
    let mono=MonoImage::new_w_h(usize::MAX,0);
    println!("mono-empty-access={}",capture(|| { mono.get_pixel(0,0); }));

    let mut overflowing=ScalarField::<u8>::new_w_h(1,1);
    overflowing.set_pixel(0,0,5);
    let get=capture_value(|| overflowing.get_pixel(usize::MAX,1).to_string());
    let set=capture(|| overflowing.set_pixel(usize::MAX,1,9));
    println!("scalar-overflow=get:{get};set:{set};value={}",overflowing.get_pixel(0,0));
}
