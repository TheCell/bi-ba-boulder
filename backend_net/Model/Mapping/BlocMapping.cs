using System.Linq;
using Thecell.Bibaboulder.Model.Dto.Outdoor;
using Thecell.Bibaboulder.Model.Model.Outdoor;

namespace Thecell.Bibaboulder.Model.Mapping;

public static class BlocMapping
{
    public static BlocDto MapToBlocDto(this Bloc bloc)
    {
        return new BlocDto
        {
            Id = bloc.Id,
            Version = bloc.Version,
            SectorId = bloc.SectorId,
            Name = bloc.Name,
            Description = bloc.Description,
            MapPolygon = bloc.MapPolygon,
            BlocLowRes = bloc.BlocLowRes,
            BlocMedRes = bloc.BlocMedRes,
            BlocHighRes = bloc.BlocHighRes,
            Coordinates = bloc.Coordinates,
            PreviewImageUri = bloc.PreviewImageUri,
            AdditionalParts = [.. bloc.AdditionalParts.Select(MapToBlocDto)]
        };
    }
}
