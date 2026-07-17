using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PaymentProofService.Api.Infrastructure.Persistence;

public sealed class PaymentProofDbContextFactory : IDesignTimeDbContextFactory<PaymentProofDbContext>
{
    public PaymentProofDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");

        var optionsBuilder = new DbContextOptionsBuilder<PaymentProofDbContext>();
        optionsBuilder.UsePaymentProofDatabase(connectionString);

        return new PaymentProofDbContext(optionsBuilder.Options);
    }
}