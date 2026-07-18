using PaymentProofService.Api.Application.Abstractions.Persistence;
using PaymentProofService.Api.Application.Abstractions.Provider;
using PaymentProofService.Api.Infrastructure.BackgroundServices;
using PaymentProofService.Api.Infrastructure.Persistence;
using PaymentProofService.Api.Infrastructure.Persistence.Repositories;
using PaymentProofService.Api.Infrastructure.Provider;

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
        services.AddScoped<ISubmissionIntentRepository, SubmissionIntentRepository>();
        services.AddHttpClient<IProviderPaymentsClient, ProviderPaymentsClient>((serviceProvider, client) =>
        {
            var providerUrl = configuration["PROVIDER_URL"]
                ?? throw new InvalidOperationException("PROVIDER_URL must be configured.");
            client.BaseAddress = new Uri(providerUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddHostedService<SubmissionDispatcherService>();

        return services;
    }
}
