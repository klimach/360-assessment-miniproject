using System.ComponentModel.DataAnnotations;

namespace Assessment.Infrastructure.Persistence
{
    public class DatabaseOptions
    {
        public const string SectionName = "ConnectionStrings";

        [Required]
        public string Default { get; set; } = null!;
    }
}
