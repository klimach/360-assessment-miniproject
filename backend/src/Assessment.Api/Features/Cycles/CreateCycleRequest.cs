using System.ComponentModel.DataAnnotations;

namespace Assessment.Api.Features.Cycles
{
    public record CreateCycleRequest(
        [Required, MaxLength(200)] string Name,
        [Required] int? TemplateId);
}
