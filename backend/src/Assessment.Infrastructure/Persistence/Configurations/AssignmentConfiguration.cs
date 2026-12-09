using Assessment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assessment.Infrastructure.Persistence.Configurations
{
    public class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
    {
        public void Configure(EntityTypeBuilder<Assignment> e)
        {
            e.Property(x => x.Relation).HasConversion<string>();
            e.HasIndex(x => new { x.CycleId, x.RevieweeId, x.ReviewerId }).IsUnique();
            e.HasOne<Cycle>().WithMany()
                .HasForeignKey(x => x.CycleId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Employee>().WithMany()
                .HasForeignKey(x => x.RevieweeId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Employee>().WithMany()
                .HasForeignKey(x => x.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
