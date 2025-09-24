public class UpdateQuotationPricingRequest
{
    public int QuotationId { get; set; }
    public List<QuotationChangeRequest> Changes { get; set; } = new List<QuotationChangeRequest>();
}

public class QuotationChangeRequest
{
    public int DetailId { get; set; }
    public Dictionary<string, string> Changes { get; set; } = new Dictionary<string, string>();
}