using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using QuotationSystem.Models;
using PuppeteerSharp;
using PuppeteerSharp.Media;
using System.Text;

namespace QuotationSystem.Controllers
{
    public class ReportController : BaseController
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private static bool _browserDownloaded = false;
        private static readonly object _downloadLock = new object();

        public ReportController(AppDbContext context, IWebHostEnvironment webHostEnvironment) : base(context)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> DownloadQuotationHtmlPdfWithBase64(int quotationId)
        {
            try
            {
                var userRole = GetCurrentUserRole();
                if (userRole != "Admin" && userRole != "Sales")
                    return RedirectToAction("Login", "Account");

                // Fetch quotation data
                var quotation = await GetQuotationDataAsync(quotationId);
                if (quotation == null)
                {
                    return NotFound("Quotation not found.");
                }

                // Check permissions
                var currentUser = GetCurrentUser();
                if (userRole == "Sales" && quotation.UserId != currentUser.UserId)
                {
                    return Unauthorized("You don't have permission to view this quotation.");
                }

                // Prepare data
                ViewData["LogoBase64"] = await GetLogoBase64Async();
                ViewData["VehicleImages"] = await GetVehicleImagesBase64Async();

                // Render HTML
                var htmlContent = await RenderViewToStringAsync("QuotationPdfTemplate", quotation);

                // Generate PDF
                var pdf = await GeneratePdfAsync(htmlContent);

                if (pdf == null || pdf.Length == 0)
                {
                    return StatusCode(500, "Failed to generate PDF. Please try again.");
                }

                var fileName = $"Commercial_Proposal_{quotation.CompanyName?.Replace(" ", "_")}_{quotationId}.pdf";
                return File(pdf, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"PDF Generation Error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");
                return StatusCode(500, $"Error generating PDF: {ex.Message}");
            }
        }

