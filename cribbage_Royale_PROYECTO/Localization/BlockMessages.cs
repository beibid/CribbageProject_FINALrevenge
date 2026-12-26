using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;

namespace cribbage_Royale_PROYECTO.Localization
{
    public static class BlockMessages
    {
        public static string Resolve(BlockResult result)
        {
            string message = ServiceFailureMessages.Resolve(result.Reason);

            if (result.Reason == ServiceFailureReason.RequestRejected)
            {
                message = Lang.Block_PlayerUnavailableMessage;
            }

            return message;
        }
    }
}
