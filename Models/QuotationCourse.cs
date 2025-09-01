using System.ComponentModel.DataAnnotations;

namespace QuotationSystem.Models
{
    public class QuotationCourse
    {
        public int QuotationCourseId { get; set; }
        public int QuotationId { get; set; }
        public Quotation Quotation { get; set; }
        public int CourseOptionId { get; set; }
        public CourseOption CourseOption { get; set; }

        // Added student counts
        [Range(0, int.MaxValue, ErrorMessage = "Full course student count cannot be negative.")]
        public int FullCourseStudentCount { get; set; } = 0;

        [Range(0, int.MaxValue, ErrorMessage = "Half course student count cannot be negative.")]
        public int HalfCourseStudentCount { get; set; } = 0;

        // Custom pricing relationship
        public QuotationCoursePrice? QuotationCoursePrice { get; set; }

        // Calculated properties
        public decimal FullCourseTotal => QuotationCoursePrice?.FullCoursePrice * FullCourseStudentCount ?? 0;
        public decimal HalfCourseTotal => QuotationCoursePrice?.HalfCoursePrice * HalfCourseStudentCount ?? 0;
        public decimal CourseTotal => FullCourseTotal + HalfCourseTotal;
        public int TotalStudents => FullCourseStudentCount + HalfCourseStudentCount;
    }
}