using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Bogus;
using Microsoft.EntityFrameworkCore;
using Thecell.Bibaboulder.Model.Authorization;
using Thecell.Bibaboulder.Model.Dto.Indoor;
using Thecell.Bibaboulder.Model.Enums;
using Thecell.Bibaboulder.Model.Model;
using Thecell.Bibaboulder.Model.Model.Indoor;
using Thecell.Bibaboulder.Indoor.Handler;
using TheCell.Bibaboulder.Sharedtests;
using TheCell.Bibaboulder.Sharedtests.Assertions;
using TheCell.Bibaboulder.Sharedtests.ModelBuilders;

namespace TheCell.Bibaboulder.Integrationtests.Indoor;

[Collection(nameof(CollectionForIntegrationTests))]
public class SpraywallsControllerTest : BaseTest
{
    private readonly string _baseUrl = "/api/Spraywalls";
    private readonly Faker _bogus;

    public SpraywallsControllerTest(IntegrationTestFactory factory) : base(factory)
    {
        _bogus = new Faker("de_CH");
    }

    [Fact]
    public async Task GetSpraywalls_Anonymous_Ok()
    {
        var spraywalls = await PrepareSpraywalls();

        var response = await Client().GetAsync(_baseUrl, TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<List<SpraywallDto>>(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        foreach (var spraywall in spraywalls)
        {
            var sw = result.Single(s => s.Id == spraywall.Id);
            SpraywallAssertion.Assert(spraywall, sw);
        }
    }

    [Fact]
    public async Task GetSpraywall_Anonymous_NotFound()
    {
        var response = await Client().GetAsync($"{_baseUrl}/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetSpraywall_Anonymous_Ok()
    {
        var spraywalls = await PrepareSpraywalls();

        var response = await Client().GetAsync($"{_baseUrl}/{spraywalls[0].Id}", TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SpraywallDto>(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        SpraywallAssertion.Assert(spraywalls[0], result);
    }

    [Fact]
    public async Task CreateSpraywall_ContentAdmin_Ok()
    {
        var contentAdmin = new UserBuilder()
            .SetRoles(AuthorizationRoles.ContentAdmin)
            .Build();
        await BiBaBoulderDbContext.InsertEntityAndSaveChangesAsync(contentAdmin);

        var command = new CreateSpraywallCommand
        {
            Name = "New Spraywall",
            Description = "New indoor spraywall",
            PreviewImageUri = "files/spraywalls/preview.jpg",
            UvMap = "files/spraywalls/uv-map.png",
            SpraywallModel = "files/spraywalls/model.json"
        };

        var response = await AuthenticatedClient(subjectId: contentAdmin.OidcSubject)
            .PostAsync(_baseUrl, GetJsonHttpBody(command), TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SpraywallDto>(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(command.Name, result.Name);
        Assert.Equal(command.Description, result.Description);
        Assert.Equal(command.PreviewImageUri, result.PreviewImageUri);
        Assert.Equal(command.UvMap, result.UvMap);
        Assert.Equal(command.SpraywallModel, result.SpraywallModel);

        var spraywall = await BiBaBoulderDbContext.Spraywalls
            .AsNoTracking()
            .SingleAsync(s => s.Id == result.Id, TestContext.Current.CancellationToken);
        Assert.Equal(command.UvMap, spraywall.UvMap);
        Assert.Equal(command.SpraywallModel, spraywall.SpraywallModel);
        Assert.Null(spraywall.BoulderGymId);
    }

    [Fact]
    public async Task SearchSpraywallProblems_Anonymous_Ok()
    {
        var (spraywall, _, _) = await PrepareProblems();

        var response = await Client().PostAsync(
            $"{_baseUrl}/{spraywall.Id}/problems",
            GetJsonHttpBody(new { Page = 1 }),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SpraywallProblemListDto>(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.True(result.TotalCount > 0);
    }

    [Fact]
    public async Task CreateSpraywallProblem_Anonymous_Unauthorized()
    {
        var spraywalls = await PrepareSpraywalls();

        var body = new
        {
            Name = "Test Problem",
            Image = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="
        };

        var response = await Client().PutAsync(
            $"{_baseUrl}/{spraywalls[0].Id}/problem",
            GetJsonHttpBody(body),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateSpraywallProblem_Editor_Ok()
    {
        var (spraywall, user, _) = await PrepareProblems();

        var body = new CreateSpraywallProblemCommand
        {
            Name = "New Problem",
            Description = "Created via integration test",
            Image = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==",
            FontGrade = FontGrade.TwoMinus
        };

        var beforeSend = DateTime.UtcNow;
        var client = AuthenticatedClient(subjectId: user.OidcSubject);
        var response = await client.PutAsync(
            $"{_baseUrl}/{spraywall.Id}/problem",
            GetJsonHttpBody(body),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SpraywallProblemDto>(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        SpraywallProblemAssertion.Assert(body, result);
        Assert.Equal(user.Id, result.CreatedById);
        Assert.Equal(user.Username, result.CreatedByName);
        var createdDate = DateTime.Parse(result.CreatedDate, System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(createdDate >= beforeSend);
        Assert.True(result.Metadata.CanDelete);
        Assert.True(result.Metadata.CanEdit);
    }

    [Fact]
    public async Task SearchSpraywallProblems_WipProblem_HiddenFromAnonymous()
    {
        var (spraywall, user, _) = await PrepareProblems();

        var wipProblem = new SpraywallProblemBuilder(user, spraywall)
            .SetName("WIP Problem")
            .SetIsWip(true)
            .Build();
        await BiBaBoulderDbContext.InsertEntityAndSaveChangesAsync(wipProblem);
        var mockImageData = new byte[] { 0x89, 0x50, 0x4E, 0x47 };
        await SpraywallImageService.SaveImageAsync(spraywall.Id, wipProblem.Id, mockImageData);

        var response = await Client().PostAsync(
            $"{_baseUrl}/{spraywall.Id}/problems",
            GetJsonHttpBody(new { Page = 1 }),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SpraywallProblemListDto>(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.DoesNotContain(result.Problems, p => p.Id == wipProblem.Id);
    }

    [Fact]
    public async Task SearchSpraywallProblems_WipProblem_VisibleToCreator()
    {
        var (spraywall, user, _) = await PrepareProblems();

        var wipProblem = new SpraywallProblemBuilder(user, spraywall)
            .SetName("WIP Problem Creator")
            .SetIsWip(true)
            .Build();
        await BiBaBoulderDbContext.InsertEntityAndSaveChangesAsync(wipProblem);
        var mockImageData = new byte[] { 0x89, 0x50, 0x4E, 0x47 };
        await SpraywallImageService.SaveImageAsync(spraywall.Id, wipProblem.Id, mockImageData);

        var client = AuthenticatedClient(subjectId: user.OidcSubject);
        var response = await client.PostAsync(
            $"{_baseUrl}/{spraywall.Id}/problems",
            GetJsonHttpBody(new { Page = 1 }),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SpraywallProblemListDto>(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Contains(result.Problems, p => p.Id == wipProblem.Id);
    }

    [Fact]
    public async Task SearchSpraywallProblems_WipProblem_HiddenFromOtherUser()
    {
        var (spraywall, owner, _) = await PrepareProblems();

        var otherUser = new UserBuilder()
            .SetUsername(_bogus.Internet.UserName())
            .SetEmail(_bogus.Internet.Email())
            .SetRoles(AuthorizationRoles.Editor)
            .Build();
        await BiBaBoulderDbContext.InsertEntityAndSaveChangesAsync(otherUser);

        var wipProblem = new SpraywallProblemBuilder(owner, spraywall)
            .SetName("WIP Problem Other")
            .SetIsWip(true)
            .Build();
        await BiBaBoulderDbContext.InsertEntityAndSaveChangesAsync(wipProblem);
        var mockImageData = new byte[] { 0x89, 0x50, 0x4E, 0x47 };
        await SpraywallImageService.SaveImageAsync(spraywall.Id, wipProblem.Id, mockImageData);

        var client = AuthenticatedClient(subjectId: otherUser.OidcSubject);
        var response = await client.PostAsync(
            $"{_baseUrl}/{spraywall.Id}/problems",
            GetJsonHttpBody(new { Page = 1 }),
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SpraywallProblemListDto>(cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.DoesNotContain(result.Problems, p => p.Id == wipProblem.Id);
    }

    private async Task<List<Spraywall>> PrepareSpraywalls()
    {
        var spraywalls = new List<Spraywall>();
        for (var i = 0; i < 3; i++)
        {
            spraywalls.Add(new SpraywallBuilder()
                .SetName(_bogus.Lorem.Slug())
                .SetDescription(_bogus.Lorem.Sentence())
                .SetPreviewImageUri(_bogus.Image.PicsumUrl())
                .SetIsArchived(_bogus.Random.Bool())
                .SetSpraywallModel(_bogus.Internet.Url())
                .SetUvMap(_bogus.Internet.Url())
                .Build());
        }
        await BiBaBoulderDbContext.InsertEntitiesAndSaveChangesAsync(spraywalls);
        return spraywalls;
    }

    private async Task<(Spraywall Spraywall, User User, List<SpraywallProblem> Problems)> PrepareProblems()
    {
        var user = new UserBuilder()
            .SetUsername(_bogus.Internet.UserName())
            .SetEmail(_bogus.Internet.Email())
            .SetRoles(AuthorizationRoles.Editor)
            .Build();
        await BiBaBoulderDbContext.InsertEntityAndSaveChangesAsync(user);

        var spraywall = new SpraywallBuilder()
            .SetName(_bogus.Lorem.Slug())
            .SetDescription(_bogus.Lorem.Sentence())
            .Build();
        await BiBaBoulderDbContext.InsertEntityAndSaveChangesAsync(spraywall);

        var problems = new List<SpraywallProblem>();
        for (var i = 0; i < 15; i++)
        {
            var spraywallProblem = new SpraywallProblemBuilder(user, spraywall)
                .SetName($"Spraywall_{i}")
                .SetDescription($"Description_{i}")
                .SetFontGrade((FontGrade)i)
                .Build();
            problems.Add(spraywallProblem);
        }
        await BiBaBoulderDbContext.InsertEntitiesAndSaveChangesAsync(problems);

        foreach (var problem in problems)
        {
            var mockImageData = new byte[] { 0x89, 0x50, 0x4E, 0x47 };
            await SpraywallImageService.SaveImageAsync(spraywall.Id, problem.Id, mockImageData);
        }

        return (spraywall, user, problems);
    }
}
