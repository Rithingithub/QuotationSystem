using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using QuotationSystem.Models;

namespace QuotationSystem.Controllers
{
    public class BaseController : Controller
    {
        protected readonly AppDbContext _context;

        public BaseController(AppDbContext context)
        {
            _context = context;
        }

        // This method runs before every action in controllers that inherit from BaseController
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // Check if the current action allows anonymous access
            var allowAnonymous = context.ActionDescriptor.EndpointMetadata
                .Any(x => x is Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute);

            // If not anonymous and user is not authenticated, redirect to login
            if (!allowAnonymous && !IsUserAuthenticated())
            {
                context.Result = RedirectToAction("Login", "Account");
                return;
            }

            // If user is authenticated, pass user info to ViewBag for all views
            if (IsUserAuthenticated())
            {
                ViewBag.CurrentUserId = GetCurrentUserId();
                ViewBag.CurrentUserName = GetCurrentUserName();
                ViewBag.CurrentUserRole = GetCurrentUserRole();
                ViewBag.IsAuthenticated = true;
            }
            else
            {
                ViewBag.IsAuthenticated = false;
            }

            base.OnActionExecuting(context);
        }

        // Helper method to get current user info from JWT claims
        protected User? GetCurrentUser()
        {
            if (User.Identity.IsAuthenticated)
            {
                var userIdClaim = User.FindFirst("UserId")?.Value;
                if (int.TryParse(userIdClaim, out int userId))
                {
                    return _context.Users.FirstOrDefault(u => u.UserId == userId);
                }
            }
            return null;
        }

        // Helper method to get user ID from claims
        protected int? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("UserId")?.Value;
            return int.TryParse(userIdClaim, out int userId) ? userId : null;
        }

        // Helper method to get user role from claims
        protected string? GetCurrentUserRole()
        {
            return User.FindFirst("UserRole")?.Value;
        }

        // Helper method to get user name from claims
        protected string? GetCurrentUserName()
        {
            return User.FindFirst("UserName")?.Value;
        }

        // Helper method to check if user is authenticated
        protected bool IsUserAuthenticated()
        {
            return User.Identity?.IsAuthenticated == true && GetCurrentUserId().HasValue;
        }

        // Helper method to check if user has a specific role
        protected bool HasRole(string role)
        {
            return GetCurrentUserRole()?.Equals(role, StringComparison.OrdinalIgnoreCase) == true;
        }

        // Helper method for role-based redirects
        protected IActionResult RedirectBasedOnRole()
        {
            var role = GetCurrentUserRole();
            return role switch
            {
                "Admin" => RedirectToAction("Index", "Home"),
                "Sales" => RedirectToAction("Index", "Home"),
                _ => RedirectToAction("Login", "Account")
            };
        }

        // Helper method to ensure user is authenticated (can be called in actions)
        protected IActionResult? EnsureAuthenticated()
        {
            if (!IsUserAuthenticated())
            {
                return RedirectToAction("Login", "Account");
            }
            return null;
        }

        // Helper method to ensure user has specific role
        protected IActionResult? EnsureRole(string requiredRole)
        {
            if (!IsUserAuthenticated())
            {
                return RedirectToAction("Login", "Account");
            }

            if (!HasRole(requiredRole))
            {
                TempData["Error"] = "Access denied. Insufficient permissions.";
                return RedirectToAction("Index", "Home");
            }

            return null;
        }
    }
}