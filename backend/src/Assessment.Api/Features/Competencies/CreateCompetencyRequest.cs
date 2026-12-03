using System.ComponentModel.DataAnnotations;

namespace Assessment.Api.Features.Competencies
{
    public record CreateCompetencyRequest([Required, MaxLength(100)] string Name);
}
