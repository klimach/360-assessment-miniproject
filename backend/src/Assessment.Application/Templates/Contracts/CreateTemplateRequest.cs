using System.ComponentModel.DataAnnotations;

namespace Assessment.Application.Templates.Contracts
{
    public record CreateTemplateRequest([Required, MaxLength(200)] string Name);
}
