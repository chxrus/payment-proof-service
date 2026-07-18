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
}
