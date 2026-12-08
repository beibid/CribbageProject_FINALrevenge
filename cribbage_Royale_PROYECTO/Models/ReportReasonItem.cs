using CribbageRoyale.Contracts.DataContracts;

namespace cribbage_Royale_PROYECTO.Models
{
    public class ReportReasonItem
    {
        public string DisplayText { get; set; }

        public ReportReasonKind Reason { get; set; }
    }
}
