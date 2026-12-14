use visioncortex::{clusters::Cluster, BinaryImage, PointF64};

fn emit(name: &str, rows: &[&str]) {
    let image = BinaryImage::from_string(&rows.join("\n"));
    let splines = Cluster::image_to_splines(
        &image,
        std::f64::consts::FRAC_PI_4,
        2.0,
        10,
        std::f64::consts::FRAC_PI_4,
    );
    println!("[{name}]");
    println!("splines={}", splines.len());
    for (index, spline) in splines.iter().enumerate() {
        println!("spline={index} points={}", spline.len());
        for point in spline.iter() {
            emit_point(*point);
        }
    }
}

fn emit_point(point: PointF64) {
    println!("{:016x} {:016x}", point.x.to_bits(), point.y.to_bits());
}

fn main() {
    emit("donut", &[
        "*******", "*-----*", "*-----*", "*-----*", "*-----*", "*-----*", "*******",
    ]);
    emit("asymmetric", &[
        "---*****---", "--*******--", "-*********-", "***********", "*****--****",
        "*****--****", "***********", "--*******--", "---*****---",
    ]);
    emit("jagged-hole", &[
        "---***---", "--*****--", "-*******-", "*********", "****-****",
        "*********", "-*******-", "--*****--", "---***---",
    ]);
}
