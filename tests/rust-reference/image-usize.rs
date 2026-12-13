use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{BinaryImage, Color, ColorImage};

fn capture(action: impl FnOnce()) -> String {
    catch_unwind(AssertUnwindSafe(action)).map(|_| "returned".to_owned()).unwrap_or_else(|_| "panic".to_owned())
}

fn color(value: Color) -> String { format!("{},{},{},{}",value.r,value.g,value.b,value.a) }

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
}
