using System;
using System.Collections.Generic;
using StudentConsultationLogs.Models;

namespace StudentConsultationLogs.Services
{
    public class ReportGenerator
    {
        private readonly AuditLogger _logger;

        public ReportGenerator(AuditLogger logger)
        {
            _logger = logger;
        }

        public void GenerateReport(List<Consultation> consultations)
        {
            List<Consultation> activeConsultations = new List<Consultation>();
            foreach (Consultation c in consultations)
            {
                if (c.IsActive)
                    activeConsultations.Add(c);
            }

            Console.Clear();
            Console.WriteLine("================================================");
            Console.WriteLine("              CONSULTATION REPORT               ");
            Console.WriteLine("================================================");
            Console.WriteLine($"\nGenerated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine(new string('=', 70));

            Console.WriteLine($"\nSUMMARY STATISTICS");
            Console.WriteLine(new string('-', 40));
            Console.WriteLine($"   Total records in system:     {consultations.Count}");
            Console.WriteLine($"   Active records:              {activeConsultations.Count}");
            Console.WriteLine($"   Soft deleted records:        {consultations.Count - activeConsultations.Count}");

            HashSet<string> uniqueStudents = new HashSet<string>();
            foreach (Consultation c in activeConsultations)
            {
                uniqueStudents.Add(c.StudentId);
            }
            Console.WriteLine($"   Unique students:             {uniqueStudents.Count}");

            if (activeConsultations.Count == 0)
            {
                Console.WriteLine("\n   No active records to display.");
                _logger.Log("REPORT", "Generated empty report");
                return;
            }

            Console.WriteLine($"\nCONSULTATION ANALYSIS (By Priority Category)");
            Console.WriteLine(new string('-', 50));

            Dictionary<string, List<Consultation>> categories = CategorizeByPriority(activeConsultations);

            foreach (KeyValuePair<string, List<Consultation>> category in categories)
            {
                Console.WriteLine($"\n   {category.Key}");
                Console.WriteLine($"   Count: {category.Value.Count} consultation(s)");

                Dictionary<string, int> topIssues = new Dictionary<string, int>();
                foreach (Consultation c in category.Value)
                {
                    string shortConcern = c.Concern.Length > 40 ? c.Concern.Substring(0, 40) : c.Concern;
                    if (topIssues.ContainsKey(shortConcern))
                        topIssues[shortConcern]++;
                    else
                        topIssues[shortConcern] = 1;
                }

                int displayed = 0;
                foreach (KeyValuePair<string, int> issue in topIssues)
                {
                    if (displayed >= 3) break;
                    Console.WriteLine($"      - {issue.Key}... ({issue.Value}x)");
                    displayed++;
                }
            }

            Console.WriteLine($"\nTOP STUDENTS (Most Consultations)");
            Console.WriteLine(new string('-', 50));

            Dictionary<string, int> studentCounts = new Dictionary<string, int>();
            foreach (Consultation c in activeConsultations)
            {
                if (studentCounts.ContainsKey(c.StudentName))
                    studentCounts[c.StudentName]++;
                else
                    studentCounts[c.StudentName] = 1;
            }

            int rank = 1;
            foreach (KeyValuePair<string, int> student in studentCounts)
            {
                if (rank > 5) break;
                Console.WriteLine($"   {rank}. {student.Key}: {student.Value} consultation(s)");
                rank++;
            }

            _logger.Log("REPORT", $"Generated report with {activeConsultations.Count} active records");
        }

        private Dictionary<string, List<Consultation>> CategorizeByPriority(List<Consultation> consultations)
        {
            Dictionary<string, List<Consultation>> categories = new Dictionary<string, List<Consultation>>();

            foreach (Consultation c in consultations)
            {
                string priority = GetPriorityLevel(c.Concern);
                if (!categories.ContainsKey(priority))
                    categories[priority] = new List<Consultation>();
                categories[priority].Add(c);
            }

            return categories;
        }

        private string GetPriorityLevel(string concern)
        {
            string lowerConcern = concern.ToLower();

            if (lowerConcern.Contains("grade") || lowerConcern.Contains("exam") || lowerConcern.Contains("fail") || lowerConcern.Contains("drop"))
                return "HIGH PRIORITY - Academic Crisis";
            if (lowerConcern.Contains("thesis") || lowerConcern.Contains("defense") || lowerConcern.Contains("graduation"))
                return "MEDIUM-HIGH - Critical Deadline";
            if (lowerConcern.Contains("project") || lowerConcern.Contains("assignment") || lowerConcern.Contains("deadline"))
                return "MEDIUM PRIORITY - Project Related";
            if (lowerConcern.Contains("career") || lowerConcern.Contains("job") || lowerConcern.Contains("internship"))
                return "MEDIUM-LOW - Career Guidance";
            if (lowerConcern.Contains("personal") || lowerConcern.Contains("stress") || lowerConcern.Contains("anxiety"))
                return "LOW PRIORITY - Personal Support";

            return "GENERAL INQUIRY";
        }
    }
}