namespace Wolfgang.Conflict.Core.Hex;

/// <summary>
/// Hex grid line drawing — used by LOS algorithms to enumerate the hexes
/// a straight line crosses between two coordinates.
/// </summary>
/// <remarks>
/// Standard algorithm: convert both ends to cube coordinates, linearly
/// interpolate per axis, round each sample back to the nearest hex.
/// Reference: <see href="https://www.redblobgames.com/grids/hexagons/#line-drawing"/>.
/// </remarks>
public static class HexLine
{
    /// <summary>
    /// Hexes along the straight line from <paramref name="a"/> to <paramref name="b"/>,
    /// inclusive of both endpoints. A single-element list is returned when
    /// the endpoints are equal. Swapping the endpoints returns the same hexes in
    /// reverse order.
    /// </summary>
    public static IReadOnlyList<HexCoord> Draw(HexCoord a, HexCoord b)
    {
        // Always interpolate from the lesser endpoint. A line along hex edges has samples
        // exactly between two hexes, and floating-point error would otherwise settle those
        // ties differently depending on the direction.
        var isSwapped = (b.Q, b.R).CompareTo((a.Q, a.R)) < 0;
        var (start, end) = isSwapped ? (b, a) : (a, b);

        var n = start.DistanceTo(end);
        var result = new List<HexCoord>(n + 1);

        for (var i = 0; i <= n; i++)
        {
            var t = n == 0 ? 0.0 : (double)i / n;
            var q = start.Q + (end.Q - start.Q) * t;
            var r = start.R + (end.R - start.R) * t;
            var s = start.S + (end.S - start.S) * t;
            result.Add(CubeRound(q, r, s));
        }

        if (isSwapped)
        {
            result.Reverse();
        }

        return result;
    }


    private static HexCoord CubeRound(double q, double r, double s)
    {
        var rq = (int)Math.Round(q, MidpointRounding.AwayFromZero);
        var rr = (int)Math.Round(r, MidpointRounding.AwayFromZero);
        var rs = (int)Math.Round(s, MidpointRounding.AwayFromZero);

        var dq = Math.Abs(rq - q);
        var dr = Math.Abs(rr - r);
        var ds = Math.Abs(rs - s);

        if (dq > dr && dq > ds)
        {
            rq = -rr - rs;
        }
        else if (dr > ds)
        {
            rr = -rq - rs;
        }

        // S is implicit in (Q, R); no need to repair it explicitly.
        return new HexCoord(rq, rr);
    }
}
