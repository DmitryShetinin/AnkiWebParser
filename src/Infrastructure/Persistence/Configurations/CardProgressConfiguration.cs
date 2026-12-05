using Core.Models.Collection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class CardProgressConfiguration : IEntityTypeConfiguration<CardProgress>
{
    public void Configure(EntityTypeBuilder<CardProgress> builder)
    {
        builder.ToTable("CardProgress");
        builder.HasKey(progress => progress.Id);
        builder.Property(progress => progress.Id).ValueGeneratedNever();
        builder.Property(progress => progress.State).HasConversion<int>().IsRequired();
        builder.Property(progress => progress.Due).IsRequired();
        builder.Property(progress => progress.Version).IsConcurrencyToken().HasDefaultValue(0);
        builder.HasIndex(progress => new { progress.UserId, progress.CardId }).IsUnique();
        builder.HasIndex(progress => new { progress.UserId, progress.Due });

        builder.HasOne(progress => progress.User)
            .WithMany(user => user.CardProgresses)
            .HasForeignKey(progress => progress.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(progress => progress.Card)
            .WithOne(card => card.Progress)
            .HasForeignKey<CardProgress>(progress => new { progress.CardId, progress.UserId })
            .HasPrincipalKey<SavedCard>(card => new { card.Id, card.UserId })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
