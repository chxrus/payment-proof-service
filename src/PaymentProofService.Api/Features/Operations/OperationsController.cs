using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using PaymentProofService.Api.Features.Operations.Create;

namespace PaymentProofService.Api.Features.Operations;

[ApiController]
[Route("operations")]
public sealed class OperationsController(ICreateOperationHandler createOperationHandler)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CreateOperationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreateOperationResponse>> CreateAsync(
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
}