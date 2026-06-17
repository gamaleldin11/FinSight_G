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
            message = _message;
            CreatedBy = _createdBy;
            CreatedOn = DateTime.Now;
            Error = ex.Message;
            Source = ex.Source;
            stackTrack = ex.StackTrace;

        }
    }
}
