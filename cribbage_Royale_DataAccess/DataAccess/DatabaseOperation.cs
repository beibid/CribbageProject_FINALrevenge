using System;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using CribbageRoyale.Exceptions;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public static class DatabaseOperation
    {
        public static TResult Run<TResult>(Func<CribbageEntities, TResult> operation, string failureMessage)
        {
            TResult result;

            try
            {
                using (CribbageEntities context = new CribbageEntities())
                {
                    EnsureConnectionIsConfigured(context, failureMessage);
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

        public static void Run(Action<CribbageEntities> operation, string failureMessage)
        {
            Run(context => RunWithoutResult(context, operation), failureMessage);
        }

        private static bool RunWithoutResult(CribbageEntities context, Action<CribbageEntities> operation)
        {
            operation(context);

            return true;
        }

        private static void EnsureConnectionIsConfigured(CribbageEntities context, string failureMessage)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(context.Database.Connection.ConnectionString))
                {
                    throw new DataAccessException(failureMessage);
                }
            }
            catch (InvalidOperationException invalidOperationException)
            {
                throw new DataAccessException(failureMessage, invalidOperationException);
            }
            catch (ArgumentException argumentException)
            {
                throw new DataAccessException(failureMessage, argumentException);
            }
        }
    }
}
