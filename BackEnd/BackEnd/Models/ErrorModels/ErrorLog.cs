using System.ComponentModel.DataAnnotations;

namespace BackEnd.Models.ErrorModels
{
    public class ErrorLog
    {
        public int id { get; set; }
        [MaxLength(255)]
        public string message { get; set; }
        [MaxLength(255)]

        public string CreatedBy { get; set; }
        [MaxLength(600)]

        public string Error { get; set; }
        [MaxLength(255)]

        public string? Source { get; set; }
        [MaxLength(800)]

        public string? stackTrack { get; set; }
        public DateTime CreatedOn { get; set; }

        public ErrorLog()
        {

        }
        public ErrorLog(string _message, Exception ex, string _createdBy)
        {
            message = Truncate(_message, 255);
            CreatedBy = Truncate(_createdBy, 255);
            CreatedOn = DateTime.Now;
            // Flatten the inner-exception chain: DbUpdateException.Message is generic, the real
            // SQL cause lives in InnerException. Truncate to the column widths so persisting the
            // log entry can't itself fail with a "string would be truncated" error.
            Error = Truncate(Flatten(ex), 600);
            Source = Truncate(ex.Source, 255);
            stackTrack = Truncate(ex.StackTrace, 800);
        }

        private static string Flatten(Exception ex)
        {
            var sb = new System.Text.StringBuilder();
            for (Exception? current = ex; current != null; current = current.InnerException)
            {
                if (sb.Length > 0) sb.Append(" -> ");
                sb.Append(current.Message);
            }
            return sb.ToString();
        }

        private static string Truncate(string? value, int max)
            => string.IsNullOrEmpty(value) ? string.Empty : (value.Length <= max ? value : value.Substring(0, max));
    }
}
