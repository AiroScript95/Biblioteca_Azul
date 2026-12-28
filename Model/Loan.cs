using System;

namespace biblioteca.Model
{
    public enum LoanResult
    {
        Ok,
        BookUnavailable,
        MemberInactive
    }

    public class Loan
    {
        public int ID {
            get; set;
        }
        public int BookID {
            get; set;
        }
        public string BookTitle { get; set; } = string.Empty;
        public int MemberID {
            get; set;
        }
        public string MemberName { get; set; } = string.Empty;
        public DateTime LoanedAt {
            get; set;
        }
        public DateTime DueAt {
            get; set;
        }
        public DateTime? ReturnedAt {
            get; set;
        }

        public bool IsReturned => ReturnedAt != null;
        public bool IsOverdue => ReturnedAt == null && DueAt < DateTime.Now;
        public string StatusText => IsReturned ? "Devolvido" : IsOverdue ? "Em atraso" : "Emprestado";
    }
}