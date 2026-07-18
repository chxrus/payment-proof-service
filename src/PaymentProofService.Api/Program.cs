using PaymentProofService.Api.Features.Operations;
using PaymentProofService.Api.Features.PaymentDispatching;
using PaymentProofService.Api.Infrastructure;
using PaymentProofService.Api.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOperationsFeature();
builder.Services.AddPaymentDispatchingFeature();

var app = builder.Build();

await app.ApplyDatabaseMigrationsAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/metrics", (DispatchMetrics metrics) =>
    Results.Text(metrics.GetPrometheusPayload(), "text/plain; version=0.0.4"));

app.Run();