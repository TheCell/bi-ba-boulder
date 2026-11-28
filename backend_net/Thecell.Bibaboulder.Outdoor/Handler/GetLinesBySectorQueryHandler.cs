using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Thecell.Bibaboulder.Common.Queries;
using Thecell.Bibaboulder.Model;
using Thecell.Bibaboulder.Model.Authorization;
using Thecell.Bibaboulder.Model.Dto.Outdoor;
using Thecell.Bibaboulder.Model.Mapping;
using Thecell.Bibaboulder.Model.Services;

namespace Thecell.Bibaboulder.Outdoor.Handler;

public class GetLinesBySectorQueryHandler : IQueryHandler<GetLinesBySectorQuery, ICollection<InteractiveMapLineDto>>
{
    private readonly IBiBaBoulderDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public GetLinesBySectorQueryHandler(IBiBaBoulderDbContext dbContext, ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<ICollection<InteractiveMapLineDto>> HandleAsync(GetLinesBySectorQuery query)
    {
        var currentUser = await _currentUserService.GetCurrentUserAsync();
        var isAdmin = currentUser is not null && currentUser.Roles.Contains(AuthorizationRoles.Admin);

        if (!isAdmin)
        {
            var access = await _dbContext.Sectors
                .AsNoTracking()
                .Where(sector => sector.Id == query.SectorId)
                .Select(sector => new
                {
                    sector.IsPublic,
                    HasValidAccess = currentUser != null && _dbContext.UserSectorAccesses.Any(sectorAccess =>
                        sectorAccess.UserId == currentUser.Id &&
                        sectorAccess.SectorId == sector.Id &&
                        (sectorAccess.ValidUntil == null || sectorAccess.ValidUntil > DateTime.UtcNow))
                })
                .SingleOrDefaultAsync();

            if (access is null || (!access.IsPublic && !access.HasValidAccess))
            {
                return [];
            }
        }

        var lines = await _dbContext.Lines
            .AsNoTracking()
            .Where(line => line.Bloc.SectorId == query.SectorId)
            .OrderBy(line => line.Identifier)
            .ToListAsync();

        return lines.Select(line => line.MapToInteractiveMapLineDto()).ToList();
    }
}
