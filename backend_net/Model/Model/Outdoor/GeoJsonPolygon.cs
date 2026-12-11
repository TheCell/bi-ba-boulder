using Thecell.Bibaboulder.Model.Enums;

namespace Thecell.Bibaboulder.Model.Model.Outdoor;

public class GeoJsonPolygon
{
    public required GeoJsonPolygonType Type { get; set; }
    public required double[][][] Coordinates { get; set; }
}
