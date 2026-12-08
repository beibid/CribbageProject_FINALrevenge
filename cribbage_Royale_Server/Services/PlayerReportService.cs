using System;
using System.ServiceModel;
using cribbage_Royale_DataAccess.DataAccess;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using CribbageRoyale.Exceptions;
using CribbageRoyale.Server.Faults;
using CribbageRoyale.Server.Sessions;
using Microsoft.Extensions.Logging;

namespace CribbageRoyale.Server.Services
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall)]
    public class PlayerReportService : IPlayerReport
    {
        private const int FirstRegisteredAccountId = 1;
        private const int MaximumCommentLength = 500;

        private readonly CallerSession _callerSession;
        private readonly IReportRepository _reportRepository;
        private readonly IPlayerProfileRepository _profileRepository;
        private readonly ILogger _logger;

        public PlayerReportService(
            CallerSession callerSession,
            IReportRepository reportRepository,
            IPlayerProfileRepository profileRepository,
            ILogger logger)
        {
            _callerSession = callerSession;
            _reportRepository = reportRepository;
            _profileRepository = profileRepository;
            _logger = logger;
        }

        public ReportReceipt ReportPlayer(PlayerReport report)
        {
            SessionIdentity caller = _callerSession.RequireRegisteredAccount();
            EnsureReasonIsValid(report);
            EnsureCommentIsValid(report.Comment);
            EnsureIsOtherAccount(caller.AccountId, report.ReportedAccountId);
            ReportReceipt receipt;

            try
            {
                EnsureAccountIsAvailable(_profileRepository.IsAccountAvailable(report.ReportedAccountId));
                receipt = SaveReport(caller.AccountId, report);
            }
            catch (DataAccessException dataAccessException)
            {
                throw BuildServiceFault(dataAccessException);
            }

            return receipt;
        }

        private ReportReceipt SaveReport(int reporterAccountId, PlayerReport report)
        {
            ReportReceipt receipt = new ReportReceipt();
            receipt.Folio = _reportRepository.FindExistingReportFolio(reporterAccountId, report.ReportedAccountId, null);
            receipt.WasAlreadyReported = receipt.Folio.Length > 0;

            if (receipt.WasAlreadyReported)
            {
                _logger.LogInformation("A duplicate report was not saved.");
            }
            else
            {
                receipt.Folio = _reportRepository.SubmitReport(
                    reporterAccountId,
                    report.ReportedAccountId,
                    null,
                    ToReasonCode(report.Reason),
                    NormalizeComment(report.Comment));
            }

            return receipt;
        }

        private void EnsureReasonIsValid(PlayerReport report)
        {
            if (report == null || !Enum.IsDefined(typeof(ReportReasonKind), report.Reason))
            {
                throw BuildReportFault(ReportFailure.InvalidReason);
            }
        }

        private void EnsureCommentIsValid(string comment)
        {
            if (NormalizeComment(comment).Length > MaximumCommentLength)
            {
                throw BuildReportFault(ReportFailure.CommentTooLong);
            }
        }

        private void EnsureIsOtherAccount(int callerAccountId, int reportedAccountId)
        {
            if (reportedAccountId < FirstRegisteredAccountId)
            {
                throw BuildReportFault(ReportFailure.InvalidAccountId);
            }

            if (reportedAccountId == callerAccountId)
            {
                throw BuildReportFault(ReportFailure.CannotTargetSelf);
            }
        }

        private void EnsureAccountIsAvailable(bool isAvailable)
        {
            if (!isAvailable)
            {
                throw BuildReportFault(ReportFailure.AccountUnavailable);
            }
        }

        private static string NormalizeComment(string comment)
        {
            string normalizedComment = string.Empty;

            if (comment != null)
            {
                normalizedComment = comment.Trim();
            }

            return normalizedComment;
        }

        private static string ToReasonCode(ReportReasonKind reason)
        {
            string reasonCode = ReportReason.Misconduct;

            if (reason == ReportReasonKind.Cheating)
            {
                reasonCode = ReportReason.Cheating;
            }
            else if (reason == ReportReasonKind.OffensiveName)
            {
                reasonCode = ReportReason.OffensiveName;
            }

            return reasonCode;
        }

        private FaultException<ReportFault> BuildReportFault(ReportFailure reason)
        {
            ReportFault fault = new ReportFault();
            fault.Reason = reason;

            _logger.LogInformation(
                "A report was rejected. Reason: {Reason}.",
                reason);

            return new FaultException<ReportFault>(fault, reason.ToString());
        }

        private FaultException<ServiceFault> BuildServiceFault(DataAccessException dataAccessException)
        {
            FaultException<ServiceFault> faultException =
                ServiceFaultBuilder.Build(ServiceFaultCode.DataAccessFailure);

            _logger.LogError(
                dataAccessException,
                "The report could not be saved. CorrelationId: {CorrelationId}.",
                faultException.Detail.CorrelationId);

            return faultException;
        }
    }
}
