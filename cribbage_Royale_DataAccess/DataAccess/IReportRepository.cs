namespace cribbage_Royale_DataAccess.DataAccess
{
    public interface IReportRepository
    {
        string FindExistingReportFolio(int reporterAccountId, int reportedAccountId, int? matchId);

        string SubmitReport(int reporterAccountId, int reportedAccountId, int? matchId, string reason, string comment);
    }
}
