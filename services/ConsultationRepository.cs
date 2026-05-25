using System;
using System.Collections.Generic;
using System.IO;
using StudentConsultationLogs.Models;

namespace StudentConsultationLogs.Services
{
    public class ConsultationRepository
    {
        private readonly string _dataDir;
        private readonly string _consultationsFile;
        private readonly string _archiveFile;
        private readonly AuditLogger _logger;

        public ConsultationRepository(AuditLogger logger)
        {
            _logger = logger;
            _dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            _consultationsFile = Path.Combine(_dataDir, "consultations.dat");
            _archiveFile = Path.Combine(_dataDir, "deleted_archive.dat");

            InitializeStorage();
        }

        private void InitializeStorage()
        {
            try
            {
                if (!Directory.Exists(_dataDir))
                {
                    Directory.CreateDirectory(_dataDir);
                    _logger.Log("INIT", "Created Data directory");
                }

                if (!File.Exists(_consultationsFile))
                {
                    File.WriteAllText(_consultationsFile, "");
                    _logger.Log("INIT", "Created consultations.dat file");
                }

                if (!File.Exists(_archiveFile))
                {
                    File.WriteAllText(_archiveFile, "");
                    _logger.Log("INIT", "Created deleted_archive.dat file");
                }
            }
            catch (Exception ex)
            {
                _logger.Log("ERROR", $"Storage initialization failed: {ex.Message}");
                throw;
            }
        }

        public List<Consultation> LoadConsultations()
        {
            List<Consultation> consultations = new List<Consultation>();

            try
            {
                if (!File.Exists(_consultationsFile))
                    return consultations;

                string[] lines = File.ReadAllLines(_consultationsFile);

                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    string[] parts = line.Split('|');
                    if (parts.Length == 11)
                    {
                        Consultation c = new Consultation();
                        c.RecordId = int.Parse(parts[0]);
                        c.StudentId = parts[1];
                        c.StudentName = parts[2];
                        c.Course = parts[3];
                        c.Email = parts[4];
                        c.Concern = parts[5];
                        c.Date = parts[6];
                        c.CreatedAt = DateTime.Parse(parts[7]);
                        c.UpdatedAt = DateTime.Parse(parts[8]);
                        c.IsActive = bool.Parse(parts[9]);
                        c.Checksum = parts[10];
                        consultations.Add(c);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Log("ERROR", $"Error loading consultations: {ex.Message}");
            }

            return consultations;
        }

        public void SaveAllConsultations(List<Consultation> consultations)
        {
            try
            {
                List<string> lines = new List<string>();

                foreach (Consultation c in consultations)
                {
                    string line = $"{c.RecordId}|{c.StudentId}|{c.StudentName}|{c.Course}|{c.Email}|{c.Concern}|{c.Date}|{c.CreatedAt}|{c.UpdatedAt}|{c.IsActive}|{c.Checksum}";
                    lines.Add(line);
                }

                File.WriteAllLines(_consultationsFile, lines);
            }
            catch (Exception ex)
            {
                _logger.Log("ERROR", $"Error saving consultations: {ex.Message}");
                throw;
            }
        }

        public void ArchiveDeletedRecord(Consultation consultation)
        {
            try
            {
                string line = $"{consultation.RecordId}|{consultation.StudentId}|{consultation.StudentName}|{consultation.Course}|{consultation.Email}|{consultation.Concern}|{consultation.Date}|{consultation.CreatedAt}|{consultation.UpdatedAt}|{consultation.IsActive}|{consultation.Checksum}|ARCHIVED:{DateTime.Now}";
                File.AppendAllText(_archiveFile, line + Environment.NewLine);
            }
            catch (Exception ex)
            {
                _logger.Log("ERROR", $"Failed to archive: {ex.Message}");
            }
        }

        public int GetNextRecordId(List<Consultation> consultations)
        {
            if (consultations.Count == 0) return 1;
            int maxId = 0;
            foreach (Consultation c in consultations)
            {
                if (c.RecordId > maxId)
                    maxId = c.RecordId;
            }
            return maxId + 1;
        }
    }
}