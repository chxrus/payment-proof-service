using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentProofService.Api.Domain.Entities;
using PaymentProofService.Api.Domain.Enums;
using PaymentProofService.Api.Infrastructure.Persistence.Converters;

namespace PaymentProofService.Api.Infrastructure.Persistence.Configurations;

public sealed class PaymentOperationConfiguration : IEntityTypeConfiguration<PaymentOperation>
{
    public void Configure(EntityTypeBuilder<PaymentOperation> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_operations_amount_positive",
                "amount > 0");
            table.HasCheckConstraint(
                "ck_operations_currency",
                "currency = 'RUB'");
            table.HasCheckConstraint(
                "ck_operations_status",
                "status IN ('CREATED', 'PROCESSING', 'COMPLETED', 'REJECTED')");
        });

        builder.HasKey(x => x.OperationId);

        builder.Property(x => x.OperationId)
            .HasMaxLength(128)
            .ValueGeneratedNever();

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2);

        builder.Property(x => x.Currency)
            .HasMaxLength(3);

        builder.Property(x => x.Description)
            .HasMaxLength(512);

        builder.Property(x => x.Status)
            .HasConversion(
                status => EnumStorage.ToUpperCase(status),
                value => EnumStorage.ParseDefined<OperationStatus>(value))
            .HasMaxLength(32);

        builder.Property(x => x.ProviderPaymentId)
            .HasMaxLength(128);

        builder.HasIndex(x => x.ProviderPaymentId)
            .IsUnique()
            .HasFilter("provider_payment_id IS NOT NULL");

        builder.Navigation(x => x.Events)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}