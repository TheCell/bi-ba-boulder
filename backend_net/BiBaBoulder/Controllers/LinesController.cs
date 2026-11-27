using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Thecell.Bibaboulder.Common.Commands;
using Thecell.Bibaboulder.Common.Queries;
using Thecell.Bibaboulder.Model.Authorization;
using Thecell.Bibaboulder.Model.Dto.Outdoor;
using Thecell.Bibaboulder.Outdoor.Handler;

namespace Thecell.Bibaboulder.BiBaBoulder.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class LinesController : ControllerBase
{
    private readonly IQueryHandler<GetLinesByBlocIdQuery, ICollection<LineDto>> _getLinesByBlocIdQueryHandler;
    private readonly IQueryHandler<GetLinesBySectorQuery, ICollection<InteractiveMapLineDto>> _getLinesBySectorQueryHandler;
    private readonly IQueryHandler<GetLineQuery, LineDto> _getLineQueryHandler;
    private readonly ICommandHandler<CreateLineCommand> _createLineCommandHandler;
    private readonly ICommandHandler<UpdateLineCommand> _updateLineCommandHandler;
    private readonly ICommandHandler<DeleteLineCommand> _deleteLineCommandHandler;

    public LinesController(
        IQueryHandler<GetLinesByBlocIdQuery, ICollection<LineDto>> getLinesByBlocIdQueryHandler,
        IQueryHandler<GetLinesBySectorQuery, ICollection<InteractiveMapLineDto>> getLinesBySectorQueryHandler,
        IQueryHandler<GetLineQuery, LineDto> getLineQueryHandler,
        ICommandHandler<CreateLineCommand> createLineCommandHandler,
        ICommandHandler<UpdateLineCommand> updateLineCommandHandler,
        ICommandHandler<DeleteLineCommand> deleteLineCommandHandler)
    {
        _getLinesByBlocIdQueryHandler = getLinesByBlocIdQueryHandler;
        _getLinesBySectorQueryHandler = getLinesBySectorQueryHandler;
        _getLineQueryHandler = getLineQueryHandler;
        _createLineCommandHandler = createLineCommandHandler;
        _updateLineCommandHandler = updateLineCommandHandler;
        _deleteLineCommandHandler = deleteLineCommandHandler;
    }

    [HttpGet("{lineId}")]
    [AllowAnonymous]
    public async Task<LineDto> GetLine(Guid lineId)
    {
        return await _getLineQueryHandler.HandleAsync(
            new GetLineQuery { Id = lineId });
    }

    [HttpGet("by-bloc/{blocId}")]
    [AllowAnonymous]
    public async Task<ICollection<LineDto>> GetLinesByBlocId(Guid blocId)
    {
        return await _getLinesByBlocIdQueryHandler.HandleAsync(
            new GetLinesByBlocIdQuery { BlocId = blocId });
    }

    [HttpGet("by-sector/{sectorId}")]
    [AllowAnonymous]
    public async Task<ICollection<InteractiveMapLineDto>> GetLinesBySector(Guid sectorId)
    {
        return await _getLinesBySectorQueryHandler.HandleAsync(
            new GetLinesBySectorQuery { SectorId = sectorId });
    }

    [HttpPost("for-bloc/{blocId}")]
    [Authorize(Roles = $"{AuthorizationRoles.Editor},{AuthorizationRoles.Admin}")]
    public async Task<LineDto> CreateLineForBloc(Guid blocId, [FromBody] CreateLineCommand command)
    {
        command.BlocId = blocId;
        await _createLineCommandHandler.HandleAsync(command);
        return await _getLineQueryHandler.HandleAsync(new GetLineQuery { Id = command.Id });
    }

    [HttpPost("{id}")]
    [Authorize(Roles = $"{AuthorizationRoles.Editor},{AuthorizationRoles.Admin}")]
    public async Task<LineDto> UpdateLine(Guid id, [FromBody] UpdateLineCommand command)
    {
        command.Id = id;
        await _updateLineCommandHandler.HandleAsync(command);
        return await _getLineQueryHandler.HandleAsync(new GetLineQuery { Id = id });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = $"{AuthorizationRoles.Editor},{AuthorizationRoles.Admin}")]
    public async Task DeleteLine(Guid id)
    {
        var command = new DeleteLineCommand
        {
            Id = id
        };
        await _deleteLineCommandHandler.HandleAsync(command);
    }
}
