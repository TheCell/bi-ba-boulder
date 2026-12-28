using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Thecell.Bibaboulder.Common.Commands;
using Thecell.Bibaboulder.Common.Queries;
using Thecell.Bibaboulder.Indoor.Handler;
using Thecell.Bibaboulder.Model.Authorization;
using Thecell.Bibaboulder.Model.Dto.Indoor;

namespace Thecell.Bibaboulder.BiBaBoulder.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class SpraywallsController : ControllerBase
{
    private readonly IQueryHandler<GetSpraywallsQuery, ICollection<SpraywallDto>> _getSpraywallsQueryHandler;
    private readonly IQueryHandler<SearchSpraywallProblemsQuery, SpraywallProblemListDto> _searchProblemsQueryHandler;
    private readonly IQueryHandler<GetSpraywallProblemQuery, SpraywallProblemDto> _getSpraywallProblemQueryHandler;
    private readonly IQueryHandler<GetSpraywallQuery, SpraywallDto> _getSpraywallQueryHandler;
    private readonly ICommandHandler<CreateSpraywallCommand> _createSpraywallCommandHandler;
    private readonly ICommandHandlerWithExtraTransaction<CreateSpraywallProblemCommand> _createProblemCommandHandler;

    public SpraywallsController(
        IQueryHandler<GetSpraywallsQuery, ICollection<SpraywallDto>> getSpraywallsQueryHandler,
        IQueryHandler<SearchSpraywallProblemsQuery, SpraywallProblemListDto> searchProblemsQueryHandler,
        IQueryHandler<GetSpraywallProblemQuery, SpraywallProblemDto> getSpraywallProblemQueryHandler,
        IQueryHandler<GetSpraywallQuery, SpraywallDto> getSpraywallQueryHandler,
        ICommandHandler<CreateSpraywallCommand> createSpraywallCommandHandler,
        ICommandHandlerWithExtraTransaction<CreateSpraywallProblemCommand> createProblemCommandHandler)
    {
        _getSpraywallsQueryHandler = getSpraywallsQueryHandler;
        _searchProblemsQueryHandler = searchProblemsQueryHandler;
        _getSpraywallProblemQueryHandler = getSpraywallProblemQueryHandler;
        _getSpraywallQueryHandler = getSpraywallQueryHandler;
        _createSpraywallCommandHandler = createSpraywallCommandHandler;
        _createProblemCommandHandler = createProblemCommandHandler;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ICollection<SpraywallDto>> GetSpraywalls()
    {
        return await _getSpraywallsQueryHandler.HandleAsync(new GetSpraywallsQuery());
    }

    [HttpGet("{id}")]
    [AllowAnonymous]
    public async Task<SpraywallDto> GetSpraywall(Guid id)
    {
        return await _getSpraywallQueryHandler.HandleAsync(new GetSpraywallQuery { Id = id });
    }

    [HttpPost]
    [Authorize(Roles = $"{AuthorizationRoles.ContentAdmin},{AuthorizationRoles.Admin}")]
    public async Task<SpraywallDto> CreateSpraywall([FromBody] CreateSpraywallCommand command)
    {
        await _createSpraywallCommandHandler.HandleAsync(command);
        return await _getSpraywallQueryHandler.HandleAsync(new GetSpraywallQuery { Id = command.Id });
    }

    [HttpPost("{id}/problems")]
    [AllowAnonymous]
    public async Task<SpraywallProblemListDto> SearchSpraywallProblems(Guid id, [FromBody] SearchProblemsRequest? request)
    {
        var query = new SearchSpraywallProblemsQuery
        {
            SpraywallId = id,
            GradeMin = request?.GradeMin,
            GradeMax = request?.GradeMax,
            Name = request?.Name,
            Creator = request?.Creator,
            DateOrder = request?.DateOrder ?? "desc",
            Page = request?.Page ?? 1
        };

        return await _searchProblemsQueryHandler.HandleAsync(query);
    }

    [HttpPut("{id}/problem")]
    [Authorize(Roles = AuthorizationRoles.Editor)]
    public async Task<SpraywallProblemDto> CreateSpraywallProblem(Guid id, [FromBody] CreateSpraywallProblemCommand command)
    {
        command.SpraywallId = id;
        await _createProblemCommandHandler.HandleAsync(command);

        return await _getSpraywallProblemQueryHandler.HandleAsync(
            new GetSpraywallProblemQuery
            {
                Id = command.Id
            });
    }
}
