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
            // BaseController already ensures authentication, so we can directly use user info
            var userId = GetCurrentUserId();
            var userName = GetCurrentUserName();
            var userRole = GetCurrentUserRole();

            // Get quotations based on user role
            IQueryable<Quotation> quotationsQuery = _context.Quotations
                .Include(q => q.User)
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
                quotationsQuery = quotationsQuery.Where(q => q.Status == "Approved");
            }
            else if (userRole == "Sales")
            {
                // Sales can see their own quotations (all statuses) and approved quotations from others
                quotationsQuery = quotationsQuery.Where(q =>
                    q.UserId == userId || q.Status == "Approved");
            }
            else
            {
                // Default: only approved quotations
                quotationsQuery = quotationsQuery.Where(q => q.Status == "Approved");
            }

            var quotations = quotationsQuery
                .OrderByDescending(q => q.CreatedAt)
                .ToList();

            // Pass additional data to view
            ViewBag.TotalQuotations = quotations.Count;
            ViewBag.UserQuotations = quotations.Count(q => q.UserId == userId);
            ViewBag.PendingQuotations = _context.Quotations.Count(q => q.Status == "Pending" && q.UserId == userId);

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
                pendingQuotations = _context.Quotations.Count(q => q.Status == "Pending"),
                approvedQuotations = _context.Quotations.Count(q => q.Status == "Approved"),
                declinedQuotations = _context.Quotations.Count(q => q.Status == "Declined"),
                recentQuotations = _context.Quotations
                    .Include(q => q.User)
                    .Where(q => userRole == "Admin" || q.UserId == userId)
                    .OrderByDescending(q => q.CreatedAt)
                    .Take(5)
                    .Select(q => new {
                        q.QuotationId,
                        q.CompanyName,
                        q.Status,
                        q.CreatedAt,
                        UserName = q.User.Name
                    })
                    .ToList()
            };

            return Json(data);
        }
    }
}