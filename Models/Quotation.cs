using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuotationSystem.Models
{
    public class Quotation
    {
        public int QuotationId { get; set; }
        [Required]
        public int UserId { get; set; }
        [Required]
        public string CompanyName { get; set; }
        [Required]
        public string ContactDetails { get; set; } // number
        public string? ContactPerson { get; set; }
        [Required]
        [EmailAddress]
        public string Email { get; set; }
        [Required]
        [ForeignKey("Status")]
        public int QuotationStatusId { get; set; } = 1; // default to "Pending"

        public string? Notes { get; set; }
        public string? AdminNotes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? ReviewedAt { get; set; }

        // Navigation properties
        public User? User { get; set; }
        public QuotationStatus? Status { get; set; }
        public List<QuotationDetail> QuotationDetails { get; set; } = new List<QuotationDetail>();
        public List<Enquiry> Enquiries { get; set; } = new List<Enquiry>();

        // Calculated properties
        public decimal TotalAmount => QuotationDetails.Sum(qd => qd.TotalCost);
        public int TotalStudents => QuotationDetails.Sum(qd => (qd.FullCourseStudentCount ?? 0) + (qd.HalfCourseStudentCount ?? 0));
    }
}