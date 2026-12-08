using System.ComponentModel.DataAnnotations;

namespace Assessment.Application.Cycles.Contracts
{
    public record CreateCycleRequest(
        [Required, MaxLength(200)] string Name,
        [Required] int? TemplateId);
}
