using PaymentProofService.Api.Features.Operations.Create;
using PaymentProofService.Api.Features.Operations.Get;
using PaymentProofService.Api.Features.Operations.GetEvents;
using PaymentProofService.Api.Features.Operations.Submit;

namespace PaymentProofService.Api.Features.Operations;

public static class DependencyInjection
{
    public static IServiceCollection AddOperationsFeature(this IServiceCollection services)
    {
        services.AddScoped<ICreateOperationHandler, CreateOperationHandler>();
        services.AddScoped<IGetOperationHandler, GetOperationHandler>();
        services.AddScoped<IGetOperationEventsHandler, GetOperationEventsHandler>();
        services.AddScoped<ISubmitOperationHandler, SubmitOperationHandler>();

        return services;
    }
}