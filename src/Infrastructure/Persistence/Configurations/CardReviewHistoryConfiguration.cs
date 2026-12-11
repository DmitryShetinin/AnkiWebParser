using Core.Models.Collection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class CardReviewHistoryConfiguration : IEntityTypeConfiguration<CardReviewHistory>
{
    public void Configure(EntityTypeBuilder<CardReviewHistory> builder)
    {
        builder.ToTable("CardReviewHistory");
        builder.HasKey(review => review.Id);
        builder.Property(review => review.Id).ValueGeneratedNever();
        builder.Property(review => review.ReviewDate).IsRequired();
        builder.Property(review => review.Rating).IsRequired();
        builder.Property(review => review.StateBefore).HasConversion<int>().IsRequired();
        builder.Property(review => review.StateAfter).HasConversion<int>().IsRequired();
        builder.HasIndex(review => new { review.UserId, review.CardId, review.ReviewDate });

        builder.HasOne(review => review.User)
            .WithMany(user => user.CardReviewHistory)
            .HasForeignKey(review => review.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(review => review.Card)
            .WithMany(card => card.ReviewHistory)
            .HasForeignKey(review => new { review.CardId, review.UserId })
            .HasPrincipalKey(card => new { card.Id, card.UserId })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
