using Assessment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assessment.Infrastructure.Persistence.Configurations 
{
    public class AnswerConfiguration: IEntityTypeConfiguration<Answer>
    {
        public void Configure(EntityTypeBuilder<Answer> e) 
        {
            e.Property(x => x.Text).HasMaxLength(1000);
            e.HasIndex(x => new { x.AssignmentId, x.QuestionId }).IsUnique();
            e.HasOne<Assignment>().WithMany()
                .HasForeignKey(x => x.AssignmentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Question>().WithMany()
                .HasForeignKey(x => x.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Answer_Rating_Range", "\"Rating\"  IS NULL OR (\"Rating\" BETWEEN 1 AND 5)");
                t.HasCheckConstraint("CK_Answer_Rating_Xor_Text", "(\"Rating\" IS NOT NULL AND \"Text\" IS NULL) OR (\"Rating\" IS NULL AND \"Text\" IS NOT NULL)");
            });
        }
    }
}
