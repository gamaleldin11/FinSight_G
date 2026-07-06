using Microsoft.EntityFrameworkCore;
namespace BackEnd.Models.ErrorModels
{
    public static class Utilities
    {
        public static void ErrorLogging(DbContext Context, Exception ex, string message, string user = "Nancy")
        {
            try
            {
                Context.Add(new ErrorLog(message, ex, user));
                Context.SaveChanges();
            }
            catch
            {
                FileLogger.LogError(ex, $"{message} and failed to log in database");
            }
        }
    }
}
