using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Application.Abstractions.Persistence;

public sealed record SubmitOperationOutcome(
    PaymentOperation? Operation,
    bool IsNewSubmission);