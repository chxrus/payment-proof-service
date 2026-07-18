using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Infrastructure.Persistence;
using PaymentProofService.Api.Infrastructure.Persistence.Repositories;

namespace PaymentProofService.Api.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var postgresConnectionString = configuration.GetConnectionString("Postgres");

        services.AddDbContext<PaymentProofDbContext>(options =>
        {
            options.UsePaymentProofDatabase(postgresConnectionString);
        });
        services.AddScoped<IPaymentOperationRepository, PaymentOperationRepository>();

        return services;
    }
}
