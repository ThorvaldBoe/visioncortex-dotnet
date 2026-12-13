use visioncortex::{polypartition::{DPState, Diagonal, EdgeVec, MonotoneVertex, ScanLineEdge}, PointF64};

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
}
