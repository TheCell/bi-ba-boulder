using System;
using System.Linq;
using System.Threading.Tasks;
using Thecell.Bibaboulder.Model;
using Thecell.Bibaboulder.Model.Authorization;
using Thecell.Bibaboulder.Model.Model.Outdoor;
using Thecell.Bibaboulder.Outdoor.Handler;
using TheCell.Bibaboulder.Sharedtests;
using TheCell.Bibaboulder.Sharedtests.Assertions;
using TheCell.Bibaboulder.Sharedtests.ModelBuilders;

namespace TheCell.Bibaboulder.Unittests.Outdoor;

public class GetLinesBySectorTest
{
    private readonly IBiBaBoulderDbContext _dbContext;
    private readonly CurrentUserServiceMock _currentUserServiceMock;

    public GetLinesBySectorTest()
    {
        _dbContext = new DbContextMock().Build();
        _currentUserServiceMock = new CurrentUserServiceMock();
    }

    [Fact]
    public async Task GetLinesBySector_Ok()
    {
        var sector = new SectorBuilder().SetName("Sector").SetIsPublic(true).Build();
        var otherSector = new SectorBuilder().SetName("Other Sector").SetIsPublic(true).Build();
        await _dbContext.InsertEntitiesAndSaveChangesAsync([sector, otherSector]);

        var bloc = new BlocBuilder().SetName("Bloc").SetSectorId(sector.Id).Build();
        var otherBloc = new BlocBuilder().SetName("Other Bloc").SetSectorId(otherSector.Id).Build();
        await _dbContext.InsertEntitiesAndSaveChangesAsync([bloc, otherBloc]);

        var lineB = new LineBuilder()
            .SetIdentifier("B")
            .SetData(CreateLineData())
            .SetBlocId(bloc.Id)
            .Build();
        var lineA = new LineBuilder()
            .SetIdentifier("A")
            .SetData(CreateLineData())
            .SetBlocId(bloc.Id)
            .Build();
        var otherLine = new LineBuilder()
            .SetIdentifier("C")
            .SetData(CreateLineData())
            .SetBlocId(otherBloc.Id)
            .Build();
        await _dbContext.InsertEntitiesAndSaveChangesAsync([lineB, lineA, otherLine]);

        var handler = new GetLinesBySectorQueryHandler(_dbContext, _currentUserServiceMock);
        var result = await handler.HandleAsync(new GetLinesBySectorQuery { SectorId = sector.Id });

        Assert.Equal([lineA.Id, lineB.Id], result.Select(line => line.Id));
        LineAssertion.Assert(lineA, result.First());
        LineAssertion.Assert(lineB, result.Last());
    }

    [Fact]
    public async Task GetLinesBySector_PrivateSectorWithoutAccess_Ok()
    {
        var sector = new SectorBuilder().SetName("Private Sector").SetIsPublic(false).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(sector);

        var bloc = new BlocBuilder().SetName("Bloc").SetSectorId(sector.Id).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(bloc);

        var line = new LineBuilder().SetIdentifier("A").SetData(CreateLineData()).SetBlocId(bloc.Id).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(line);

        var handler = new GetLinesBySectorQueryHandler(_dbContext, _currentUserServiceMock);
        var result = await handler.HandleAsync(new GetLinesBySectorQuery { SectorId = sector.Id });

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetLinesBySector_PrivateSectorWithValidAccess_Ok()
    {
        var user = new UserBuilder().SetRoles(AuthorizationRoles.User).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(user);
        _currentUserServiceMock.WithUser(user);

        var sector = new SectorBuilder().SetName("Private Sector").SetIsPublic(false).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(sector);

        var bloc = new BlocBuilder().SetName("Bloc").SetSectorId(sector.Id).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(bloc);

        var line = new LineBuilder().SetIdentifier("A").SetData(CreateLineData()).SetBlocId(bloc.Id).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(line);

        var access = new UserSectorAccessBuilder(user, sector).SetValidUntil(DateTime.UtcNow.AddDays(1)).Build();
        await _dbContext.InsertEntityAndSaveChangesAsync(access);

        var handler = new GetLinesBySectorQueryHandler(_dbContext, _currentUserServiceMock);
        var result = await handler.HandleAsync(new GetLinesBySectorQuery { SectorId = sector.Id });

        var item = Assert.Single(result);
        LineAssertion.Assert(line, item);
    }

    private static LineData CreateLineData()
    {
        return new LineData
        {
            Positions = [[1.0, 1.1, 1.2], [2.0, 2.1, 2.2]]
        };
    }
}
