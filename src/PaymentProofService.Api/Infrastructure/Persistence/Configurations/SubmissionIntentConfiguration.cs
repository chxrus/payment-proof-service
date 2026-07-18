using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentProofService.Api.Domain.Entities;
using PaymentProofService.Api.Domain.Enums;
using PaymentProofService.Api.Infrastructure.Persistence.Converters;

namespace PaymentProofService.Api.Infrastructure.Persistence.Configurations;

public sealed class SubmissionIntentConfiguration : IEntityTypeConfiguration<SubmissionIntent>
{
    public void Configure(EntityTypeBuilder<SubmissionIntent> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OperationId)
            .HasMaxLength(128);

        builder.Property(x => x.Status)
            .HasConversion(
                status => EnumStorage.ToUpperCase(status),
                value => EnumStorage.ParseDefined<SubmissionIntentStatus>(value))
            .HasMaxLength(32);

        builder.Property(x => x.LastError)
            .HasMaxLength(2048);

        builder.HasIndex(x => x.OperationId)
            .IsUnique();

        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });

        builder.HasOne(x => x.Operation)
            .WithOne(x => x.SubmissionIntent)
            .HasForeignKey<SubmissionIntent>(x => x.OperationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}