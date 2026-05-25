using StudentConsultationLogs.Models;
using StudentConsultationLogs.Services;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace StudentConsultationLogs
{
    class Program
    {
        private static AuditLogger _logger;
        private static ConsultationRepository _repository;
        private static ReportGenerator _reportGenerator;
        private static List<Consultation> _consultations;

        static void Main(string[] args)
        {
            Console.Title = "Student Consultation Log System";

            try
            {
                _logger = new AuditLogger();
                _repository = new ConsultationRepository(_logger);
                _reportGenerator = new ReportGenerator(_logger);
                _consultations = _repository.LoadConsultations();

                CleanupInactiveRecords();
                RenumberRecordIds();
                FixExistingRecordsChecksum();

                _logger.Log("START", "Application started successfully");

                RunMainMenu();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FATAL ERROR: {ex.Message}");
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
            }
        }

        static void CleanupInactiveRecords()
        {
            bool changed = false;
            for (int i = _consultations.Count - 1; i >= 0; i--)
            {
                if (!_consultations[i].IsActive)
                {
                    _consultations.RemoveAt(i);
                    changed = true;
                }
            }
            if (changed)
            {
                _repository.SaveAllConsultations(_consultations);
            }
        }

        static void RenumberRecordIds()
        {
            bool changed = false;
            int newId = 1;

            for (int i = 0; i < _consultations.Count; i++)
            {
                if (_consultations[i].RecordId != newId)
                {
                    _consultations[i].RecordId = newId;
                    changed = true;
                }
                newId++;
            }

            if (changed)
            {
                _repository.SaveAllConsultations(_consultations);
            }
        }

        static void FixExistingRecordsChecksum()
        {
            bool changed = false;
            foreach (Consultation c in _consultations)
            {
                if (string.IsNullOrEmpty(c.Checksum) || c.Checksum.Length != 64)
                {
                    c.Checksum = ComputeChecksum(c);
                    changed = true;
                }
            }
            if (changed)
            {
                _repository.SaveAllConsultations(_consultations);
            }
        }

        static void RunMainMenu()
        {
            bool running = true;

            while (running)
            {
                try
                {
                    Console.Clear();
                    Console.WriteLine("================================================");
                    Console.WriteLine("         STUDENT CONSULTATION LOG SYSTEM         ");
                    Console.WriteLine("================================================");
                    Console.WriteLine("");
                    Console.WriteLine("1. Add New Consultation");
                    Console.WriteLine("2. View Consultations");
                    Console.WriteLine("3. Update Consultation");
                    Console.WriteLine("4. Delete Consultation");
                    Console.WriteLine("5. Generate Report");
                    Console.WriteLine("6. View Audit Logs");
                    Console.WriteLine("7. Exit");
                    Console.WriteLine("");
                    Console.Write("Enter your choice: ");

                    string choice = Console.ReadLine();

                    switch (choice)
                    {
                        case "1":
                            AddRecord();
                            break;
                        case "2":
                            ViewRecords();
                            break;
                        case "3":
                            UpdateRecord();
                            break;
                        case "4":
                            DeleteRecord();
                            break;
                        case "5":
                            GenerateReport();
                            break;
                        case "6":
                            _logger.DisplayLogs();
                            Pause();
                            break;
                        case "7":
                            _logger.Log("EXIT", "Application exited by user");
                            running = false;
                            break;
                        default:
                            DisplayError("Invalid option. Please choose 1-7.");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError("MAIN_MENU", ex.Message);
                    DisplayError($"Unexpected error: {ex.Message}");
                }
            }
        }

        static int GetActiveRecordCount()
        {
            int count = 0;
            foreach (Consultation c in _consultations)
            {
                if (c.IsActive)
                    count++;
            }
            return count;
        }

        static bool IsStudentIdExists(string studentId)
        {
            foreach (Consultation c in _consultations)
            {
                if (c.StudentId == studentId && c.IsActive)
                {
                    return true;
                }
            }
            return false;
        }

        static void AddRecord()
        {
            try
            {
                Console.Clear();
                Console.WriteLine("================================================");
                Console.WriteLine("              ADD NEW CONSULTATION               ");
                Console.WriteLine("================================================");

                Consultation consultation = new Consultation();

                int activeCount = GetActiveRecordCount();
                if (activeCount == 0)
                {
                    consultation.RecordId = 1;
                }
                else
                {
                    int maxId = 0;
                    foreach (Consultation c in _consultations)
                    {
                        if (c.RecordId > maxId && c.IsActive)
                            maxId = c.RecordId;
                    }
                    consultation.RecordId = maxId + 1;
                }

                consultation.CreatedAt = DateTime.Now;
                consultation.UpdatedAt = DateTime.Now;
                consultation.IsActive = true;

                Console.WriteLine("");
                Console.WriteLine($"New Record ID: {consultation.RecordId}");
                Console.WriteLine("");

                Console.Write("Enter Student ID: ");
                string studentId = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(studentId))
                {
                    DisplayError("Student ID is required.");
                    return;
                }
                if (!ValidationService.IsValidStudentId(studentId))
                {
                    DisplayError("Invalid Student ID. Must be 3-15 digits only.");
                    return;
                }
                if (IsStudentIdExists(studentId))
                {
                    DisplayError("Student ID already exists. Please enter a different Student ID.");
                    return;
                }
                consultation.StudentId = studentId;

                Console.Write("Enter Student Complete Name: ");
                string studentName = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(studentName))
                {
                    DisplayError("Student Name is required.");
                    return;
                }
                if (!ValidationService.IsValidStudentName(studentName))
                {
                    DisplayError("Invalid Student Name. Must be 2-50 characters (letters, spaces, hyphens, periods only).");
                    return;
                }
                consultation.StudentName = studentName;

                Console.Write("Enter Course/Program: ");
                string course = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(course))
                {
                    DisplayError("Course/Program is required.");
                    return;
                }
                if (!ValidationService.IsValidCourse(course))
                {
                    DisplayError("Invalid Course/Program. Must be 2-50 characters.");
                    return;
                }
                consultation.Course = course;

                Console.Write("Enter Email Address: ");
                string email = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(email))
                {
                    DisplayError("Email Address is required.");
                    return;
                }
                if (!ValidationService.IsValidEmail(email))
                {
                    DisplayError("Invalid Email Address. Must contain @ and .");
                    return;
                }
                consultation.Email = email;

                Console.Write("Enter Your Concern: ");
                string concern = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(concern))
                {
                    DisplayError("Concern is required.");
                    return;
                }
                if (!ValidationService.IsValidConcern(concern))
                {
                    DisplayError("Invalid Concern. Must be 5-500 characters.");
                    return;
                }
                consultation.Concern = concern;

                consultation.Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                consultation.Checksum = ComputeChecksum(consultation);

                _consultations.Add(consultation);
                _repository.SaveAllConsultations(_consultations);

                _logger.LogAdd(consultation.RecordId, consultation.StudentName);

                Console.WriteLine("");
                Console.WriteLine("SUCCESS: Consultation added successfully!");
                Console.WriteLine($"   Record ID: {consultation.RecordId}");
                Console.WriteLine($"   Student ID: {consultation.StudentId}");
                Console.WriteLine($"   Student: {consultation.StudentName}");
                Console.WriteLine($"   Course: {consultation.Course}");
                Console.WriteLine($"   Email: {consultation.Email}");
                Console.WriteLine($"   Date: {consultation.Date}");
            }
            catch (Exception ex)
            {
                _logger.LogError("ADD_RECORD", ex.Message);
                DisplayError($"Failed to add record: {ex.Message}");
            }

            Pause();
        }

        static void ViewRecords()
        {
            try
            {
                Console.Clear();
                Console.WriteLine("================================================");
                Console.WriteLine("              VIEW CONSULTATIONS                ");
                Console.WriteLine("================================================");

                List<Consultation> activeRecords = new List<Consultation>();
                foreach (Consultation c in _consultations)
                {
                    if (c.IsActive)
                        activeRecords.Add(c);
                }

                if (activeRecords.Count == 0)
                {
                    Console.WriteLine("");
                    Console.WriteLine("╔════════════════════════════════════════╗");
                    Console.WriteLine("║          NO RECORDS FOUND              ║");
                    Console.WriteLine("║    There are no consultations to view  ║");
                    Console.WriteLine("╚════════════════════════════════════════╝");
                    _logger.LogRead("none - empty database");
                    Pause();
                    return;
                }

                Console.WriteLine("");
                Console.WriteLine("Search Options:");
                Console.WriteLine("1. Show all active records");
                Console.WriteLine("2. Search by Record ID");
                Console.WriteLine("3. Search by Student ID");
                Console.WriteLine("4. Search by Student Name");
                Console.Write("Choose filter (1-4): ");

                string filter = Console.ReadLine();
                List<Consultation> filtered = new List<Consultation>();
                foreach (Consultation c in activeRecords)
                {
                    filtered.Add(c);
                }
                string filterDescription = "all active records";

                switch (filter)
                {
                    case "2":
                        Console.Write("Enter Record ID: ");
                        string idInput = Console.ReadLine();
                        if (ValidationService.IsValidId(idInput, out int recordId))
                        {
                            filtered.Clear();
                            foreach (Consultation c in activeRecords)
                            {
                                if (c.RecordId == recordId)
                                    filtered.Add(c);
                            }
                            filterDescription = $"Record ID: {recordId}";
                        }
                        else
                        {
                            DisplayError("Invalid Record ID.");
                            return;
                        }
                        break;
                    case "3":
                        Console.Write("Enter Student ID: ");
                        string studentId = Console.ReadLine();
                        if (!string.IsNullOrWhiteSpace(studentId))
                        {
                            filtered.Clear();
                            foreach (Consultation c in activeRecords)
                            {
                                if (c.StudentId.ToLower().Contains(studentId.ToLower()))
                                    filtered.Add(c);
                            }
                            filterDescription = $"Student ID: {studentId}";
                        }
                        break;
                    case "4":
                        Console.Write("Enter Student Name: ");
                        string studentName = Console.ReadLine();
                        if (!string.IsNullOrWhiteSpace(studentName))
                        {
                            filtered.Clear();
                            foreach (Consultation c in activeRecords)
                            {
                                if (c.StudentName.ToLower().Contains(studentName.ToLower()))
                                    filtered.Add(c);
                            }
                            filterDescription = $"Student Name: {studentName}";
                        }
                        break;
                }

                _logger.LogRead(filterDescription);

                if (filtered.Count == 0)
                {
                    Console.WriteLine("");
                    Console.WriteLine("╔════════════════════════════════════════╗");
                    Console.WriteLine("║          NO MATCHING RECORDS           ║");
                    Console.WriteLine("║    No records match your search       ║");
                    Console.WriteLine("╚════════════════════════════════════════╝");
                    Pause();
                    return;
                }

                Console.WriteLine("");
                Console.WriteLine($"Found {filtered.Count} record(s):");
                Console.WriteLine(new string('=', 100));

                foreach (Consultation item in filtered)
                {
                    Console.WriteLine($"\nRECORD ID: {item.RecordId}");
                    Console.WriteLine($"Student ID: {item.StudentId}");
                    Console.WriteLine($"Student Name: {item.StudentName}");
                    Console.WriteLine($"Course: {item.Course}");
                    Console.WriteLine($"Email: {item.Email}");
                    Console.WriteLine($"Date: {item.CreatedAt:yyyy-MM-dd HH:mm:ss}");
                    Console.WriteLine($"Status: {(item.IsActive ? "Active" : "Deleted")}");
                    Console.WriteLine($"Concern: {item.Concern}");
                    Console.WriteLine(new string('-', 100));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("VIEW_RECORDS", ex.Message);
                DisplayError($"Error viewing records: {ex.Message}");
            }

            Pause();
        }

        static void UpdateRecord()
        {
            try
            {
                Console.Clear();
                Console.WriteLine("================================================");
                Console.WriteLine("              UPDATE CONSULTATION               ");
                Console.WriteLine("================================================");

                int activeCount = GetActiveRecordCount();
                if (activeCount == 0)
                {
                    Console.WriteLine("");
                    Console.WriteLine("╔════════════════════════════════════════╗");
                    Console.WriteLine("║          NO RECORDS TO UPDATE          ║");
                    Console.WriteLine("║    There are no consultations to update ║");
                    Console.WriteLine("╚════════════════════════════════════════╝");
                    _logger.LogRead("no records to update");
                    Pause();
                    return;
                }

                Console.Write("Enter Record ID to update: ");
                string idInput = Console.ReadLine();
                if (!ValidationService.IsValidId(idInput, out int recordId))
                {
                    DisplayError("Invalid Record ID. Please enter a positive number.");
                    return;
                }

                Consultation consultation = null;
                foreach (Consultation c in _consultations)
                {
                    if (c.RecordId == recordId && c.IsActive)
                    {
                        consultation = c;
                        break;
                    }
                }

                if (consultation == null)
                {
                    DisplayError($"Record with ID {recordId} not found.");
                    return;
                }

                Console.WriteLine("");
                Console.WriteLine($"Current Record (ID: {recordId})");
                Console.WriteLine(new string('-', 50));
                Console.WriteLine($"   Student ID:   {consultation.StudentId}");
                Console.WriteLine($"   Student Name: {consultation.StudentName}");
                Console.WriteLine($"   Course:       {consultation.Course}");
                Console.WriteLine($"   Email:        {consultation.Email}");
                Console.WriteLine($"   Concern:      {consultation.Concern}");
                Console.WriteLine($"   Created:      {consultation.CreatedAt:yyyy-MM-dd HH:mm:ss}");
                Console.WriteLine($"   Last Update:  {consultation.UpdatedAt:yyyy-MM-dd HH:mm:ss}");
                Console.WriteLine(new string('-', 50));

                Console.WriteLine("");
                Console.WriteLine("Leave empty to keep current value");
                Console.WriteLine("");

                Console.Write("New Student Name: ");
                string newName = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(newName))
                {
                    if (ValidationService.IsValidStudentName(newName))
                        consultation.StudentName = newName;
                    else
                        Console.WriteLine("   Invalid name format, keeping current value.");
                }

                Console.Write("New Course/Program: ");
                string newCourse = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(newCourse))
                {
                    if (ValidationService.IsValidCourse(newCourse))
                        consultation.Course = newCourse;
                    else
                        Console.WriteLine("   Invalid course format, keeping current value.");
                }

                Console.Write("New Email Address: ");
                string newEmail = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(newEmail))
                {
                    if (ValidationService.IsValidEmail(newEmail))
                        consultation.Email = newEmail;
                    else
                        Console.WriteLine("   Invalid email format, keeping current value.");
                }

                Console.Write("New Concern: ");
                string newConcern = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(newConcern))
                {
                    if (ValidationService.IsValidConcern(newConcern))
                        consultation.Concern = newConcern;
                    else
                        Console.WriteLine("   Invalid concern length, keeping current value.");
                }

                consultation.UpdatedAt = DateTime.Now;
                consultation.Checksum = ComputeChecksum(consultation);

                _repository.SaveAllConsultations(_consultations);
                _logger.LogUpdate(consultation.RecordId, consultation.StudentName);

                Console.WriteLine("");
                Console.WriteLine("SUCCESS: Consultation updated successfully!");
                Console.WriteLine($"   Updated at: {consultation.UpdatedAt:yyyy-MM-dd HH:mm:ss}");
            }
            catch (Exception ex)
            {
                _logger.LogError("UPDATE_RECORD", ex.Message);
                DisplayError($"Error updating record: {ex.Message}");
            }

            Pause();
        }

        static void DeleteRecord()
        {
            try
            {
                Console.Clear();
                Console.WriteLine("================================================");
                Console.WriteLine("                 DELETE CONSULTATION            ");
                Console.WriteLine("================================================");

                int activeCount = GetActiveRecordCount();
                if (activeCount == 0)
                {
                    Console.WriteLine("");
                    Console.WriteLine("╔════════════════════════════════════════╗");
                    Console.WriteLine("║          NO RECORDS TO DELETE          ║");
                    Console.WriteLine("║    There are no consultations to delete ║");
                    Console.WriteLine("╚════════════════════════════════════════╝");
                    _logger.LogRead("no records to delete");
                    Pause();
                    return;
                }

                Console.WriteLine("");
                Console.WriteLine("WARNING: This will PERMANENTLY remove the record!");
                Console.WriteLine("");

                Console.Write("Enter Record ID to delete: ");
                string idInput = Console.ReadLine();
                if (!ValidationService.IsValidId(idInput, out int recordId))
                {
                    DisplayError("Invalid Record ID.");
                    return;
                }

                Consultation consultation = null;
                foreach (Consultation c in _consultations)
                {
                    if (c.RecordId == recordId && c.IsActive)
                    {
                        consultation = c;
                        break;
                    }
                }

                if (consultation == null)
                {
                    DisplayError($"Record with ID {recordId} not found.");
                    return;
                }

                Console.WriteLine("");
                Console.WriteLine($"Record to delete:");
                Console.WriteLine($"   Student: {consultation.StudentName} ({consultation.StudentId})");
                Console.WriteLine($"   Course: {consultation.Course}");
                Console.WriteLine($"   Email: {consultation.Email}");
                Console.WriteLine($"   Created: {consultation.CreatedAt:yyyy-MM-dd}");
                Console.WriteLine("");
                Console.Write("Are you sure? (y/n): ");

                string confirm = Console.ReadLine();
                if (confirm != null && confirm.ToLower() == "y")
                {
                    _repository.ArchiveDeletedRecord(consultation);
                    _consultations.Remove(consultation);

                    RenumberRecordIds();

                    _repository.SaveAllConsultations(_consultations);
                    _logger.LogHardDelete(consultation.RecordId, consultation.StudentName);

                    Console.WriteLine("");
                    Console.WriteLine("SUCCESS: Record permanently deleted and IDs renumbered.");
                }
                else
                {
                    Console.WriteLine("");
                    Console.WriteLine("Delete cancelled.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("DELETE_RECORD", ex.Message);
                DisplayError($"Error during delete: {ex.Message}");
            }

            Pause();
        }

        static void GenerateReport()
        {
            int activeCount = GetActiveRecordCount();
            if (activeCount == 0)
            {
                Console.Clear();
                Console.WriteLine("================================================");
                Console.WriteLine("              CONSULTATION REPORT               ");
                Console.WriteLine("================================================");
                Console.WriteLine("");
                Console.WriteLine("╔════════════════════════════════════════╗");
                Console.WriteLine("║          NO RECORDS TO REPORT         ║");
                Console.WriteLine("║    There are no consultations to report ║");
                Console.WriteLine("╚════════════════════════════════════════╝");
                _logger.Log("REPORT", "No records to generate report");
                Pause();
                return;
            }

            _reportGenerator.GenerateReport(_consultations);
            Pause();
        }

        static string ComputeChecksum(Consultation consultation)
        {
            string data = $"{consultation.RecordId}|{consultation.StudentId}|{consultation.StudentName}|{consultation.Course}|{consultation.Email}|{consultation.Concern}|{consultation.Date}|{consultation.CreatedAt:O}|{consultation.UpdatedAt:O}|{consultation.IsActive}";
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
                return BitConverter.ToString(bytes).Replace("-", "");
            }
        }

        static void DisplayError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("");
            Console.WriteLine($"ERROR: {message}");
            Console.ResetColor();
            Pause();
        }

        static void Pause()
        {
            Console.WriteLine("");
            Console.WriteLine("Press any key to continue...");
            Console.ReadKey();
        }
    }
}