using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QuotationSystem.Models;
using QuotationSystem.Services;
using System.Linq;

namespace QuotationSystem.Controllers
{
    public class AccountController : BaseController
    {
        private readonly IJwtService _jwtService;
        private readonly IPasswordService _passwordService;

        public AccountController(AppDbContext context, IJwtService jwtService, IPasswordService passwordService)
            : base(context)
        {
            _jwtService = jwtService;
            _passwordService = passwordService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            // If user is already authenticated, redirect to home
            if (IsUserAuthenticated())
            {
                return RedirectBasedOnRole();
            }
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public IActionResult Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Please enter both email and password";
                return View();
            }

            var user = _context.Users.FirstOrDefault(u => u.Email == email);

            if (user != null && _passwordService.VerifyPassword(password, user.Password))
            {
                var token = _jwtService.GenerateToken(user);

                Response.Cookies.Append("AuthToken", token, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTime.UtcNow.AddHours(24)
                });

                TempData["Success"] = $"Welcome back, {user.Name}!";

                // Redirect based on user role
                return user.Role switch
                {
                    "Admin" => RedirectToAction("Index", "Home"),
                    "Sales" => RedirectToAction("Index", "Home"),
                    _ => RedirectToAction("Index", "Home")
                };
            }

            ViewBag.Error = "Invalid email or password";
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public IActionResult LoginApi([FromBody] LoginDto loginDto)
        {
            if (string.IsNullOrEmpty(loginDto.Email) || string.IsNullOrEmpty(loginDto.Password))
            {
                return Json(new { success = false, message = "Email and password are required" });
            }

            var user = _context.Users.FirstOrDefault(u => u.Email == loginDto.Email);

            if (user != null && _passwordService.VerifyPassword(loginDto.Password, user.Password))
            {
                var token = _jwtService.GenerateToken(user);
                return Json(new
                {
                    success = true,
                    token = token,
                    user = new
                    {
                        user.UserId,
                        user.Name,
                        user.Email,
                        user.Role
                    }
                });
            }
            return Json(new { success = false, message = "Invalid email or password" });
        }

        [Authorize]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("AuthToken");
            TempData["Success"] = "You have been logged out successfully";
            return RedirectToAction("Login");
        }

        // Check authentication status (useful for AJAX calls)
        [HttpGet]
        public IActionResult CheckAuth()
        {
            if (IsUserAuthenticated())
            {
                return Json(new
                {
                    authenticated = true,
                    user = new
                    {
                        id = GetCurrentUserId(),
                        name = GetCurrentUserName(),
                        role = GetCurrentUserRole()
                    }
                });
            }
            return Json(new { authenticated = false });
        }

        // Temporary method to create test admin - REMOVE IN PRODUCTION
        [HttpGet]
        [AllowAnonymous]
        public IActionResult CreateTestAdmin()
        {
            if (_context.Users.Any(u => u.Email == "admin@test.com"))
            {
                return Json(new { message = "Admin already exists", email = "admin@test.com", password = "admin123" });
            }

            var admin = new User
            {
                Name = "Admin User",
                Email = "admin@test.com",
                Password = _passwordService.HashPassword("admin123"),
                Role = "Admin"
            };

            _context.Users.Add(admin);
            _context.SaveChanges();

            return Json(new
            {
                message = "Admin created successfully",
                email = "admin@test.com",
                password = "admin123"
            });
        }

        // Hash existing passwords - REMOVE IN PRODUCTION
        [HttpGet]
        [AllowAnonymous]
        public IActionResult HashExistingPasswords()
        {
            var users = _context.Users.ToList();
            int hashedCount = 0;

            foreach (var user in users)
            {
                // Check if password is not already hashed
                if (!IsPasswordHashed(user.Password))
                {
                    user.Password = _passwordService.HashPassword(user.Password);
                    hashedCount++;
                }
            }

            if (hashedCount > 0)
            {
                _context.SaveChanges();
            }

            return Json(new { message = $"Hashed {hashedCount} passwords successfully" });
        }

        private bool IsPasswordHashed(string password)
        {
            try
            {
                var bytes = Convert.FromBase64String(password);
                return bytes.Length == 48; // Salt (16) + Hash (32)
            }
            catch
            {
                return false;
            }
        }
    }

    // DTO for API login
    public class LoginDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}