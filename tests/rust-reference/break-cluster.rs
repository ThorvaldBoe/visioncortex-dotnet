use visioncortex::clusters::Cluster;
use visioncortex::BinaryImage;

fn run(name: &str, source: &str) {
    let image = BinaryImage::from_string(source);
    let original = image.to_clusters(false).clusters.into_iter().next().expect("fixture is connected");
    let result = Cluster::break_cluster(original);
    let clusters = result.iter().map(|cluster| {
        let points = cluster.points.iter().map(|p| format!("{},{}", p.x, p.y)).collect::<Vec<_>>().join(";");
        let mask = cluster.to_binary_image().to_string().trim_end_matches('\n').replace('\n', "/");
        format!("{}:{}:{}:{}:{}:{}", cluster.rect.left, cluster.rect.top, cluster.rect.right, cluster.rect.bottom, points, mask)
    }).collect::<Vec<_>>().join("||");
    println!("{name}|{}|{clusters}", result.len());
}

fn main() {
    run("noop", "***\n***\n-*-\n");
    run("split", "***---\n******\n---***\n");
    run("split-alt", "---***\n******\n***---\n");
    run("cannot-split-small", "*--\n**-\n-**\n");
    run("cannot-split-short", "*---\n****\n--**\n");
    run("recursive-split", "***---***\n*********\n---***---\n");
}
