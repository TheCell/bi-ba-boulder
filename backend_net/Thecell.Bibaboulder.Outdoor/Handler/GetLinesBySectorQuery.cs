using System;
using System.Collections.Generic;
using Thecell.Bibaboulder.Common.Queries;
using Thecell.Bibaboulder.Model.Dto.Outdoor;

namespace Thecell.Bibaboulder.Outdoor.Handler;

public class GetLinesBySectorQuery : IQuery<ICollection<InteractiveMapLineDto>>
{
    public required Guid SectorId { get; init; }
}
