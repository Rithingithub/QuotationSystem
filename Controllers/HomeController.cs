using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuotationSystem.Models;
using System.Diagnostics;

namespace QuotationSystem.Controllers
{
    public class HomeController : BaseController
    {
        public HomeController(AppDbContext context) : base(context)
        {
        }

        public IActionResult Index()
        {
            var currentUser = GetCurrentUser();
            var userRole = GetCurrentUserRole();

            ViewBag.UserId = GetCurrentUserId();
            ViewBag.UserName = GetCurrentUserName();
            ViewBag.UserRole = userRole;

            // Add quotation statistics for the widget
            if (currentUser != null)
            {
                if (userRole == "Sales")
                {
                    // Sales user - only their quotations
                    ViewBag.TotalQuotations = _context.Quotations.Count(q => q.UserId == currentUser.UserId);
                    ViewBag.PendingCount = _context.Quotations.Count(q => q.QuotationStatusId == 1 && q.UserId == currentUser.UserId);
                    ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2 && q.UserId == currentUser.UserId);
                    ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3 && q.UserId == currentUser.UserId);
                }
                else if (userRole == "Admin")
                {
                    // Admin - all quotations
                    ViewBag.TotalQuotations = _context.Quotations.Count();
                    ViewBag.PendingCount = _context.Quotations.Count(q => q.QuotationStatusId == 1);
                    ViewBag.ApprovedCount = _context.Quotations.Count(q => q.QuotationStatusId == 2);
                    ViewBag.DeclinedCount = _context.Quotations.Count(q => q.QuotationStatusId == 3);
                }
            }

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // Get sales stats for admin dashboard
        [HttpGet]
        public IActionResult GetSalesStats()
        {
            var userRole = GetCurrentUserRole();
            if (userRole != "Admin")
            {
                return Unauthorized();
            }

            var salesUsers = _context.Users.Where(u => u.Role == "Sales").ToList();

            var stats = salesUsers.Select(u => new
            {
                id = u.UserId,
                name = u.Name,
                total = _context.Quotations.Count(q => q.UserId == u.UserId),
                approved = _context.Quotations.Count(q => q.UserId == u.UserId && q.QuotationStatusId == 2),
                pending = _context.Quotations.Count(q => q.UserId == u.UserId && q.QuotationStatusId == 1),
                declined = _context.Quotations.Count(q => q.UserId == u.UserId && q.QuotationStatusId == 3)
            }).ToList();

            return Json(stats);
        }

        // Get pending quotations for admin dashboard
        [HttpGet]
        public IActionResult GetPendingQuotations()
        {
            var userRole = GetCurrentUserRole();
            if (userRole != "Admin")
            {
                return Unauthorized();
            }

            var pendingQuotations = _context.Quotations
                .Where(q => q.QuotationStatusId == 1) // Pending status
                .Include(q => q.User)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                .OrderBy(q => q.CreatedAt) // Oldest first for review priority
                .Select(q => new
                {
                    id = q.QuotationId,
                    companyName = q.CompanyName,
                    salesPerson = q.User.Name,
                    salesPersonId = q.UserId,
                    createdAt = q.CreatedAt,
                    courseCount = q.QuotationDetails.Count,
                    totalAmount = q.QuotationDetails.Sum(qd =>
                        (qd.FullCoursePrice * (qd.FullCourseStudentCount ?? 0)) +
                        (qd.HalfCoursePrice * (qd.HalfCourseStudentCount ?? 0)))
                })
                .ToList();

            return Json(pendingQuotations);
        }

        // Get quotations, filtered by role and optional userId
        [HttpGet]
        public IActionResult GetQuotations(int? userId)
        {
            var currentUserId = GetCurrentUserId();
            var currentRole = GetCurrentUserRole();

            IQueryable<Quotation> query = _context.Quotations
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails).ThenInclude(qd => qd.Course)
                .Include(q => q.QuotationDetails).ThenInclude(qd => qd.CourseType);

            if (currentRole == "Sales")
            {
                // Sales can only see their own quotations
                query = query.Where(q => q.UserId == currentUserId);
            }
            else if (currentRole == "Admin")
            {
                if (userId.HasValue)
                {
                    query = query.Where(q => q.UserId == userId.Value);
                }
                // If no userId, return all for admin
            }
            else
            {
                return Unauthorized();
            }

            var quotations = query
                .OrderByDescending(q => q.CreatedAt)
                .Select(q => new
                {
                    id = q.QuotationId,
                    companyName = q.CompanyName,
                    contactPerson = q.ContactPerson,
                    contactDetails = q.ContactDetails,
                    email = q.Email,
                    status = q.Status.Name,
                    statusId = q.QuotationStatusId,
                    salesPerson = q.User.Name,
                    salesPersonId = q.UserId,
                    createdAt = q.CreatedAt,
                    totalAmount = q.QuotationDetails.Sum(qd =>
                        (qd.FullCoursePrice * (qd.FullCourseStudentCount ?? 0)) +
                        (qd.HalfCoursePrice * (qd.HalfCourseStudentCount ?? 0))),
                    courses = q.QuotationDetails.Select(qd => new
                    {
                        name = qd.Course.CourseName,
                        vehicleType = qd.Course.VehicleType,
                        type = qd.CourseType.TypeName,
                        fullPrice = qd.FullCoursePrice,
                        halfPrice = qd.HalfCoursePrice,
                        fullStudents = qd.FullCourseStudentCount ?? 0,
                        halfStudents = qd.HalfCourseStudentCount ?? 0,
                        total = (qd.FullCoursePrice * (qd.FullCourseStudentCount ?? 0)) +
                                (qd.HalfCoursePrice * (qd.HalfCourseStudentCount ?? 0))
                    }).ToList()
                })
                .ToList();

            return Json(quotations);
        }
    }
}