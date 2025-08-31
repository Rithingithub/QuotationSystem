using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QuotationSystem.Models;
using QuotationSystem.Services;
using QuotationSystem.Dtos;
using System.Linq;
using System.Security.Claims;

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
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public IActionResult Login(string email, string password)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email == email);

            if (user != null && _passwordService.VerifyPassword(password, user.Password))
            {
                var token = _jwtService.GenerateToken(user);

                // Store the token in a cookie for traditional MVC authentication
                Response.Cookies.Append("AuthToken", token, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps, // Use secure only with HTTPS
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTime.UtcNow.AddHours(24)
                });

                return RedirectToAction("Index", "Home");
            }
            ViewBag.Error = "Invalid email or password";
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public IActionResult LoginApi([FromBody] ApiRegisterUserDto loginDto)
        {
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

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Register()
        {
            ViewBag.Roles = new List<string> { "Admin", "Sales" };
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Register(RegisterUserDto model)
        {
            if (ModelState.IsValid)
            {
                // Check if email already exists
                if (_context.Users.Any(u => u.Email == model.Email))
                {
                    ModelState.AddModelError("Email", "Email address is already registered");
                    ViewBag.Roles = new List<string> { "Admin", "Sales" };
                    return View(model);
                }

                // Hash the password
                var hashedPassword = _passwordService.HashPassword(model.Password);

                // Create new user
                var user = new User
                {
                    Name = model.Name,
                    Email = model.Email,
                    Password = hashedPassword,
                    Role = model.Role
                };

                _context.Users.Add(user);
                _context.SaveChanges();

                TempData["Success"] = "User registered successfully!";
                return RedirectToAction("Register");
            }

            ViewBag.Roles = new List<string> { "Admin", "Sales" };
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        public IActionResult RegisterApi([FromBody] ApiRegisterUserDto model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new
                {
                    success = false,
                    message = "Invalid data",
                    errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                });
            }

            // Check if email already exists
            if (_context.Users.Any(u => u.Email == model.Email))
            {
                return Json(new { success = false, message = "Email address is already registered" });
            }

            // Hash the password
            var hashedPassword = _passwordService.HashPassword(model.Password);

            // Create new user
            var user = new User
            {
                Name = model.Name,
                Email = model.Email,
                Password = hashedPassword,
                Role = model.Role
            };

            _context.Users.Add(user);
            _context.SaveChanges();

            return Json(new
            {
                success = true,
                message = "User registered successfully",
                user = new { user.UserId, user.Name, user.Email, user.Role }
            });
        }

        [Authorize]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("AuthToken");
            return RedirectToAction("Login");
        }

        // Helper method to get current user info from JWT claims
        protected new User? GetCurrentUser()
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
    }
}