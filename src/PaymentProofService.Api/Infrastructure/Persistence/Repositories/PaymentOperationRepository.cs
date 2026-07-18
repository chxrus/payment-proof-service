using Microsoft.EntityFrameworkCore;
using Npgsql;
using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Infrastructure.Persistence.Repositories;

public sealed class PaymentOperationRepository(PaymentProofDbContext dbContext)
    : IPaymentOperationRepository
{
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
                ConstraintName: "pk_operations",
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
}
