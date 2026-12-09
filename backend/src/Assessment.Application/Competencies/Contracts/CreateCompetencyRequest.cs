using System.ComponentModel.DataAnnotations;

namespace Assessment.Application.Competencies.Contracts
{
    public record CreateCompetencyRequest([Required, MaxLength(100)] string Name);
}
