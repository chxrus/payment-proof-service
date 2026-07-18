using Microsoft.EntityFrameworkCore;
using PaymentProofService.Api.Domain.Entities;

namespace PaymentProofService.Api.Infrastructure.Persistence;

public sealed class PaymentProofDbContext(DbContextOptions<PaymentProofDbContext> options) : DbContext(options)
{
    public DbSet<PaymentOperation> Operations => Set<PaymentOperation>();
    public DbSet<OperationEvent> OperationEvents => Set<OperationEvent>();
    public DbSet<SubmissionIntent> SubmissionIntents => Set<SubmissionIntent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentProofDbContext).Assembly);
    }
}