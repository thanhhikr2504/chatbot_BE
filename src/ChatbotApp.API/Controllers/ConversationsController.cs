using ChatbotApp.Application.DTOs;
using ChatbotApp.Application.Features.Conversations.Commands.CreateConversation;
using ChatbotApp.Application.Features.Conversations.Commands.DeleteConversation;
using ChatbotApp.Application.Features.Conversations.Queries.GetConversationById;
using ChatbotApp.Application.Features.Conversations.Queries.GetConversations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatbotApp.API.Controllers;

[ApiController]
[Authorize]
[Route("api/conversations")]
public sealed class ConversationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ConversationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ConversationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ConversationDto>>> GetAll(CancellationToken cancellationToken)
    {
        var conversations = await _mediator.Send(new GetConversationsQuery(), cancellationToken);
        return Ok(conversations);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ConversationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ConversationDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var conversation = await _mediator.Send(new GetConversationByIdQuery(id), cancellationToken);
        return Ok(conversation);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CreateConversationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreateConversationResponse>> Create(
        [FromBody] CreateConversationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CreateConversationCommand(request.Title), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteConversationCommand(id), cancellationToken);
        return NoContent();
    }
}
