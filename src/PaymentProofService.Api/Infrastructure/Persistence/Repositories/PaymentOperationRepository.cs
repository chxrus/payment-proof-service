using Microsoft.EntityFrameworkCore;
using Npgsql;
using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Domain.Entities;
using PaymentProofService.Api.Domain.Enums;

namespace PaymentProofService.Api.Infrastructure.Persistence.Repositories;

public sealed class PaymentOperationRepository(PaymentProofDbContext dbContext)
    : IPaymentOperationRepository
{
    private const string OperationsPrimaryKey = "pk_operations";
    private const string ProviderPaymentIdUniqueIndex = "ix_operations_provider_payment_id";

    public async Task<bool> TryCreateAsync(
        PaymentOperation operation,
        CancellationToken cancellationToken)
    {
        dbContext.Operations.Add(operation);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
                  {
                      SqlState: PostgresErrorCodes.UniqueViolation,
                      ConstraintName: OperationsPrimaryKey,
                  })
        {
            return false;
        }
    }

    public Task<PaymentOperation?> GetAsync(
        string operationId,
        CancellationToken cancellationToken)
    {
        return dbContext.Operations
            .AsNoTracking()
            .SingleOrDefaultAsync(
                operation => operation.OperationId == operationId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<OperationEvent>> GetEventsAsync(
        string operationId,
        CancellationToken cancellationToken)
    {
        return await dbContext.OperationEvents
            .AsNoTracking()
            .Where(operationEvent => operationEvent.OperationId == operationId)
            .OrderBy(operationEvent => operationEvent.EventId)
            .ToListAsync(cancellationToken);
    }

    public async Task<SubmitOperationOutcome> SubmitAsync(
        string operationId,
        DateTimeOffset submittedAt,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);

        var lockedOperations = await dbContext.Operations
            .FromSqlInterpolated(
                $"SELECT * FROM operations WHERE operation_id = {operationId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        var operation = lockedOperations.SingleOrDefault();

        if (operation is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return new SubmitOperationOutcome(null, false);
        }

        var isNewSubmission = operation.TrySubmit(submittedAt);
        if (isNewSubmission)
        {
            dbContext.SubmissionIntents.Add(operation.SubmissionIntent!);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new SubmitOperationOutcome(operation, isNewSubmission);
    }

    public async Task<ReceiveReceiptOutcome> ReceiveReceiptAsync(
        string operationId,
        string providerPaymentId,
        string result,
        string message,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken)
    {
        var targetStatus = result switch
        {
            "COMPLETED" => OperationStatus.Completed,
            "REJECTED" => OperationStatus.Rejected,
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, null),
        };

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var operation = await dbContext.Operations
            .FromSqlInterpolated(
                $"SELECT * FROM operations WHERE operation_id = {operationId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (operation is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return ReceiveReceiptOutcome.NotFound;
        }

        var operationWithProviderPaymentId = await dbContext.Operations
            .FromSqlInterpolated(
                $"SELECT * FROM operations WHERE provider_payment_id = {providerPaymentId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (operationWithProviderPaymentId is not null
            && operationWithProviderPaymentId.OperationId != operationId)
        {
            await transaction.CommitAsync(cancellationToken);
            return ReceiveReceiptOutcome.ProviderPaymentIdConflict;
        }

        var applicationResult = operation.ApplyReceipt(
            providerPaymentId,
            targetStatus,
            message,
            occurredAt);
        if (applicationResult == ReceiptApplicationResult.ProviderPaymentIdConflict)
        {
            await transaction.CommitAsync(cancellationToken);
            return ReceiveReceiptOutcome.ProviderPaymentIdConflict;
        }

        var intent = await dbContext.SubmissionIntents
            .FromSqlInterpolated(
                $"SELECT * FROM submission_intents WHERE operation_id = {operationId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        intent?.MarkSent(occurredAt);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
                  {
                      SqlState: PostgresErrorCodes.UniqueViolation,
                      ConstraintName: ProviderPaymentIdUniqueIndex,
                  })
        {
            return ReceiveReceiptOutcome.ProviderPaymentIdConflict;
        }

        return applicationResult == ReceiptApplicationResult.Applied
            ? ReceiveReceiptOutcome.Applied
            : ReceiveReceiptOutcome.Ignored;
    }
}