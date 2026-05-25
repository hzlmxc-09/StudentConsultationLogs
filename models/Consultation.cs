using System;

namespace StudentConsultationLogs.Models
{
    public class Consultation
    {
        public int RecordId { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Concern { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool IsActive { get; set; }
        public string Checksum { get; set; } = string.Empty;
    }
}