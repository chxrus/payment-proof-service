using PaymentProofService.Api.Features.Operations.Create;

namespace PaymentProofService.Api.Features.Operations;

public static class DependencyInjection
{
    public static IServiceCollection AddOperationsFeature(this IServiceCollection services)
    {
        services.AddScoped<ICreateOperationHandler, CreateOperationHandler>();

        return services;
    }
}