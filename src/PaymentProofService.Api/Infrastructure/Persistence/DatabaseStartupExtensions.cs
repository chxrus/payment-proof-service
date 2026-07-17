using Microsoft.EntityFrameworkCore;

namespace PaymentProofService.Api.Infrastructure.Persistence;

public static class DatabaseStartupExtensions
{
    public static async Task ApplyDatabaseMigrationsAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PaymentProofDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}