        private async Task<Quotation?> GetQuotationDataAsync(int quotationId)
        {
            return await _context.Quotations
                .Where(q => q.QuotationId == quotationId)
                .Include(q => q.User)
                .Include(q => q.Status)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.Course)
                        .ThenInclude(c => c.CourseOptions)
                            .ThenInclude(co => co.CourseType)
                .Include(q => q.QuotationDetails)
                    .ThenInclude(qd => qd.CourseType)
                .AsNoTracking()
                .FirstOrDefaultAsync();
        }

        private async Task<byte[]> GeneratePdfAsync(string htmlContent)
        {
            // Ensure browser is downloaded (one-time operation)
            await EnsureBrowserDownloadedAsync();

            using var browser = await Puppeteer.LaunchAsync(new LaunchOptions
            {
                Headless = true,
                Args = new[]
                {
                    "--no-sandbox",
                    "--disable-setuid-sandbox",
                    "--disable-dev-shm-usage",
                    "--disable-gpu",
                    "--no-first-run",
                    "--no-zygote",
                    "--single-process"
                }
            });

            using var page = await browser.NewPageAsync();

            // Set content and wait for load
            await page.SetContentAsync(htmlContent, new NavigationOptions
            {
                WaitUntil = new[] { WaitUntilNavigation.Load, WaitUntilNavigation.DOMContentLoaded }
            });

            // Wait for images to load
            await page.WaitForTimeoutAsync(1000);

            var pdfOptions = new PdfOptions
            {
                Format = PaperFormat.A4,
                PrintBackground = true,
                MarginOptions = new MarginOptions
                {
                    Top = "10mm",
                    Right = "10mm",
                    Bottom = "10mm",
                    Left = "10mm"
                }
            };

            return await page.PdfDataAsync(pdfOptions);
        }

        private async Task EnsureBrowserDownloadedAsync()
        {
            if (_browserDownloaded) return;

            lock (_downloadLock)
            {
                if (_browserDownloaded) return;

                try
                {
                    var browserFetcher = new BrowserFetcher();
                    var task = browserFetcher.DownloadAsync();
                    task.Wait(); // Wait synchronously in lock
                    _browserDownloaded = true;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Browser download failed: {ex.Message}");
                    throw;
                }
            }
        }

        private async Task<string> GetLogoBase64Async()
        {
            try
            {
                var logoPath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "logo1.png");
                if (System.IO.File.Exists(logoPath))
                {
                    var logoBytes = await System.IO.File.ReadAllBytesAsync(logoPath);
                    return Convert.ToBase64String(logoBytes);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load logo: {ex.Message}");
            }
            return string.Empty;
        }

        private async Task<Dictionary<string, string>> GetVehicleImagesBase64Async()
        {
            var vehicleImages = new Dictionary<string, string>();
            try
            {
                var vehicleImagesPath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "vehicles");
                if (Directory.Exists(vehicleImagesPath))
                {
                    var imageExtensions = new[] { "*.png", "*.jpg", "*.jpeg" };
                    var vehicleImageFiles = imageExtensions
                        .SelectMany(ext => Directory.GetFiles(vehicleImagesPath, ext))
                        .ToArray();

                    foreach (var file in vehicleImageFiles)
                    {
                        try
                        {
                            var bytes = await System.IO.File.ReadAllBytesAsync(file);
                            vehicleImages[Path.GetFileName(file)] = Convert.ToBase64String(bytes);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Failed to load vehicle image {file}: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load vehicle images: {ex.Message}");
            }
            return vehicleImages;
        }

        private async Task<string> RenderViewToStringAsync(string viewName, object model)
        {
            ViewData.Model = model;

            using var writer = new StringWriter();
            var viewEngine = HttpContext.RequestServices.GetRequiredService<ICompositeViewEngine>();

            var viewResult = viewEngine.FindView(ControllerContext, viewName, false);

            if (!viewResult.Success)
            {
                var quotationControllerContext = new ControllerContext()
                {
                    HttpContext = ControllerContext.HttpContext,
                    RouteData = ControllerContext.RouteData,
                    ActionDescriptor = ControllerContext.ActionDescriptor
                };
                quotationControllerContext.RouteData.Values["controller"] = "Quotation";
                viewResult = viewEngine.FindView(quotationControllerContext, viewName, false);
            }

            if (!viewResult.Success && !viewName.StartsWith("~/"))
            {
                viewResult = viewEngine.GetView("", $"~/Views/Quotation/{viewName}.cshtml", false);
            }

            if (!viewResult.Success)
            {
                var searchedLocations = viewResult.SearchedLocations != null ?
                    string.Join(", ", viewResult.SearchedLocations) : "No locations searched";
                throw new FileNotFoundException($"Unable to find view '{viewName}'. Searched locations: {searchedLocations}");
            }

            var viewContext = new ViewContext(
                ControllerContext,
                viewResult.View,
                ViewData,
                TempData,
                writer,
                new HtmlHelperOptions()
            );

            await viewResult.View.RenderAsync(viewContext);
            return writer.GetStringBuilder().ToString();
        }

        // Preview method for debugging
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> PreviewQuotationHtml(int quotationId)
        {
            var userRole = GetCurrentUserRole();
            if (userRole != "Admin" && userRole != "Sales")
                return RedirectToAction("Login", "Account");

            var quotation = await GetQuotationDataAsync(quotationId);
            if (quotation == null)
            {
                return NotFound("Quotation not found.");
            }

            var currentUser = GetCurrentUser();
            if (userRole == "Sales" && quotation.UserId != currentUser.UserId)
            {
                return Unauthorized("You don't have permission to view this quotation.");
            }

            ViewData["LogoBase64"] = await GetLogoBase64Async();
            ViewData["VehicleImages"] = await GetVehicleImagesBase64Async();

            return View("QuotationPdfTemplate", quotation);
        }

        // Fallback method
        [AllowAnonymous]
        [HttpGet]
        public IActionResult DownloadQuotationPdf(int quotationId)
        {
            return RedirectToAction(nameof(DownloadQuotationHtmlPdfWithBase64), new { quotationId });
        }
    }
}