using Microsoft.EntityFrameworkCore;

namespace PaymentProofService.Api.Infrastructure.Persistence;

public static class PaymentProofDbContextOptionsBuilderExtensions
{
    public static DbContextOptionsBuilder UsePaymentProofDatabase(
        this DbContextOptionsBuilder optionsBuilder,
        string? connectionString)
    {
        optionsBuilder.UseNpgsql(connectionString);
        optionsBuilder.UseSnakeCaseNamingConvention();

        return optionsBuilder;
    }
}