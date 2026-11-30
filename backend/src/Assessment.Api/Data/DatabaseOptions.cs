using System.ComponentModel.DataAnnotations;

namespace Assessment.Api.Data
{
    public class DatabaseOptions
    {
        public const string SectionName = "ConnectionStrings";

        [Required]
        public string Default { get; set; } = null!;
    }
}
