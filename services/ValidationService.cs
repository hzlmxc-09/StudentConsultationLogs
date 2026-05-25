using System;

namespace StudentConsultationLogs.Services
{
    public static class ValidationService
    {
        public static bool IsEmpty(string value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        public static bool IsValidStudentId(string studentId)
        {
            if (string.IsNullOrWhiteSpace(studentId)) return false;
            if (studentId.Length < 3 || studentId.Length > 15) return false;

            foreach (char c in studentId)
            {
                if (!char.IsDigit(c))
                    return false;
            }
            return true;
        }

        public static bool IsValidStudentName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            if (name.Length < 2 || name.Length > 50) return false;

            foreach (char c in name)
            {
                if (!char.IsLetter(c) && !char.IsWhiteSpace(c) && c != '-' && c != '.')
                    return false;
            }
            return true;
        }

        public static bool IsValidCourse(string course)
        {
            if (string.IsNullOrWhiteSpace(course)) return false;
            return course.Length >= 2 && course.Length <= 50;
        }

        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            if (!email.Contains("@") || !email.Contains(".")) return false;
            if (email.Length < 5 || email.Length > 100) return false;
            return true;
        }

        public static bool IsValidConcern(string concern)
        {
            if (string.IsNullOrWhiteSpace(concern)) return false;
            return concern.Length >= 5 && concern.Length <= 500;
        }

        public static bool IsValidId(string id, out int parsedId)
        {
            parsedId = 0;
            if (string.IsNullOrWhiteSpace(id)) return false;

            foreach (char c in id)
            {
                if (!char.IsDigit(c))
                    return false;
            }

            parsedId = int.Parse(id);
            return parsedId > 0;
        }
    }
}