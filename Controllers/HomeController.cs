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
            var userId = GetCurrentUserId();
            var userName = GetCurrentUserName();
            var userRole = GetCurrentUserRole();

            // Get quotations with related Status
            IQueryable<Quotation> quotationsQuery = _context.Quotations
                .Include(q => q.User)
                .Include(q => q.Status) // NEW: load status
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.CourseOption)
                        .ThenInclude(co => co.Course)
                .Include(q => q.QuotationCourses)
                    .ThenInclude(qc => qc.CourseOption)
                        .ThenInclude(co => co.CourseType);

            // Filter based on role
            if (userRole == "Admin")
            {
                // Admin can see all approved quotations
                quotationsQuery = quotationsQuery.Where(q => q.QuotationStatusId == 2); // Approved
            }
            else if (userRole == "Sales")
            {
                // Sales can see their own quotations (all statuses) and approved quotations from others
                quotationsQuery = quotationsQuery.Where(q =>
                    q.UserId == userId || q.QuotationStatusId == 2);
            }
            else
            {
                // Default: only approved quotations
                quotationsQuery = quotationsQuery.Where(q => q.QuotationStatusId == 2);
            }

            var quotations = quotationsQuery
                .OrderByDescending(q => q.CreatedAt)
                .ToList();

            // Pass additional data to view
            ViewBag.TotalQuotations = quotations.Count;
            ViewBag.UserQuotations = quotations.Count(q => q.UserId == userId);
            ViewBag.PendingQuotations = _context.Quotations
                .Count(q => q.QuotationStatusId == 1 && q.UserId == userId); // Pending

            return View(quotations);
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

        // Dashboard data for AJAX calls
        [HttpGet]
        public IActionResult GetDashboardData()
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserRole();

            var data = new
            {
                totalQuotations = _context.Quotations.Count(),
                userQuotations = _context.Quotations.Count(q => q.UserId == userId),
                pendingQuotations = _context.Quotations.Count(q => q.QuotationStatusId == 1), // Pending
                approvedQuotations = _context.Quotations.Count(q => q.QuotationStatusId == 2), // Approved
                declinedQuotations = _context.Quotations.Count(q => q.QuotationStatusId == 3), // Declined
                recentQuotations = _context.Quotations
                    .Include(q => q.User)
                    .Include(q => q.Status) // NEW: include status
                    .Where(q => userRole == "Admin" || q.UserId == userId)
                    .OrderByDescending(q => q.CreatedAt)
                    .Take(5)
                    .Select(q => new {
                        q.QuotationId,
                        q.CompanyName,
                        Status = q.Status.Name, // get status name instead of string property
                        q.CreatedAt,
                        UserName = q.User.Name
                    })
                    .ToList()
            };

            return Json(data);
        }
    }
}
