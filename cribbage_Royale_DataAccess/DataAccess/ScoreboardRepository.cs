using System.Collections.Generic;
using System.Linq;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public class ScoreboardRepository : IScoreboardRepository
    {
        private const string RankingQueryFailureMessage = "The player ranking could not be queried.";

        public List<player_statistics_view> GetRanking()
        {
            return DatabaseOperation.Run(context => QueryRanking(context), RankingQueryFailureMessage);
        }

        private List<player_statistics_view> QueryRanking(CribbageEntities context)
        {
            return context.player_statistics_view
                .OrderByDescending(record => record.skill_level)
                .ThenByDescending(record => record.wins)
                .ToList();
        }
    }
}