using System.ServiceModel;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;

namespace CribbageRoyale.Contracts.ServiceContracts
{
    /// <summary>
    /// Reports about other players. Requires a registered account session, sent in the SessionToken
    /// header.
    /// </summary>
    [ServiceContract]
    public interface IPlayerReport
    {
        /// <summary>
        /// Saves a report about another player. If the caller had already reported that player, no new
        /// report is saved and the folio of the existing one is returned.
        /// </summary>
        /// <param name="report">Reported account, reason and optional comment.</param>
        /// <returns>The folio of the report and whether it already existed.</returns>
        /// <exception cref="FaultException{ReportFault}">The account is not valid or not available, it is
        /// the caller's account, the reason is not valid, or the comment is too long.</exception>
        /// <exception cref="FaultException{SessionFault}">The token is missing, invalid, or belongs to a
        /// guest.</exception>
        /// <exception cref="FaultException{ServiceFault}">The server could not save the report.</exception>
        [OperationContract]
        [FaultContract(typeof(ReportFault))]
        [FaultContract(typeof(SessionFault))]
        [FaultContract(typeof(ServiceFault))]
        ReportReceipt ReportPlayer(PlayerReport report);
    }
}
