namespace Assessment.Application.Reports.Contracts
{
    public record CompetencyScore(
        string Name,
        GroupScore Self,
        GroupScore Manager,
        GroupScore Peer,
        GroupScore Subordinate,
        decimal? Overall);
}
