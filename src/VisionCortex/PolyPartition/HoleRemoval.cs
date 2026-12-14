using VisionCortex;

namespace VisionCortex.PolyPartition;

/// <summary>Zero-width hole bridges following the pinned VisionCortex 0.9.3 implementation.</summary>
public static class HoleRemoval
{
    public static PolygonResult<IReadOnlyList<Polygon>> RemoveHoles(IReadOnlyList<Polygon> input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!input.Any(static polygon => polygon.IsHole))
            return PolygonResult<IReadOnlyList<Polygon>>.Ok(input.Select(static p => p.Clone()).ToArray());

        var polygons = input.Select(static p => p.Clone()).ToList();
        while (FindRightmostHole(polygons) is { } holeRef)
        {
            var holeIndex = holeRef.PolygonIndex;
            var hole = polygons[holeIndex];
            var holePointIndex = holeRef.PointIndex;
            var holePoint = hole.GetPoint(holePointIndex);
            var bestPolygonIndex = -1;
            var bestPointIndex = 0;
            Polygon? chosenBestPolygon = null;

            // The source enumerates the filtered solids, then uses that ordinal to remove
            // from the original vector. Keep that behavior for baseline compatibility.
            var solidOrdinal = 0;
            foreach (var polygon in polygons.Where(static p => !p.IsHole))
            {
                var points = polygon.Props.Points;
                var count = points.Count;
                for (var i = 0; i < count; i++)
                {
                    if (points[i].X <= holePoint.X) continue;
                    var previous = points[(i + count - 1) % count];
                    var current = points[i];
                    var next = points[(i + 1) % count];
                    if (!PolygonPredicates.IsInCone(previous, current, next, holePoint)) continue;

                    if (bestPolygonIndex >= 0)
                    {
                        var bestPoint = chosenBestPolygon!.GetPoint(bestPointIndex);
                        var candidateDirection = PolygonPredicates.Normalize(current - holePoint);
                        var bestDirection = PolygonPredicates.Normalize(bestPoint - holePoint);
                        if (bestDirection.X > candidateDirection.X) continue;
                    }

                    var visible = true;
                    foreach (var other in polygons)
                    {
                        if (other.IsHole) continue;
                        var ring = other.Props.Points;
                        for (var edge = 0; edge < ring.Count; edge++)
                            if (PolygonPredicates.Intersects(holePoint, current, ring[edge], ring[(edge + 1) % ring.Count]))
                            { visible = false; break; }
                        if (!visible) break;
                    }
                    if (!visible) continue;
                    bestPolygonIndex = solidOrdinal;
                    bestPointIndex = i;
                    chosenBestPolygon = polygon;
                }
                solidOrdinal++;
            }

            if (bestPolygonIndex < 0)
                return PolygonResult<IReadOnlyList<Polygon>>.Err("No visible polypoint found. Cannot merge hole polygon with a non-hole polygon.");

            var bestPolygon = chosenBestPolygon!;
            var newPoints = new List<PointF64>(hole.PointCount + bestPolygon.PointCount + 2);
            for (var i = 0; i <= bestPointIndex; i++) newPoints.Add(bestPolygon.GetPoint(i));
            for (var i = 0; i <= hole.PointCount; i++) newPoints.Add(hole.GetPoint((i + holePointIndex) % hole.PointCount));
            for (var i = bestPointIndex; i < bestPolygon.PointCount; i++) newPoints.Add(bestPolygon.GetPoint(i));
            var merged = Polygon.FromPointsAndIsHole(newPoints, false);
            polygons.RemoveAt(Math.Max(holeIndex, bestPolygonIndex));
            polygons.RemoveAt(Math.Min(holeIndex, bestPolygonIndex));
            polygons.Add(merged);
        }
        return PolygonResult<IReadOnlyList<Polygon>>.Ok(polygons);
    }

    private static (int PolygonIndex, int PointIndex)? FindRightmostHole(IReadOnlyList<Polygon> polygons)
    {
        (int PolygonIndex, int PointIndex, double X)? found = null;
        for (var polygonIndex = 0; polygonIndex < polygons.Count; polygonIndex++)
        {
            var polygon = polygons[polygonIndex];
            if (!polygon.IsHole) continue;
            var pointIndex = 0;
            for (var i = 1; i < polygon.PointCount; i++)
                if (polygon.GetPoint(i).X > polygon.GetPoint(pointIndex).X) pointIndex = i;
            var x = polygon.GetPoint(pointIndex).X;
            if (found is null || x > found.Value.X) found = (polygonIndex, pointIndex, x);
        }
        return found is { } value ? (value.PolygonIndex, value.PointIndex) : null;
    }
}
