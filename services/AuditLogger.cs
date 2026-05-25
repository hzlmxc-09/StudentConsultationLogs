using System;
using System.IO;

namespace StudentConsultationLogs.Services
{
    public class AuditLogger
    {
        private readonly string _logFilePath;

        public AuditLogger()
        {
            string dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            _logFilePath = Path.Combine(dataDir, "audit.log");

            if (!Directory.Exists(dataDir))
                Directory.CreateDirectory(dataDir);
        }

        public void Log(string action, string details)
        {
            try
            {
                string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {action.ToUpper()}: {details}";
                File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not write to audit log - {ex.Message}");
            }
        }

        public void LogAdd(int recordId, string studentName)
        {
            Log("ADD", $"Record ID {recordId} added - Student: {studentName}");
        }

        public void LogUpdate(int recordId, string studentName)
        {
            Log("UPDATE", $"Record ID {recordId} updated - Student: {studentName}");
        }

        public void LogSoftDelete(int recordId, string studentName)
        {
            Log("DELETE", $"Record ID {recordId} soft deleted - Student: {studentName}");
        }

        public void LogHardDelete(int recordId, string studentName)
        {
            Log("HARD_DELETE", $"Record ID {recordId} permanently deleted - Student: {studentName}");
        }

        public void LogRead(string filter)
        {
            Log("READ", $"Viewed records - Filter: {filter}");
        }

        public void LogError(string context, string message)
        {
            Log("ERROR", $"[{context}] {message}");
        }

        public void DisplayLogs()
        {
            if (File.Exists(_logFilePath))
            {
                string logs = File.ReadAllText(_logFilePath);
                Console.WriteLine("\n================================================");
                Console.WriteLine("                 AUDIT LOGS                      ");
                Console.WriteLine("================================================");
                Console.WriteLine("\n" + logs);
            }
            else
            {
                Console.WriteLine("\nNo audit logs found.");
            }
        }
    }
}