using System;
using Thecell.Bibaboulder.Model.Enums;
using Thecell.Bibaboulder.Model.Model.Outdoor;

namespace Thecell.Bibaboulder.Model.Dto.Outdoor;

public class InteractiveMapLineDto
{
    public required Guid Id { get; set; }
    public required Guid BlocId { get; set; }
    public required string Identifier { get; set; }
    public FontGrade? FontGrade { get; set; }
    public string? Name { get; set; }
    public BlocBoundaryPosition? BoundaryPosition { get; set; }
}
