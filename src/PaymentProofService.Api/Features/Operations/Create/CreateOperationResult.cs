namespace PaymentProofService.Api.Features.Operations.Create;

public abstract record CreateOperationResult
{
    private CreateOperationResult()
    {
    }

    public sealed record Created(CreateOperationResponse Operation)
        : CreateOperationResult;

    public sealed record AlreadyExists
        : CreateOperationResult;
}