using System.ComponentModel.DataAnnotations;

namespace QuotationSystem.Models
{
    public class QuotationStatus
    {
        public int QuotationStatusId { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty; // e.g. "Pending", "Approved", "Declined"

        public ICollection<Quotation> Quotations { get; set; } = new List<Quotation>();
    }
}
