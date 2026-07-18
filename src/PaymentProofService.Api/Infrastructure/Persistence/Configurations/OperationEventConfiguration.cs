using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentProofService.Api.Domain.Entities;
using PaymentProofService.Api.Domain.Enums;
using PaymentProofService.Api.Infrastructure.Persistence.Converters;

namespace PaymentProofService.Api.Infrastructure.Persistence.Configurations;

public sealed class OperationEventConfiguration : IEntityTypeConfiguration<OperationEvent>
{
    public void Configure(EntityTypeBuilder<OperationEvent> builder)
    {
        builder.HasKey(x => x.EventId);

        builder.Property(x => x.EventId)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.OperationId)
            .HasMaxLength(128);

        builder.Property(x => x.Type)
            .HasConversion(
                value => EnumStorage.ToUpperCase(value),
                value => EnumStorage.ParseDefined<OperationEventType>(value))
            .HasMaxLength(64);

        builder.Property(x => x.FromStatus)
            .HasConversion(
                status => status.HasValue
                    ? EnumStorage.ToUpperCase(status.Value)
                    : null,
                value => value == null
                    ? null
                    : EnumStorage.ParseDefined<OperationStatus>(value))
            .HasMaxLength(32);

        builder.Property(x => x.ToStatus)
            .HasConversion(
                status => EnumStorage.ToUpperCase(status),
                value => EnumStorage.ParseDefined<OperationStatus>(value))
            .HasMaxLength(32);

        builder.Property(x => x.Message)
            .HasMaxLength(512);

        builder.HasIndex(x => new { x.OperationId, x.EventId });

        builder.HasOne(x => x.Operation)
            .WithMany(x => x.Events)
            .HasForeignKey(x => x.OperationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}