namespace Assessment.Api.Features.Reports
{
    public interface IReportCalculator
    {
        ReportResult Calculate(ReportInput input);
    }
}
