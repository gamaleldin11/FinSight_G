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
                Error   : {ex.Message}
                Source  : {ex.Source}
                Stack   : {ex.StackTrace}
                ----------------------------------------

                """;

                File.AppendAllText(LogPath, logEntry);
            }
            catch { }
        }
    }
}
