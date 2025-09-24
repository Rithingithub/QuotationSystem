namespace QuotationSystem.Models
{
    public class QuotationDetail
    {
        public int QuotationDetailId { get; set; }
        public int QuotationId { get; set; }
        public Quotation Quotation { get; set; }

        public int CourseId { get; set; }
        public Course Course { get; set; }

        public int CourseTypeId { get; set; }
        public CourseType CourseType { get; set; }

        // Pricing information
        public decimal? FullCoursePrice { get; set; }
        public decimal? HalfCoursePrice { get; set; }
        public bool IsCustomPrice { get; set; }

        // Student counts (nullable as requested)
        public int? FullCourseStudentCount { get; set; }
        public int? HalfCourseStudentCount { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        // Calculated properties
        public decimal FullCourseTotal => (FullCoursePrice ?? 0) * (FullCourseStudentCount ?? 0);
        public decimal HalfCourseTotal => (HalfCoursePrice ?? 0) * (HalfCourseStudentCount ?? 0);
        public decimal TotalCost =>
            (FullCoursePrice ?? 0) * (FullCourseStudentCount ?? 0) +
            (HalfCoursePrice ?? 0) * (HalfCourseStudentCount ?? 0);
        public int TotalStudentsForThisDetail => (FullCourseStudentCount ?? 0) + (HalfCourseStudentCount ?? 0);
    }
}