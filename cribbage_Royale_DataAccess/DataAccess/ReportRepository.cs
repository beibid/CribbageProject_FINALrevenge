using System;
using System.Linq;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public class ReportRepository : IReportRepository
    {
        private const int FolioLength = 12;
        private const string ExistingReportQueryFailureMessage = "The existing report could not be queried.";
        private const string ReportCreationFailureMessage = "The report could not be saved.";

        public string FindExistingReportFolio(int reporterAccountId, int reportedAccountId, int? matchId)
        {
            return DatabaseOperation.Run(
                context => QueryExistingReportFolio(context, reporterAccountId, reportedAccountId, matchId),
                ExistingReportQueryFailureMessage);
        }

        public string SubmitReport(int reporterAccountId, int reportedAccountId, int? matchId, string reason, string comment)
        {
            return DatabaseOperation.Run(
                context => AddReport(context, reporterAccountId, reportedAccountId, matchId, reason, comment),
                ReportCreationFailureMessage);
        }

        private string QueryExistingReportFolio(CribbageEntities context, int reporterAccountId, int reportedAccountId, int? matchId)
        {
            string existingFolio = string.Empty;
            report existingReport = context.report.FirstOrDefault(currentReport => currentReport.reporter_account_id == reporterAccountId && currentReport.reported_account_id == reportedAccountId && currentReport.match_id == matchId);
            if (existingReport != null)
            {
                existingFolio = existingReport.reference_code;
            }
            return existingFolio;
        }

        private string AddReport(CribbageEntities context, int reporterAccountId, int reportedAccountId, int? matchId, string reason, string comment)
        {
            string generatedFolio = GenerateFolio();
            report newReport = new report();
            newReport.reference_code = generatedFolio;
            newReport.reporter_account_id = reporterAccountId;
            newReport.reported_account_id = reportedAccountId;
            newReport.match_id = matchId;
            newReport.reason = reason;
            newReport.comment = comment;
            newReport.reported_at = DateTime.Now;
            newReport.report_status = ReportStatus.Pending;
            context.report.Add(newReport);
            context.SaveChanges();
            return generatedFolio;
        }

        private string GenerateFolio()
        {
            string rawFolio = Guid.NewGuid().ToString("N").ToUpper();
            string folio = rawFolio.Substring(0, FolioLength);
            return folio;
        }
    }
}
