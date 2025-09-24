using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuotationSystem;
using QuotationSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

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
                        HalfCourseStudentCount = 1,
                        IsFullCourseSelected = false,
                        IsHalfCourseSelected = false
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

            // Validate that at least one Full or Half course is selected
            var selectedOptions = model.CourseSelections
                .SelectMany(cs => cs.CourseOptions
                    .Where(co => co.IsFullCourseSelected || co.IsHalfCourseSelected))
                .ToList();

            if (!selectedOptions.Any())
            {
                ModelState.AddModelError("", "At least one Full or Half course option must be selected.");
            }

            // Validate prices and student counts for selected options
            foreach (var option in selectedOptions)
            {
                if (option.IsFullCourseSelected)
                {
                    if (option.FullCoursePrice <= 0)
                        ModelState.AddModelError("", $"Full course price must be positive for {option.CourseTypeName}.");
                    if (option.FullCourseStudentCount < 1)
                        ModelState.AddModelError("", $"Full course must have at least one student for {option.CourseTypeName}.");
                }
                if (option.IsHalfCourseSelected && option.HalfCoursePrice <= 0)
                {
                    ModelState.AddModelError("", $"Half course price must be positive for {option.CourseTypeName}.");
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
                        OriginalHalfCoursePrice = co.HalfCoursePrice,
                        FullCourseStudentCount = 1,
                        HalfCourseStudentCount = 1,
                        IsFullCourseSelected = false,
                        IsHalfCourseSelected = false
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
                CreatedAt = DateTime.Now,
                TotalAmount = 0m
            };

            _context.Quotations.Add(quotation);
            await _context.SaveChangesAsync();

            foreach (var courseSelection in model.CourseSelections)
            {
                foreach (var option in courseSelection.CourseOptions
                    .Where(co => co.IsFullCourseSelected || co.IsHalfCourseSelected))
                {
                    var quotationDetail = new QuotationDetail
                    {
                        QuotationId = quotation.QuotationId,
                        CourseId = courseSelection.CourseId,
                        CourseTypeId = option.CourseTypeId,
                        FullCoursePrice = option.IsFullCourseSelected ? option.FullCoursePrice ?? 0 : 0,
                        HalfCoursePrice = option.IsHalfCourseSelected ? option.HalfCoursePrice ?? 0 : 0,
                        IsCustomPrice = (option.IsFullCourseSelected && option.FullCoursePrice != option.OriginalFullCoursePrice) ||
                                       (option.IsHalfCourseSelected && option.HalfCoursePrice != option.OriginalHalfCoursePrice),
                        FullCourseStudentCount = option.IsFullCourseSelected ? option.FullCourseStudentCount ?? 1 : 0,
                        HalfCourseStudentCount = option.IsHalfCourseSelected ? option.HalfCourseStudentCount ?? 0 : 0,
                        CreatedAt = DateTime.Now
                    };

                    _context.QuotationDetails.Add(quotationDetail);
                    quotation.TotalAmount += ((quotationDetail.FullCoursePrice ?? 0) * (quotationDetail.FullCourseStudentCount ?? 0)) +
                                            ((quotationDetail.HalfCoursePrice ?? 0) * (quotationDetail.HalfCourseStudentCount ?? 0));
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
                        IsFullCourseSelected = quotation.QuotationDetails.Any(qd => qd.CourseId == c.CourseId && qd.CourseTypeId == co.CourseTypeId && qd.FullCoursePrice > 0),
                        IsHalfCourseSelected = quotation.QuotationDetails.Any(qd => qd.CourseId == c.CourseId && qd.CourseTypeId == co.CourseTypeId && qd.HalfCoursePrice > 0),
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

            // Validate selected options
            var selectedOptions = model.CourseSelections
                .SelectMany(cs => cs.CourseOptions
                    .Where(co => co.IsFullCourseSelected || co.IsHalfCourseSelected))
                .ToList();

            if (!selectedOptions.Any())
            {
                ModelState.AddModelError("", "At least one Full or Half course option must be selected.");
            }

            foreach (var option in selectedOptions)
            {
                if (option.IsFullCourseSelected)
                {
                    if (option.FullCoursePrice <= 0)
                        ModelState.AddModelError("", $"Full course price must be positive for {option.CourseTypeName}.");
                    if (option.FullCourseStudentCount < 1)
                        ModelState.AddModelError("", $"Full course must have at least one student for {option.CourseTypeName}.");
                }
                if (option.IsHalfCourseSelected && option.HalfCoursePrice <= 0)
                {
                    ModelState.AddModelError("", $"Half course price must be positive for {option.CourseTypeName}.");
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
                        OriginalHalfCoursePrice = co.HalfCoursePrice,
                        FullCourseStudentCount = 1,
                        HalfCourseStudentCount = 0,
                        IsFullCourseSelected = false,
                        IsHalfCourseSelected = false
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
                foreach (var option in courseSelection.CourseOptions
                    .Where(co => co.IsFullCourseSelected || co.IsHalfCourseSelected))
                {
                    var quotationDetail = new QuotationDetail
                    {
                        QuotationId = quotation.QuotationId,
                        CourseId = courseSelection.CourseId,
                        CourseTypeId = option.CourseTypeId,
                        FullCoursePrice = option.IsFullCourseSelected ? option.FullCoursePrice ?? 0 : 0,
                        HalfCoursePrice = option.IsHalfCourseSelected ? option.HalfCoursePrice ?? 0 : 0,
                        IsCustomPrice = (option.IsFullCourseSelected && option.FullCoursePrice != option.OriginalFullCoursePrice) ||
                                       (option.IsHalfCourseSelected && option.HalfCoursePrice != option.OriginalHalfCoursePrice),
                        FullCourseStudentCount = option.IsFullCourseSelected ? option.FullCourseStudentCount ?? 1 : 0,
                        HalfCourseStudentCount = option.IsHalfCourseSelected ? option.HalfCourseStudentCount ?? 0 : 0,
                        CreatedAt = DateTime.Now
                    };

                    _context.QuotationDetails.Add(quotationDetail);
                    quotation.TotalAmount += ((quotationDetail.FullCoursePrice ?? 0) * (quotationDetail.FullCourseStudentCount ?? 0)) +
                                            ((quotationDetail.HalfCoursePrice ?? 0) * (quotationDetail.HalfCourseStudentCount ?? 0));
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
                        .ThenInclude(c => c.CourseOptions)
                    .ThenInclude(co => co.CourseType)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType)
                .OrderByDescending(q => q.CreatedAt)
                .ToList();

            // Log or handle cases where CourseOptions are missing
            foreach (var quotation in pendingQuotations)
            {
                foreach (var detail in quotation.QuotationDetails)
                {
                    var courseOption = detail.Course?.CourseOptions?.FirstOrDefault(co => co.CourseTypeId == detail.CourseTypeId);
                    if (courseOption == null)
                    {
                        // Log warning or handle missing CourseOption
                        System.Diagnostics.Debug.WriteLine($"Missing CourseOption for CourseId {detail.CourseId}, CourseTypeId {detail.CourseTypeId}");
                    }
                }
            }

            ViewBag.TotalQuotations = _context.Quotations.Count();
            ViewBag.PendingCount = pendingQuotations.Count;
            ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2);
            ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3);

            return View(pendingQuotations);
        }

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
                .Where(q => q.QuotationId == id && q.QuotationStatusId == 1)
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

            ViewBag.UserRole = userRole;
            ViewBag.TotalQuotations = _context.Quotations.Count();
            ViewBag.PendingCount = _context.Quotations.Count(q => q.QuotationStatusId == 1);
            ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2);
            ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3);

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
                var quotation = await _context.Quotations
                    .Include(q => q.QuotationDetails)
                    .FirstOrDefaultAsync(q => q.QuotationId == quotationId);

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
                var combinedNotes = string.IsNullOrEmpty(quotation.AdminNotes) ?
                    adminNotes :
                    $"{quotation.AdminNotes}\n\n{adminNotes}";
                quotation.AdminNotes = combinedNotes;
                quotation.ReviewedAt = DateTime.Now;

                // Recalculate total amount when approving
                if (actionType == "Approve")
                {
                    quotation.TotalAmount = quotation.QuotationDetails.Sum(qd =>
                        ((qd.FullCoursePrice ?? 0) * (qd.FullCourseStudentCount ?? 0)) +
                        ((qd.HalfCoursePrice ?? 0) * (qd.HalfCourseStudentCount ?? 0)));
                }

                await _context.SaveChangesAsync();

                string statusText = quotation.QuotationStatusId == 2 ? "approved" : "declined";
                TempData["SuccessMessage"] = $"Quotation has been {statusText} successfully.";

                if (!string.IsNullOrEmpty(returnUrl) && returnUrl.Contains("Review"))
                {
                    return RedirectToAction("Reviews");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "An error occurred while updating the quotation status.";
            }

            return RedirectToAction("Reviews");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuotationPricing([FromBody] UpdateQuotationPricingRequest request)
        {
            var userRole = GetCurrentUserRole();
            if (userRole != "Admin")
            {
                return Json(new { success = false, message = "Unauthorized access." });
            }

            if (request == null)
            {
                return Json(new { success = false, message = "Invalid request data." });
            }

            // Fetch quotation and its details
            var quotation = await _context.Quotations
                .Include(q => q.QuotationDetails)
                .FirstOrDefaultAsync(q => q.QuotationId == request.QuotationId && q.QuotationStatusId == 1);

            if (quotation == null)
            {
                return Json(new { success = false, message = "Quotation not found or not pending." });
            }

            // Check if changes data is received
            if (request.Changes == null || !request.Changes.Any())
            {
                return Json(new { success = false, message = "No changes data received." });
            }

            // Load details into memory to avoid LINQ translation issues
            var details = quotation.QuotationDetails.ToList();

            foreach (var change in request.Changes)
            {
                if (change?.Changes == null) continue; // Skip if Changes is null

                var detail = details.FirstOrDefault(d => d.QuotationDetailId == change.DetailId);
                if (detail != null)
                {
                    var changesData = change.Changes;
                    // ONLY update prices, as student count editing has been removed from the UI.
                    if (decimal.TryParse(changesData.GetValueOrDefault("price_full", "0"), out decimal newFullPrice) && newFullPrice >= 0)
                        detail.FullCoursePrice = newFullPrice;
                    if (decimal.TryParse(changesData.GetValueOrDefault("price_half", "0"), out decimal newHalfPrice) && newHalfPrice >= 0)
                        detail.HalfCoursePrice = newHalfPrice;

                    // Mark as custom price if any price was changed
                    detail.IsCustomPrice = true;
                }
            }

            // Update grand total in memory
            quotation.TotalAmount = quotation.QuotationDetails.Sum(qd =>
                ((qd.FullCoursePrice ?? 0) * (qd.FullCourseStudentCount ?? 0)) +
                ((qd.HalfCoursePrice ?? 0) * (qd.HalfCourseStudentCount ?? 0)));

            quotation.AdminNotes += $"\nPricing updated by admin on {DateTime.Now}.";
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Quotation pricing updated successfully." });
        }

        [HttpGet]
        public async Task<IActionResult> GetOriginalPrices(int quotationId)
        {
            var userRole = GetCurrentUserRole();
            if (userRole != "Admin")
            {
                return Json(new { success = false, message = "Access denied." });
            }

            try
            {
                var quotation = await _context.Quotations
                    .Include(q => q.QuotationDetails)
                        .ThenInclude(qd => qd.Course)
                            .ThenInclude(c => c.CourseOptions)
                                .ThenInclude(co => co.CourseType)
                    .FirstOrDefaultAsync(q => q.QuotationId == quotationId);

                if (quotation == null)
                {
                    return Json(new { success = false, message = "Quotation not found." });
                }

                var originalPrices = quotation.QuotationDetails.Select(qd => new
                {
                    detailId = qd.QuotationDetailId,
                    courseId = qd.CourseId,
                    courseTypeId = qd.CourseTypeId,
                    courseName = qd.Course.CourseName,
                    courseTypeName = qd.CourseType.TypeName,
                    originalFullPrice = qd.Course.CourseOptions
                        .FirstOrDefault(co => co.CourseTypeId == qd.CourseTypeId)?.FullCoursePrice ?? qd.FullCoursePrice,
                    originalHalfPrice = qd.Course.CourseOptions
                        .FirstOrDefault(co => co.CourseTypeId == qd.CourseTypeId)?.HalfCoursePrice ?? qd.HalfCoursePrice,
                    currentFullPrice = qd.FullCoursePrice,
                    currentHalfPrice = qd.HalfCoursePrice,
                    fullStudentCount = qd.FullCourseStudentCount ?? 0,
                    halfStudentCount = qd.HalfCourseStudentCount ?? 0,
                    isCustomPrice = qd.IsCustomPrice
                }).ToList();

                return Json(new { success = true, data = originalPrices });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while fetching original prices." });
            }
        }

        
        public class QuotationDetailChange
        {
            public int DetailId { get; set; }
            public Dictionary<string, string> Changes { get; set; } = new Dictionary<string, string>();
        }
    }
}