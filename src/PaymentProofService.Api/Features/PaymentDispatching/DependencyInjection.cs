namespace PaymentProofService.Api.Features.PaymentDispatching;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentDispatchingFeature(this IServiceCollection services)
    {
        services.AddScoped<ISubmissionDispatcher, SubmissionDispatcher>();
        return services;
    }
}