using Microsoft.AspNetCore.Mvc;
using PaymentProofService.Api.Application.Abstractions.Persistence;

namespace PaymentProofService.Api.Features.Receipts;

[ApiController]
[Route("receipts")]
public sealed class ReceiptsController(IPaymentOperationRepository repository) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReceiveAsync(
        [FromBody] ReceiptRequest request,
        CancellationToken cancellationToken)
    {
        var result = await repository.ReceiveReceiptAsync(
            request.OperationId,
            request.ProviderPaymentId,
            request.Result,
            request.Message,
            request.OccurredAt!.Value,
            cancellationToken);

        return result switch
        {
            ReceiveReceiptOutcome.Applied or ReceiveReceiptOutcome.Ignored => NoContent(),
            ReceiveReceiptOutcome.ProviderPaymentIdConflict => Conflict(),
            ReceiveReceiptOutcome.NotFound => NotFound(),
            _ => throw new InvalidOperationException("Unknown receipt outcome."),
        };
    }
}