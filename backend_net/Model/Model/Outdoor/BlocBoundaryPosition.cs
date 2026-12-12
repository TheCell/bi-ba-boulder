namespace Thecell.Bibaboulder.Model.Model.Outdoor;

public class BlocBoundaryPosition
{
    /// <summary>
    /// Ring number in the GeoJSON polygon. Ring zero is the exterior boundary.
    /// </summary>
    public required int RingIndex { get; set; }

    /// <summary>
    /// Edge starting at this coordinate and ending at the next coordinate in the ring.
    /// </summary>
    public required int EdgeIndex { get; set; }

    /// <summary>
    /// Fraction along the edge, from zero at its start to one at its end.
    /// </summary>
    public required double Fraction { get; set; }
}
