use visioncortex::{polypartition::{self, DPState, Diagonal, EdgeVec, MonotoneVertex, ScanLineEdge, VertexType}, PointF64};

fn main() {
    let vertex = MonotoneVertex { p: PointF64::new(0.0, 0.0), previous: usize::MAX, next: usize::MAX };
    println!("vertex={}:{}", vertex.previous, vertex.next);

    let mut edges = EdgeVec::default();
    let maximum = ScanLineEdge { index: usize::MAX, p1: PointF64::new(0.0, 0.0), p2: PointF64::new(0.0, 1.0) };
    edges.insert(maximum.clone()).unwrap();
    let same = ScanLineEdge { index: 0, p1: PointF64::new(0.0, 0.0), p2: PointF64::new(0.0, 1.0) };
    let missing = ScanLineEdge { index: 0, p1: PointF64::new(1.0, 0.0), p2: PointF64::new(1.0, 1.0) };
    println!("len={};copy={};same={:?};missing={:?};lower={}",
        edges.len(), edges.get_edge_copy(0).unwrap().index,
        edges.find(&same), edges.find(&missing), edges.lower_bound(&missing));
    let state = DPState { visible: true, weight: 1.5, best_vertex: Some(usize::MAX) };
    let diagonal = Diagonal::new(usize::MAX, 0);
    println!("dp={}:{}:{};diagonal={}:{}", state.visible, state.weight, state.best_vertex.unwrap(), diagonal.index_1, diagonal.index_2);

    let mut vertices: Vec<MonotoneVertex> = (0..6).map(|i| MonotoneVertex {
        p: PointF64::new(i as f64, (i % 2) as f64),
        previous: if i < 4 { (i + 3) % 4 } else { 0 },
        next: if i < 4 { (i + 1) % 4 } else { 0 },
    }).collect();
    let mut count = 4;
    let mut types = vec![VertexType::Regular; 6];
    let mut pointers = vec![None; 6];
    let mut helpers = vec![usize::MAX, 1, usize::MAX - 1, 3, 4, 5];
    polypartition::add_diagonal(&mut vertices, &mut count, 0, 2, &mut types, &mut pointers, &mut helpers);
    println!("add_diagonal=count:{};links={}:{}:{},{}:{}:{};helpers={}:{};points={}:{}",
        count, vertices[0].previous, vertices[0].next, vertices[2].previous, vertices[2].next,
        vertices[4].previous, vertices[4].next, helpers[4], helpers[5], vertices[4].p.x, vertices[5].p.x);
}
