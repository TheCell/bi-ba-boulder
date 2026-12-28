using System;
using System.Threading.Tasks;
using Thecell.Bibaboulder.Common.Commands;
using Thecell.Bibaboulder.Model;
using Thecell.Bibaboulder.Model.Enums;
using Thecell.Bibaboulder.Model.Extensions;
using Thecell.Bibaboulder.Model.Model.Indoor;
using Thecell.Bibaboulder.Model.Services;

namespace Thecell.Bibaboulder.Indoor.Handler;

public class CreateSpraywallCommandHandler : ICommandHandler<CreateSpraywallCommand>
{
    private readonly IBiBaBoulderDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public CreateSpraywallCommandHandler(IBiBaBoulderDbContext dbContext, ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task HandleAsync(CreateSpraywallCommand command)
    {
        var currentUser = await _currentUserService.GetCurrentUserOrThrowAsync();

        if (!currentUser.IsInRole(UserRole.Admin) && !currentUser.IsInRole(UserRole.ContentAdmin))
        {
            throw new UnauthorizedAccessException("User does not have the required role.");
        }

        var spraywall = new Spraywall
        {
            Id = Guid.CreateVersion7(),
            Name = command.Name,
            Description = command.Description,
            PreviewImageUri = command.PreviewImageUri,
            UvMap = command.UvMap,
            SpraywallModel = command.SpraywallModel
        };

        await _dbContext.InsertEntityAndSaveChangesAsync(spraywall);
        command.Id = spraywall.Id;
    }
}
