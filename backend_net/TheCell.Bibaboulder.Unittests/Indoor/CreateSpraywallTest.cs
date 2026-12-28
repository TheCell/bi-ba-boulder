using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Thecell.Bibaboulder.Common.Exceptions;
using Thecell.Bibaboulder.Indoor.Handler;
using Thecell.Bibaboulder.Model;
using Thecell.Bibaboulder.Model.Authorization;
using TheCell.Bibaboulder.Sharedtests;
using TheCell.Bibaboulder.Sharedtests.ModelBuilders;

namespace TheCell.Bibaboulder.Unittests.Indoor;

public class CreateSpraywallTest
{
    private readonly IBiBaBoulderDbContext _dbContext;
    private readonly CurrentUserServiceMock _currentUserService;

    public CreateSpraywallTest()
    {
        _dbContext = new DbContextMock().Build();
        _currentUserService = new CurrentUserServiceMock();
    }

    [Fact]
    public async Task CreateSpraywall_NoUser_NotFoundException()
    {
        var command = new CreateSpraywallCommand
        {
            Name = "Test Spraywall",
            UvMap = "files/spraywall/uv-map.png",
            SpraywallModel = "files/spraywall/model.json"
        };
        var handler = new CreateSpraywallCommandHandler(_dbContext, _currentUserService);

        await Assert.ThrowsAsync<NotFoundException>(async () => await handler.HandleAsync(command));
    }

    [Fact]
    public async Task CreateSpraywall_NotAuthorized_UnauthorizedAccessException()
    {
        var user = new UserBuilder().SetRoles(AuthorizationRoles.User).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(user);
        _currentUserService.WithUser(user);

        var command = new CreateSpraywallCommand
        {
            Name = "Test Spraywall",
            UvMap = "files/spraywall/uv-map.png",
            SpraywallModel = "files/spraywall/model.json"
        };
        var handler = new CreateSpraywallCommandHandler(_dbContext, _currentUserService);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await handler.HandleAsync(command));
    }

    [Fact]
    public async Task CreateSpraywall_Ok()
    {
        var user = new UserBuilder().SetRoles(AuthorizationRoles.ContentAdmin).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(user);
        _currentUserService.WithUser(user);

        var command = new CreateSpraywallCommand
        {
            Name = "Test Spraywall",
            Description = "Indoor spraywall",
            PreviewImageUri = "files/spraywall/preview.jpg",
            UvMap = "files/spraywall/uv-map.png",
            SpraywallModel = "files/spraywall/model.json"
        };
        var handler = new CreateSpraywallCommandHandler(_dbContext, _currentUserService);

        await handler.HandleAsync(command);

        var spraywall = await _dbContext.Spraywalls
            .SingleAsync(s => s.Id == command.Id, TestContext.Current.CancellationToken);

        Assert.NotEqual(Guid.Empty, command.Id);
        Assert.Equal(command.Name, spraywall.Name);
        Assert.Equal(command.Description, spraywall.Description);
        Assert.Equal(command.PreviewImageUri, spraywall.PreviewImageUri);
        Assert.Equal(command.UvMap, spraywall.UvMap);
        Assert.Equal(command.SpraywallModel, spraywall.SpraywallModel);
        Assert.False(spraywall.IsArchived);
        Assert.Null(spraywall.BoulderGymId);
    }
}
