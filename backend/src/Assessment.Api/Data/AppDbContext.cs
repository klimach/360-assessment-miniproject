using Microsoft.EntityFrameworkCore;
using Assessment.Domain.Entities;

namespace Assessment.Api.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext (options)
    {
        public DbSet<Answer> Answers { get; set; }
        public DbSet<Assignment> Assignments { get; set; }
        public DbSet<Competency> Competencies { get; set; }
        public DbSet<Cycle> Cycles { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<Template> Templates { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Answer>(e =>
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
            });
            modelBuilder.Entity<Assignment>(e => 
            {
                e.Property(x => x.Relation).HasConversion<string>();
                e.HasIndex(x => new {x.CycleId, x.RevieweeId, x.ReviewerId}).IsUnique();
                e.HasOne<Cycle>().WithMany()
                    .HasForeignKey(x => x.CycleId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne<Employee>().WithMany()
                    .HasForeignKey(x => x.RevieweeId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne<Employee>().WithMany()
                    .HasForeignKey(x => x.ReviewerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Competency>(e => 
            {
                e.Property(x => x.Name).IsRequired().HasMaxLength(100);
                e.HasIndex(x => x.Name).IsUnique();
            });
            modelBuilder.Entity<Cycle>(e => 
            {
                e.Property(x => x.Name).IsRequired().HasMaxLength(200);
                e.Property(x => x.Status).HasConversion<string>();
                e.HasOne<Template>().WithMany()
                    .HasForeignKey(x => x.TemplateId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Employee>(e => 
            {
                e.Property(x => x.FullName).IsRequired().HasMaxLength(200);
                e.Property(x => x.Email).IsRequired().HasMaxLength(200);
                e.Property(x => x.PasswordHash).IsRequired();
                e.HasIndex(x => x.Email).IsUnique();
                e.HasOne<Employee>().WithMany()
                    .HasForeignKey(x => x.ManagerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Question>(e => 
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
                e.ToTable(t => t.HasCheckConstraint("CK_Quetion_Type_Competency", "(\"Type\" = 'Rating' AND \"CompetencyId\" IS NOT NULL) OR (\"Type\" = 'Text' AND \"CompetencyId\" IS NULL)"));
            });
            modelBuilder.Entity<Template>(e => 
            {
                e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            });
        }
    }
}