using System;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using CribbageRoyale.Exceptions;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public class ReportRepository : IReportRepository
    {
        private const int FolioLength = 12;
        private const string ExistingReportQueryFailureMessage = "The existing report could not be queried.";
        private const string ReportCreationFailureMessage = "The report could not be saved.";

        public string FindExistingReportFolio(int reporterAccountId, int reportedAccountId, int? matchId)
        {
            return Execute(
                context => QueryExistingReportFolio(context, reporterAccountId, reportedAccountId, matchId),
                ExistingReportQueryFailureMessage);
        }

        public string SubmitReport(int reporterAccountId, int reportedAccountId, int? matchId, string reason, string comment)
        {
            return Execute(
                context => AddReport(context, reporterAccountId, reportedAccountId, matchId, reason, comment),
                ReportCreationFailureMessage);
        }

        private TResult Execute<TResult>(Func<CribbageEntities, TResult> operation, string failureMessage)
        {
            TResult result;

            try
            {
                using (CribbageEntities context = new CribbageEntities())
                {
                    result = operation(context);
                }
            }
            catch (DbUpdateException updateException)
            {
                throw new DataAccessException(failureMessage, updateException);
            }
            catch (EntityException entityException)
            {
                throw new DataAccessException(failureMessage, entityException);
            }
            catch (SqlException sqlException)
            {
                throw new DataAccessException(failureMessage, sqlException);
            }

            return result;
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
