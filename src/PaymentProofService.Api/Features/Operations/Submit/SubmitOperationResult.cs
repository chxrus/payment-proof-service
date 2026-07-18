namespace PaymentProofService.Api.Features.Operations.Submit;

public abstract record SubmitOperationResult
{
    private SubmitOperationResult()
    {
    }

    public sealed record Accepted(OperationResponse Operation)
        : SubmitOperationResult;

    public sealed record Current(OperationResponse Operation)
        : SubmitOperationResult;

    public sealed record NotFound : SubmitOperationResult;
}