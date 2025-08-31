using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuotationSystem;
using QuotationSystem.Models;

namespace QuotationSystem.Controllers
{
    public class QuotationController : BaseController
    {
        private readonly AppDbContext _context;

        public QuotationController(AppDbContext context): base(context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Create()
        {
            var userId = GetCurrentUser();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.Courses = _context.Courses
                .Include(c => c.CourseOptions)
                    .ThenInclude(o => o.CourseType)
                .ToList();
            return View(new Quotation());
        }

        [HttpPost]
        public async Task<IActionResult> Create(Quotation quotation, List<SelectedOptionInput> selectedOptions)
        {
            var userId = GetCurrentUser();
            if (userId == null)
                return RedirectToAction("Login", "Account");

            if (selectedOptions != null)
            {
                for (int i = 0; i < selectedOptions.Count; i++)
                {
                    if (!selectedOptions[i].IsSelected)
                    {
                        ModelState.Remove($"selectedOptions[{i}].FullCoursePrice");
                        ModelState.Remove($"selectedOptions[{i}].HalfCoursePrice");
                    }
                }
            }

            if (selectedOptions == null || !selectedOptions.Any(o => o.IsSelected))
            {
                ModelState.AddModelError("", "At least one course option must be selected.");
            }

            if (selectedOptions != null)
            {
                foreach (var option in selectedOptions.Where(o => o.IsSelected))
                {
                    if (!option.FullCoursePrice.HasValue || option.FullCoursePrice <= 0 ||
                        !option.HalfCoursePrice.HasValue || option.HalfCoursePrice <= 0)
                    {
                        ModelState.AddModelError("", $"Full and Half Course Prices must be positive for option {option.CourseOptionId}.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                ViewBag.ModelErrors = errors;
                ViewBag.Courses = _context.Courses
                    .Include(c => c.CourseOptions)
                        .ThenInclude(o => o.CourseType)
                    .ToList();
                return View(quotation);
            }

            quotation.UserId = userId.UserId;
            quotation.QuotationStatusId = 1; // Pending
            quotation.QuotationCourses = new List<QuotationCourse>();
            quotation.Enquiries = new List<Enquiry>();
            _context.Quotations.Add(quotation);
            await _context.SaveChangesAsync();

            foreach (var option in selectedOptions.Where(o => o.IsSelected))
            {
                var courseOption = _context.CourseOptions
                    .FirstOrDefault(co => co.CourseOptionId == option.CourseOptionId);

                if (courseOption != null)
                {
                    var quotationCourse = new QuotationCourse
                    {
                        QuotationId = quotation.QuotationId,
                        CourseOptionId = option.CourseOptionId
                    };
                    _context.QuotationCourses.Add(quotationCourse);
                    await _context.SaveChangesAsync();

                    bool isCustomPrice = option.FullCoursePrice.Value != courseOption.FullCoursePrice ||
                                       option.HalfCoursePrice.Value != courseOption.HalfCoursePrice;

                    var quotationCoursePrice = new QuotationCoursePrice
                    {
                        QuotationCourseId = quotationCourse.QuotationCourseId,
                        FullCoursePrice = option.FullCoursePrice.Value,
                        HalfCoursePrice = option.HalfCoursePrice.Value,
                        IsCustomPrice = isCustomPrice
                    };
                    _context.QuotationCoursePrices.Add(quotationCoursePrice);
                }
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("List");
        }

        public IActionResult List()
        {
            var userId = GetCurrentUser();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var quotations = _context.Quotations
                .Where(q => q.UserId == userId.UserId)
                 .Include(q => q.Status) // <-- include the status!
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.CourseOption)
                        .ThenInclude(co => co.Course)
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.CourseOption)
                        .ThenInclude(co => co.CourseType)
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.QuotationCoursePrice)
                .OrderByDescending(q => q.CreatedAt)
                .ToList();

            return View(quotations);
        }

        public IActionResult Review()
        {
            var userRole = GetCurrentUserRole();
            if (userRole != "Admin") return RedirectToAction("Login", "Account");

            var pendingQuotations = _context.Quotations
                .Where(q => q.QuotationStatusId == 1)
                .Include(q => q.User)
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.CourseOption)
                        .ThenInclude(co => co.Course)
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.CourseOption)
                        .ThenInclude(co => co.CourseType)
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.QuotationCoursePrice)
                .OrderBy(q => q.CreatedAt)
                .ToList();

            ViewBag.TotalQuotations = _context.Quotations.Count();
            ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2);
            ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3);

            return View(pendingQuotations);
        }

        [HttpGet]
        public IActionResult Approved(string searchTerm)
        {
            var userRole = GetCurrentUserRole();
            if (userRole != "Admin") return RedirectToAction("Login", "Account");

            var approvedQuotations = _context.Quotations
                .Where(q => q.QuotationStatusId == 2)
                .Include(q => q.User)
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.CourseOption)
                        .ThenInclude(co => co.Course)
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.CourseOption)
                        .ThenInclude(co => co.CourseType)
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.QuotationCoursePrice)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                approvedQuotations = approvedQuotations.Where(q =>
                    q.CompanyName.Contains(searchTerm) ||
                    q.Email.Contains(searchTerm) ||
                    q.ContactDetails.Contains(searchTerm)
                );
            }

            return View(approvedQuotations.OrderByDescending(q => q.CreatedAt).ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken] // Add this for security
        public async Task<IActionResult> UpdateStatus(int quotationId, string actionType)
        {
            try
            {
                var quotation = await _context.Quotations.FindAsync(quotationId);

                if (quotation == null)
                {
                    TempData["ErrorMessage"] = "Quotation not found.";
                    return RedirectToAction("Review");
                }

                if (quotation.QuotationStatusId != 1)
                {
                    TempData["ErrorMessage"] = "This quotation has already been processed.";
                    return RedirectToAction("Review");
                }

                // Update status
                quotation.QuotationStatusId = actionType == "Approve" ? 2 : 3;

                await _context.SaveChangesAsync();

                // Add success message
                TempData["SuccessMessage"] = $"Quotation has been {quotation.QuotationStatusId} successfully.";
            }
            catch (Exception ex)
            {
                // Log the error (you should implement proper logging)
                TempData["ErrorMessage"] = "An error occurred while updating the quotation status.";
            }

            return RedirectToAction("Review");
        }
    }
}