using Assessment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Assessment.Infrastructure.Persistence.Configurations
{
    public class QuestionConfiguration : IEntityTypeConfiguration<Question>
    {
        public void Configure(EntityTypeBuilder<Question> e)
        {
            e.HasIndex(x => new { x.TemplateId, x.Order }).IsUnique();
            e.Property(x => x.Type).HasConversion<string>();
            e.Property(x => x.Text).IsRequired().HasMaxLength(500);
            e.HasOne<Template>().WithMany()
                .HasForeignKey(x => x.TemplateId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Competency>().WithMany()
                .HasForeignKey(x => x.CompetencyId)
                .OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Question_Type_Competency", "(\"Type\" = 'Rating' AND \"CompetencyId\" IS NOT NULL) OR (\"Type\" = 'Text' AND \"CompetencyId\" IS NULL)"));
        }
    }
}
