using System.Threading.Tasks;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using Microsoft.Extensions.Logging;

namespace cribbage_Royale_PROYECTO.ServiceAccess
{
    public class PlayerReportClient
    {
        private const string EndpointName = "PlayerReportEndpoint";

        private readonly BusinessServiceInvoker<IPlayerReport, ReportFault, ReportFailure> _invoker;

        public PlayerReportClient(ILogger logger)
        {
            _invoker = new BusinessServiceInvoker<IPlayerReport, ReportFault, ReportFailure>(
                EndpointName,
                fault => fault.Reason,
                logger);
        }

        public Task<ReportResult> ReportPlayerAsync(string sessionToken, PlayerReport report)
        {
            return Task.Run(() => _invoker.Execute(
                sessionToken,
                channel => new ReportResult(ServiceFailureReason.None, null, channel.ReportPlayer(report)),
                BuildFailedResult));
        }

        private ReportResult BuildFailedResult(ServiceFailureReason reason, ReportFailure? failure)
        {
            return new ReportResult(reason, failure, new ReportReceipt());
        }
    }
}
