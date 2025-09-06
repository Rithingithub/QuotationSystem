using System.ComponentModel.DataAnnotations;

namespace QuotationSystem.Models
{
    public class SelectedOptionInput
    {
        public bool IsSelected { get; set; }
        public int CourseOptionId { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "Full Course Price must be positive.")]
        public decimal? FullCoursePrice { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "Half Course Price must be positive.")]
        public decimal? HalfCoursePrice { get; set; }

        // Added student count fields
        [Range(0, int.MaxValue, ErrorMessage = "Full course student count cannot be negative.")]
        public int FullCourseStudentCount { get; set; } = 0;

        [Range(0, int.MaxValue, ErrorMessage = "Half course student count cannot be negative.")]
        public int HalfCourseStudentCount { get; set; } = 0;
    }
}