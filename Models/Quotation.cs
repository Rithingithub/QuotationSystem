using System.ComponentModel.DataAnnotations;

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
        public string ContactDetails { get; set; }
        [Required]
        [EmailAddress]
        public string Email { get; set; }
        [Required]
        public int QuotationStatusId { get; set; } = 1; // default to "Pending"
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public User? User { get; set; }
        public QuotationStatus? Status { get; set; }
        public List<QuotationCourse> QuotationCourses { get; set; } = new List<QuotationCourse>();
        public List<Enquiry> Enquiries { get; set; } = new List<Enquiry>();
    }
}