using System.Collections.Generic;

namespace QuotationSystem.Controllers
{
    public class UpdateQuotationPricingRequest
    {
        public int QuotationId { get; set; }
        public List<QuotationDetailChange> Changes { get; set; } = new List<QuotationDetailChange>();
    }

    public class QuotationDetailChange
    {
        public int DetailId { get; set; }
        public Dictionary<string, string> Changes { get; set; } = new Dictionary<string, string>();
    }
}