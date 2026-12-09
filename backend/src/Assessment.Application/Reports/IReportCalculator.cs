namespace Assessment.Application.Reports
{
    public interface IReportCalculator
    {
        ReportResult Calculate(ReportInput input);
    }
}
