using Core.Models.User;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class SchedulerSettingsConfiguration : IEntityTypeConfiguration<SchedulerSettings>
{
    public void Configure(EntityTypeBuilder<SchedulerSettings> builder)
    {
        builder.ToTable("SchedulerSettings");
        builder.HasKey(settings => settings.UserId);
        builder.Property(settings => settings.DesiredRetention).IsRequired();
        builder.Property(settings => settings.EnableFuzzing).IsRequired();
        builder.Property(settings => settings.MaximumIntervalDays).IsRequired();
        builder.Property(settings => settings.LearningStepsJson).HasColumnType("jsonb").IsRequired();
        builder.Property(settings => settings.RelearningStepsJson).HasColumnType("jsonb").IsRequired();
        builder.Property(settings => settings.ParametersJson).HasColumnType("jsonb").IsRequired();
        builder.Property(settings => settings.UpdatedAt).IsRequired();
        builder.HasOne(settings => settings.User)
            .WithOne(user => user.SchedulerSettings)
            .HasForeignKey<SchedulerSettings>(settings => settings.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
