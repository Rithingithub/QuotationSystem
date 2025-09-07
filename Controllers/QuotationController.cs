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
                        OriginalHalfCoursePrice = co.HalfCoursePrice,
                        FullCourseStudentCount = 1,
                        HalfCourseStudentCount = 0,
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

            var selectedOptions = model.CourseSelections
                .SelectMany(cs => cs.CourseOptions.Where(co => co.IsSelected))
                .ToList();

            if (!selectedOptions.Any())
            {
                ModelState.AddModelError("", "At least one course option must be selected.");
            }

            foreach (var option in selectedOptions)
            {
                if (option.FullCoursePrice <= 0 || option.HalfCoursePrice <= 0)
                {
                    ModelState.AddModelError("", $"Prices must be positive for all selected options.");
                }
            }

            if (!ModelState.IsValid)
            {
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

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var currentUser = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var quotation = _context.Quotations
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType)
                .FirstOrDefault(q => q.QuotationId == id && (q.QuotationStatusId == 1 || q.QuotationStatusId == 3));

            if (quotation == null)
            {
                TempData["ErrorMessage"] = "Quotation not found or not editable.";
                return RedirectToAction("List");
            }

            if (userRole == "Sales" && quotation.UserId != currentUser.UserId)
            {
                TempData["ErrorMessage"] = "You don't have permission to edit this quotation.";
                return RedirectToAction("List");
            }

            var courses = _context.Courses
                .Include(c => c.CourseOptions)
                    .ThenInclude(o => o.CourseType)
                .ToList();

            var viewModel = new CreateQuotationViewModel
            {
                QuotationId = quotation.QuotationId,
                CompanyName = quotation.CompanyName,
                ContactDetails = quotation.ContactDetails,
                ContactPerson = quotation.ContactPerson,
                Email = quotation.Email,
                Notes = quotation.Notes,
                AdminNotes = quotation.AdminNotes,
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
                        OriginalHalfCoursePrice = co.HalfCoursePrice,
                        IsSelected = quotation.QuotationDetails.Any(qd => qd.CourseId == c.CourseId && qd.CourseTypeId == co.CourseTypeId),
                        FullCourseStudentCount = quotation.QuotationDetails
                            .FirstOrDefault(qd => qd.CourseId == c.CourseId && qd.CourseTypeId == co.CourseTypeId)?.FullCourseStudentCount ?? 1,
                        HalfCourseStudentCount = quotation.QuotationDetails
                            .FirstOrDefault(qd => qd.CourseId == c.CourseId && qd.CourseTypeId == co.CourseTypeId)?.HalfCourseStudentCount ?? 0
                    }).ToList()
                }).ToList()
            };

            return View("Edit", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CreateQuotationViewModel model)
        {
            var userId = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var quotation = await _context.Quotations
                .Include(q => q.QuotationDetails)
                .FirstOrDefaultAsync(q => q.QuotationId == model.QuotationId && (q.QuotationStatusId == 1 || q.QuotationStatusId == 3));

            if (quotation == null)
            {
                TempData["ErrorMessage"] = "Quotation not found or not editable.";
                return RedirectToAction("List");
            }

            if (userRole == "Sales" && quotation.UserId != userId.UserId)
            {
                TempData["ErrorMessage"] = "You don't have permission to edit this quotation.";
                return RedirectToAction("List");
            }

            var selectedOptions = model.CourseSelections
                .SelectMany(cs => cs.CourseOptions.Where(co => co.IsSelected))
                .ToList();

            if (!selectedOptions.Any())
            {
                ModelState.AddModelError("", "At least one course option must be selected.");
            }

            foreach (var option in selectedOptions)
            {
                if (option.FullCoursePrice <= 0 || option.HalfCoursePrice <= 0)
                {
                    ModelState.AddModelError("", $"Prices must be positive for all selected options.");
                }
            }

            if (!ModelState.IsValid)
            {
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

            quotation.CompanyName = model.CompanyName;
            quotation.ContactDetails = model.ContactDetails;
            quotation.ContactPerson = model.ContactPerson;
            quotation.Email = model.Email;
            quotation.Notes = model.Notes;
            quotation.QuotationStatusId = 1;
            quotation.ReviewedAt = null;
            quotation.AdminNotes = null;

            _context.QuotationDetails.RemoveRange(quotation.QuotationDetails);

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
            TempData["SuccessMessage"] = "Quotation updated successfully and sent for admin approval.";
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

        public IActionResult Reviews()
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
                .OrderByDescending(q => q.CreatedAt)
                .ToList();

            ViewBag.TotalQuotations = _context.Quotations.Count();
            ViewBag.PendingCount = pendingQuotations.Count;
            ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2);
            ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3);

            return View(pendingQuotations);
        }

        // Add this method to your existing QuotationController class

        [HttpGet]
        public IActionResult Review(int id)
        {
            var userRole = GetCurrentUserRole();
            if (userRole != "Admin")
            {
                TempData["ErrorMessage"] = "Access denied. Admin privileges required.";
                return RedirectToAction("Login", "Account");
            }

            var quotation = _context.Quotations
                .Where(q => q.QuotationId == id && q.QuotationStatusId == 1) // Only pending quotations
                .Include(q => q.User)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType)
                .FirstOrDefault();

            if (quotation == null)
            {
                TempData["ErrorMessage"] = "Quotation not found or not pending for review.";
                return RedirectToAction("Reviews");
            }

            // Set ViewBag data for the widget
            ViewBag.UserRole = userRole;
            ViewBag.TotalQuotations = _context.Quotations.Count();
            ViewBag.PendingCount = _context.Quotations.Count(q => q.QuotationStatusId == 1);
            ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2);
            ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3);

            // Pass single quotation as a list to maintain compatibility with the existing view structure
            return View("ReviewSingle", new List<Quotation> { quotation });
        }

        public IActionResult Approved()
        {
            var currentUser = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            IQueryable<Quotation> query = _context.Quotations
                .Where(q => q.QuotationStatusId == 2)
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType);

            if (userRole == "Sales")
            {
                query = query.Where(q => q.UserId == currentUser.UserId);
            }

            var approvedQuotations = query
                .OrderByDescending(q => q.ReviewedAt ?? q.CreatedAt)
                .ToList();

            ViewBag.UserRole = userRole;
            ViewBag.TotalQuotations = _context.Quotations.Count(q => userRole == "Sales" ? q.UserId == currentUser.UserId : true);
            ViewBag.PendingCount = _context.Quotations.Count(q => q.QuotationStatusId == 1 && (userRole == "Sales" ? q.UserId == currentUser.UserId : true));
            ViewBag.ApprovedCount = approvedQuotations.Count;
            ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3 && (userRole == "Sales" ? q.UserId == currentUser.UserId : true));

            return View(approvedQuotations);
        }

        public IActionResult Declined()
        {
            var currentUser = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            IQueryable<Quotation> query = _context.Quotations
                .Where(q => q.QuotationStatusId == 3)
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType);

            if (userRole == "Sales")
            {
                query = query.Where(q => q.UserId == currentUser.UserId);
            }

            var declinedQuotations = query
                .OrderByDescending(q => q.ReviewedAt ?? q.CreatedAt)
                .ToList();

            ViewBag.UserRole = userRole;
            ViewBag.TotalQuotations = _context.Quotations.Count(q => userRole == "Sales" ? q.UserId == currentUser.UserId : true);
            ViewBag.PendingCount = _context.Quotations.Count(q => q.QuotationStatusId == 1 && (userRole == "Sales" ? q.UserId == currentUser.UserId : true));
            ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2 && (userRole == "Sales" ? q.UserId == currentUser.UserId : true));
            ViewBag.DeclinedCount = declinedQuotations.Count;

            return View(declinedQuotations);
        }

        public IActionResult Pending()
        {
            var currentUser = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            IQueryable<Quotation> query = _context.Quotations
                .Where(q => q.QuotationStatusId == 1)
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType);

            if (userRole == "Sales")
            {
                query = query.Where(q => q.UserId == currentUser.UserId);
            }

            var pendingQuotations = query
                .OrderByDescending(q => q.CreatedAt)
                .ToList();

            ViewBag.UserRole = userRole;
            ViewBag.TotalQuotations = _context.Quotations.Count(q => userRole == "Sales" ? q.UserId == currentUser.UserId : true);
            ViewBag.PendingCount = pendingQuotations.Count;
            ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2 && (userRole == "Sales" ? q.UserId == currentUser.UserId : true));
            ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3 && (userRole == "Sales" ? q.UserId == currentUser.UserId : true));

            if (userRole == "Admin")
            {
                return RedirectToAction("Reviews");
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

            if (userRole == "Sales")
            {
                quotationQuery = quotationQuery.Where(q => q.UserId == currentUser.UserId);
            }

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
        public async Task<IActionResult> UpdateStatus(int quotationId, string actionType, string adminNotes, string returnUrl = null)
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
                    return RedirectToAction("Reviews");
                }

                if (quotation.QuotationStatusId != 1)
                {
                    TempData["ErrorMessage"] = "This quotation has already been processed.";
                    return RedirectToAction("Reviews");
                }

                quotation.QuotationStatusId = actionType == "Approve" ? 2 : 3;
                quotation.AdminNotes = adminNotes;
                quotation.ReviewedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                string statusText = quotation.QuotationStatusId == 2 ? "approved" : "declined";
                TempData["SuccessMessage"] = $"Quotation has been {statusText} successfully.";

                // Check if this was called from ReviewSingle page
                if (!string.IsNullOrEmpty(returnUrl) && returnUrl.Contains("Review"))
                {
                    // Redirect back to the general Review page after processing single quotation
                    return RedirectToAction("Reviews");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "An error occurred while updating the quotation status.";
            }

            return RedirectToAction("Reviews");
        }
    }
}