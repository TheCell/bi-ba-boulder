using System;
using Thecell.Bibaboulder.Model.Model.Outdoor;

namespace Thecell.Bibaboulder.Model.Dto.Outdoor;

public class BlocDto
{
    public required Guid Id { get; set; }
    public long Version { get; set; }
    public Guid? SectorId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public string? Coordinates { get; set; }
    public GeoJsonPolygon? MapPolygon { get; set; }
    public string? BlocLowRes { get; set; }
    public string? BlocMedRes { get; set; }
    public string? BlocHighRes { get; set; }
    public string? PreviewImageUri { get; set; }
    public BlocDto[] AdditionalParts { get; set; } = [];
}
