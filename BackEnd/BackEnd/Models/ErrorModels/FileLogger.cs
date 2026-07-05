namespace BackEnd.Models.ErrorModels
{
    public static class FileLogger
    {
        private static readonly string LogPath = "logs/errors.txt";

        public static void LogError(Exception ex, string message = "")
        {
            try
            {
                Directory.CreateDirectory("logs"); 

                string logEntry = $"""
                ----------------------------------------
                Date    : {DateTime.Now:yyyy-MM-dd HH:mm:ss}
                Message : {message}
                Error   : {Flatten(ex)}
                Source  : {ex.Source}
                Stack   : {ex.StackTrace}
                ----------------------------------------

                """;

                File.AppendAllText(LogPath, logEntry);
            }
            catch { }
        }

        // DbUpdateException and friends put the actionable detail (the SQL error) in
        // InnerException, so walk the whole chain rather than logging only the top message.
        private static string Flatten(Exception ex)
        {
            var sb = new System.Text.StringBuilder();
            for (Exception? current = ex; current != null; current = current.InnerException)
            {
                if (sb.Length > 0) sb.Append(" -> ");
                sb.Append(current.GetType().Name).Append(": ").Append(current.Message);
            }
            return sb.ToString();
        }
    }
}
