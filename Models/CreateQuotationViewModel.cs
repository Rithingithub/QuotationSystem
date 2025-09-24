using System.ComponentModel.DataAnnotations;

namespace QuotationSystem.Models
{
    public class CreateQuotationViewModel
    {
        public int? QuotationId { get; set; } // Added for edit functionality
        [Required]
        public string CompanyName { get; set; }
        [Required]
        public string ContactDetails { get; set; } // number
        public string? ContactPerson { get; set; }
        [Required]
        [EmailAddress]
        public string Email { get; set; }
        public string? Notes { get; set; }
        public string? AdminNotes { get; set; } // Added to display decline reasons

        public List<CourseSelectionViewModel> CourseSelections { get; set; } = new List<CourseSelectionViewModel>();
    }

    public class CourseSelectionViewModel
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public string VehicleType { get; set; }
        public List<CourseOptionSelectionViewModel> CourseOptions { get; set; } = new List<CourseOptionSelectionViewModel>();
    }

    public class CourseOptionSelectionViewModel
    {
        public bool IsSelected { get; set; } // Keep this for backward compatibility if needed
        public int CourseTypeId { get; set; }
        public string CourseTypeName { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "Full Course Price must be positive.")]
        public decimal? FullCoursePrice { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "Half Course Price must be positive.")]
        public decimal? HalfCoursePrice { get; set; }

        public bool IsFullCourseSelected { get; set; }
        public bool IsHalfCourseSelected { get; set; }

        // Nullable student counts to align with controller logic
        [Range(0, int.MaxValue, ErrorMessage = "Full course student count cannot be negative.")]
        public int? FullCourseStudentCount { get; set; } = 1; // Nullable, default to 1

        [Range(0, int.MaxValue, ErrorMessage = "Half course student count cannot be negative.")]
        public int? HalfCourseStudentCount { get; set; } = 1; // Already nullable

        // Original prices for comparison
        public decimal OriginalFullCoursePrice { get; set; }
        public decimal OriginalHalfCoursePrice { get; set; }
    }
}