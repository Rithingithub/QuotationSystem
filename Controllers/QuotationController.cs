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

        // New method for approved quotations
        public IActionResult Approved()
        {
            var currentUser = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            IQueryable<Quotation> query = _context.Quotations
                .Where(q => q.QuotationStatusId == 2) // Approved status
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType);

            // Role-based filtering
            if (userRole == "Sales")
            {
                query = query.Where(q => q.UserId == currentUser.UserId);
            }
            // Admin can see all approved quotations (no additional filter needed)

            var approvedQuotations = query
                .OrderByDescending(q => q.ReviewedAt ?? q.CreatedAt)
                .ToList();

            ViewBag.UserRole = userRole;
            ViewBag.TotalCount = approvedQuotations.Count;

            return View(approvedQuotations);
        }

        // New method for declined quotations
        public IActionResult Declined()
        {
            var currentUser = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            IQueryable<Quotation> query = _context.Quotations
                .Where(q => q.QuotationStatusId == 3) // Declined status
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType);

            // Role-based filtering
            if (userRole == "Sales")
            {
                query = query.Where(q => q.UserId == currentUser.UserId);
            }
            // Admin can see all declined quotations (no additional filter needed)

            var declinedQuotations = query
                .OrderByDescending(q => q.ReviewedAt ?? q.CreatedAt)
                .ToList();

            ViewBag.UserRole = userRole;
            ViewBag.TotalCount = declinedQuotations.Count;

            return View(declinedQuotations);
        }

        // New method for pending quotations (Sales users can see their pending quotations)
        public IActionResult Pending()
        {
            var currentUser = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            IQueryable<Quotation> query = _context.Quotations
                .Where(q => q.QuotationStatusId == 1) // Pending status
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType);

            // Role-based filtering
            if (userRole == "Sales")
            {
                query = query.Where(q => q.UserId == currentUser.UserId);
            }
            // Admin can see all pending quotations (handled in Review action)

            var pendingQuotations = query
                .OrderByDescending(q => q.CreatedAt)
                .ToList();

            ViewBag.UserRole = userRole;
            ViewBag.TotalCount = pendingQuotations.Count;

            // If admin, redirect to Review page
            if (userRole == "Admin")
            {
                return RedirectToAction("Review");
            }

            return View(pendingQuotations);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            var currentUser = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var quotationQuery = _context.Quotations
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType)
                .Where(q => q.QuotationId == id);

            // Role-based access control
            if (userRole == "Sales")
            {
                quotationQuery = quotationQuery.Where(q => q.UserId == currentUser.UserId);
            }
            // Admin can access any quotation

            var quotation = quotationQuery.FirstOrDefault();

            if (quotation == null)
            {
                TempData["ErrorMessage"] = "Quotation not found or you don't have permission to view it.";
                return RedirectToAction("List");
            }

            ViewBag.UserRole = userRole;
            return View(quotation);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int quotationId, string actionType, string adminNotes)
        {
            var userRole = GetCurrentUserRole();
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Access denied. Admin privileges required.";
                return RedirectToAction("Login", "Account");
            }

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