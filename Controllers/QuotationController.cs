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

        public QuotationController(AppDbContext context) : base(context)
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

            var courses = _context.Courses
                .Include(c => c.CourseOptions)
                    .ThenInclude(o => o.CourseType)
                .ToList();

            var viewModel = new CreateQuotationViewModel
            {
                CourseSelections = courses.Select(c => new CourseSelectionViewModel
                {
                    CourseId = c.CourseId,
                    CourseName = c.CourseName,
                    VehicleType = c.VehicleType,
                    CourseOptions = c.CourseOptions.Select(co => new CourseOptionSelectionViewModel
                    {
                        CourseTypeId = co.CourseTypeId,
                        CourseTypeName = co.CourseType.TypeName,
                        FullCoursePrice = co.FullCoursePrice,
                        HalfCoursePrice = co.HalfCoursePrice,
                        OriginalFullCoursePrice = co.FullCoursePrice,
                        OriginalHalfCoursePrice = co.HalfCoursePrice
                    }).ToList()
                }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateQuotationViewModel model)
        {
            var userId = GetCurrentUser();
            if (userId == null)
                return RedirectToAction("Login", "Account");

            // Validate at least one option is selected
            var selectedOptions = model.CourseSelections
                .SelectMany(cs => cs.CourseOptions.Where(co => co.IsSelected))
                .ToList();

            if (!selectedOptions.Any())
            {
                ModelState.AddModelError("", "At least one course option must be selected.");
            }

            // Validate selected options
            foreach (var option in selectedOptions)
            {
                if (option.FullCoursePrice <= 0 || option.HalfCoursePrice <= 0)
                {
                    ModelState.AddModelError("", $"Prices must be positive for all selected options.");
                }

                // Optional: Validate that at least one student count is provided if you want
                // if ((option.FullCourseStudentCount ?? 0) <= 0 && (option.HalfCourseStudentCount ?? 0) <= 0)
                // {
                //     ModelState.AddModelError("", $"At least one student count must be provided for selected options.");
                // }
            }

            if (!ModelState.IsValid)
            {
                // Reload courses for the view
                var courses = _context.Courses
                    .Include(c => c.CourseOptions)
                        .ThenInclude(o => o.CourseType)
                    .ToList();

                model.CourseSelections = courses.Select(c => new CourseSelectionViewModel
                {
                    CourseId = c.CourseId,
                    CourseName = c.CourseName,
                    VehicleType = c.VehicleType,
                    CourseOptions = c.CourseOptions.Select(co => new CourseOptionSelectionViewModel
                    {
                        CourseTypeId = co.CourseTypeId,
                        CourseTypeName = co.CourseType.TypeName,
                        FullCoursePrice = co.FullCoursePrice,
                        HalfCoursePrice = co.HalfCoursePrice,
                        OriginalFullCoursePrice = co.FullCoursePrice,
                        OriginalHalfCoursePrice = co.HalfCoursePrice
                    }).ToList()
                }).ToList();

                return View(model);
            }

            // Create the quotation
            var quotation = new Quotation
            {
                UserId = userId.UserId,
                CompanyName = model.CompanyName,
                ContactDetails = model.ContactDetails,
                ContactPerson = model.ContactPerson,
                Email = model.Email,
                Notes = model.Notes,
                QuotationStatusId = 1,
                CreatedAt = DateTime.Now
            };

            _context.Quotations.Add(quotation);
            await _context.SaveChangesAsync();

            // Add quotation details
            foreach (var courseSelection in model.CourseSelections)
            {
                foreach (var option in courseSelection.CourseOptions.Where(co => co.IsSelected))
                {
                    var quotationDetail = new QuotationDetail
                    {
                        QuotationId = quotation.QuotationId,
                        CourseId = courseSelection.CourseId,
                        CourseTypeId = option.CourseTypeId,
                        FullCoursePrice = option.FullCoursePrice ?? 0,
                        HalfCoursePrice = option.HalfCoursePrice ?? 0,
                        IsCustomPrice = option.FullCoursePrice != option.OriginalFullCoursePrice ||
                                       option.HalfCoursePrice != option.OriginalHalfCoursePrice,
                        FullCourseStudentCount = option.FullCourseStudentCount,
                        HalfCourseStudentCount = option.HalfCourseStudentCount,
                        CreatedAt = DateTime.Now
                    };

                    _context.QuotationDetails.Add(quotationDetail);
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Quotation created successfully and sent for admin approval.";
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
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType)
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
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType)
                .OrderBy(q => q.CreatedAt)
                .ToList();

            ViewBag.TotalQuotations = _context.Quotations.Count();
            ViewBag.PendingCount = pendingQuotations.Count;
            ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2);
            ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3);

            return View(pendingQuotations);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var userId = GetCurrentUser();
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var quotation = _context.Quotations
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType)
                .FirstOrDefault(q => q.QuotationId == id && q.UserId == userId.UserId);

            if (quotation == null)
            {
                TempData["ErrorMessage"] = "Quotation not found.";
                return RedirectToAction("List");
            }

            return View(quotation);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int quotationId, string actionType, string adminNotes)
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

                quotation.QuotationStatusId = actionType == "Approve" ? 2 : 3;
                quotation.AdminNotes = adminNotes;
                quotation.ReviewedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                string statusText = quotation.QuotationStatusId == 2 ? "approved" : "declined";
                TempData["SuccessMessage"] = $"Quotation has been {statusText} successfully.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "An error occurred while updating the quotation status.";
            }

            return RedirectToAction("Review");
        }
    }
}