namespace Assessment.Api.Features.Reports
{
    public record CompetencyScore(
        string Name,
        GroupScore Self,
        GroupScore Manager,
        GroupScore Peer,
        GroupScore Subordinate,
        decimal? Overall);
}
