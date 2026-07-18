using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using PaymentProofService.Api.Features.Operations.Create;
using PaymentProofService.Api.Features.Operations.Get;
using PaymentProofService.Api.Features.Operations.GetEvents;
using PaymentProofService.Api.Features.Operations.Submit;

namespace PaymentProofService.Api.Features.Operations;

[ApiController]
[Route("operations")]
public sealed class OperationsController(
    ICreateOperationHandler createOperationHandler,
    IGetOperationHandler getOperationHandler,
    IGetOperationEventsHandler getOperationEventsHandler,
    ISubmitOperationHandler submitOperationHandler)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<OperationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OperationResponse>> CreateAsync(
        [FromBody] CreateOperationRequest request,
        CancellationToken cancellationToken)
    {
        var amount = decimal.Parse(
            request.Amount,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture);

        var command = new CreateOperationCommand(
            request.OperationId,
            amount,
            request.Currency,
            request.Description);

        var result = await createOperationHandler.HandleAsync(
            command,
            cancellationToken);

        return result switch
        {
            CreateOperationResult.Created created => StatusCode(
                StatusCodes.Status201Created,
                created.Operation),
            CreateOperationResult.AlreadyExists => Conflict(),
            _ => throw new InvalidOperationException("Unknown create operation result."),
        };
    }

    [HttpGet("{operationId}")]
    [ProducesResponseType<OperationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OperationResponse>> GetAsync(
        string operationId,
        CancellationToken cancellationToken)
    {
        var operation = await getOperationHandler.HandleAsync(
            operationId,
            cancellationToken);

        return operation is null
            ? NotFound()
            : Ok(operation);
    }

    [HttpGet("{operationId}/events")]
    [ProducesResponseType<IReadOnlyList<OperationEventResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OperationEventResponse>>> GetEventsAsync(
        string operationId,
        CancellationToken cancellationToken)
    {
        var result = await getOperationEventsHandler.HandleAsync(
            operationId,
            cancellationToken);

        return result switch
        {
            GetOperationEventsResult.Found found => Ok(found.Events),
            GetOperationEventsResult.NotFound => NotFound(),
            _ => throw new InvalidOperationException("Unknown get operation events result."),
        };
    }

    [HttpPost("{operationId}/submit")]
    [ProducesResponseType<OperationResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<OperationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OperationResponse>> SubmitAsync(
        string operationId,
        CancellationToken cancellationToken)
    {
        var result = await submitOperationHandler.HandleAsync(
            operationId,
            cancellationToken);

        return result switch
        {
            SubmitOperationResult.Accepted accepted => Accepted(accepted.Operation),
            SubmitOperationResult.Current current => Ok(current.Operation),
            SubmitOperationResult.NotFound => NotFound(),
            _ => throw new InvalidOperationException("Unknown submit operation result."),
        };
    }
}