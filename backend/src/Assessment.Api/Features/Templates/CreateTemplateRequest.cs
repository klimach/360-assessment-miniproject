using System.ComponentModel.DataAnnotations;

namespace Assessment.Api.Features.Templates
{
    public record CreateTemplateRequest([Required, MaxLength(200)] string Name);
}
