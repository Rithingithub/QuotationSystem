using DinkToPdf;
using DinkToPdf.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Reporting.NETCore;
using QuotationSystem;
using QuotationSystem.Models;
using System.Data;
using System.Text;

namespace QuotationSystem.Controllers
{
    public class ReportController : BaseController
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IConverter _converter;
        private readonly string _ssrsServerUrl = "http://your-ssrs-server/ReportServer";
        private readonly string _reportPath = "/Reports/QuotationReport";

        public ReportController(AppDbContext context, IWebHostEnvironment webHostEnvironment, IConverter converter) : base(context)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
            _converter = converter;
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult DownloadQuotationPdf(int quotationId)
        {
            try
            {
                //var userRole = GetCurrentUserRole();
                //if (userRole != "Admin" && userRole != "Sales") return RedirectToAction("Login", "Account");

                // Fetch quotation data
                var quotation = _context.Quotations
                    .Where(q => q.QuotationId == quotationId)
                    .Include(q => q.User)
                    .Include(q => q.Status)
                    .Include(q => q.QuotationDetails)
                        .ThenInclude(qd => qd.Course)
                    .Include(q => q.QuotationDetails)
                        .ThenInclude(qd => qd.CourseType)
                    .FirstOrDefault();

                if (quotation == null)
                {
                    return NotFound("Quotation not found.");
                }

                // Create DataTable for report
                DataTable dt = new DataTable("QuotationData");
                dt.Columns.Add("QuotationId", typeof(int));
                dt.Columns.Add("CompanyName", typeof(string));
                dt.Columns.Add("ContactDetails", typeof(string));
                dt.Columns.Add("ContactPerson", typeof(string));
                dt.Columns.Add("Email", typeof(string));
                dt.Columns.Add("Status", typeof(string));
                dt.Columns.Add("CreatedAt", typeof(DateTime));
                dt.Columns.Add("UserName", typeof(string));
                dt.Columns.Add("CourseName", typeof(string));
                dt.Columns.Add("VehicleType", typeof(string));
                dt.Columns.Add("CourseTypeName", typeof(string));
                dt.Columns.Add("FullCoursePrice", typeof(decimal));
                dt.Columns.Add("HalfCoursePrice", typeof(decimal));
                dt.Columns.Add("IsCustomPrice", typeof(bool));
                dt.Columns.Add("FullCourseStudentCount", typeof(int));
                dt.Columns.Add("HalfCourseStudentCount", typeof(int));

                foreach (var qd in quotation.QuotationDetails)
                {
                    dt.Rows.Add(
                        quotation.QuotationId,
                        quotation.CompanyName,
                        quotation.ContactDetails,
                        quotation.ContactPerson,
                        quotation.Email,
                        quotation.Status?.Name,
                        quotation.CreatedAt,
                        quotation.User?.Name,
                        qd.Course.CourseName,
                        qd.Course.VehicleType,
                        qd.CourseType.TypeName,
                        qd.FullCoursePrice,
                        qd.HalfCoursePrice,
                        qd.IsCustomPrice,
                        qd.FullCourseStudentCount ?? 0,
                        qd.HalfCourseStudentCount ?? 0
                    );
                }

                // Render report using AspNetCore.Reporting
                var report = new LocalReport();
                report.ReportPath = Path.Combine(_webHostEnvironment.WebRootPath, "Reports", "QuotationReport.rdl");

                report.DataSources.Add(new ReportDataSource("QuotationData", dt));

                // Set report parameter
                var parameters = new List<ReportParameter>
                {
                    new ReportParameter("QuotationId", quotationId.ToString())
                };
                report.SetParameters(parameters);

                // Render as PDF
                string mimeType, encoding, extension;
                string[] streams;
                Warning[] warnings;
                byte[] pdfBytes = report.Render("PDF", null, out mimeType, out encoding, out extension, out streams, out warnings);

                return File(pdfBytes, "application/pdf", $"Quotation_{quotationId}.pdf");
            }
            catch (Exception ex)
            {
                // Log the exception
                // _logger.LogError(ex, "Error generating PDF for quotation {QuotationId}", quotationId);
                return StatusCode(500, "Error generating PDF. Please try again.");
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> DownloadQuotationHtmlPdfWithBase64(int quotationId)
        {
            try
            {
                var userRole = GetCurrentUserRole();
                if (userRole != "Admin" && userRole != "Sales") return RedirectToAction("Login", "Account");

                // Fetch quotation data with tracking disabled for better performance
                var quotation = await _context.Quotations
                    .Where(q => q.QuotationId == quotationId)
                    .Include(q => q.User)
                    .Include(q => q.Status)
                    .Include(q => q.QuotationDetails)
                        .ThenInclude(qd => qd.Course)
                    .Include(q => q.QuotationDetails)
                        .ThenInclude(qd => qd.CourseType)
                    .AsNoTracking()
                    .FirstOrDefaultAsync();

                if (quotation == null)
                {
                    return NotFound("Quotation not found.");
                }

                // Prepare Base64 images - Add better error handling
                var logoPath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "logo.png");
                string logoBase64 = "";
                if (System.IO.File.Exists(logoPath))
                {
                    try
                    {
                        var logoBytes = await System.IO.File.ReadAllBytesAsync(logoPath);
                        logoBase64 = Convert.ToBase64String(logoBytes);
                    }
                    catch (Exception ex)
                    {
                        // Log warning but continue without logo
                        // _logger.LogWarning(ex, "Failed to load logo image");
                    }
                }

                var vehicleImages = new Dictionary<string, string>();
                var vehicleImagesPath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "vehicles");

                if (Directory.Exists(vehicleImagesPath))
                {
                    try
                    {
                        var vehicleImageFiles = Directory.GetFiles(vehicleImagesPath, "*.png")
                                                        .Concat(Directory.GetFiles(vehicleImagesPath, "*.jpg"))
                                                        .Concat(Directory.GetFiles(vehicleImagesPath, "*.jpeg"));

                        foreach (var file in vehicleImageFiles)
                        {
                            try
                            {
                                var bytes = await System.IO.File.ReadAllBytesAsync(file);
                                vehicleImages[Path.GetFileName(file)] = Convert.ToBase64String(bytes);
                            }
                            catch (Exception ex)
                            {
                                // Log warning but continue without this image
                                // _logger.LogWarning(ex, "Failed to load vehicle image: {FileName}", Path.GetFileName(file));
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // Log warning but continue without vehicle images
                        // _logger.LogWarning(ex, "Failed to load vehicle images directory");
                    }
                }

                // Pass Base64 data to the view
                ViewData["LogoBase64"] = logoBase64;
                ViewData["VehicleImages"] = vehicleImages;

                var htmlContent = await RenderViewToStringAsync("QuotationPdfTemplate", quotation);

                // Configure PDF generation with better settings
                var doc = new HtmlToPdfDocument()
                {
                    GlobalSettings = {
                        ColorMode = ColorMode.Color,
                        Orientation = Orientation.Portrait,
                        PaperSize = PaperKind.A4,
                        Margins = new MarginSettings { Top = 10, Bottom = 10, Left = 10, Right = 10 },
                        DocumentTitle = $"Quotation {quotationId}",
                        Out = null // Don't write to file, return bytes
                    },
                    Objects = {
                        new ObjectSettings() {
                            PagesCount = true,
                            HtmlContent = htmlContent,
                            WebSettings = {
                                DefaultEncoding = "utf-8",
                                LoadImages = true,
                                PrintMediaType = true,
                                EnableJavascript = false // Disable JS for faster processing
                            },
                            LoadSettings = {
                                BlockLocalFileAccess = false,
                                StopSlowScript = true
                            }
                        }
                    }
                };

                byte[] pdf = _converter.Convert(doc);

                if (pdf == null || pdf.Length == 0)
                {
                    return StatusCode(500, "Failed to generate PDF. Please try again.");
                }

                return File(pdf, "application/pdf", $"Quotation_{quotationId}_Base64.pdf");
            }
            catch (Exception ex)
            {
                // Log the exception
                // _logger.LogError(ex, "Error generating HTML to PDF for quotation {QuotationId}", quotationId);
                return StatusCode(500, "Error generating PDF. Please try again.");
            }
        }

        private async Task<string> RenderViewToStringAsync(string viewName, object model)
        {
            try
            {
                ViewData.Model = model;
                using (var writer = new StringWriter())
                {
                    var viewEngine = HttpContext.RequestServices.GetRequiredService<ICompositeViewEngine>();

                    // Create a temporary controller context for the Quotation controller
                    var quotationControllerContext = new ControllerContext()
                    {
                        HttpContext = ControllerContext.HttpContext,
                        RouteData = ControllerContext.RouteData,
                        ActionDescriptor = ControllerContext.ActionDescriptor
                    };

                    // Override the controller name to look in Quotation views
                    quotationControllerContext.RouteData.Values["controller"] = "Quotation";

                    ViewEngineResult viewResult;

                    if (viewName.StartsWith("~/"))
                    {
                        // Full path provided
                        viewResult = viewEngine.GetView("", viewName, false);
                    }
                    else
                    {
                        // Use the modified controller context to find the view in Quotation folder
                        viewResult = viewEngine.FindView(quotationControllerContext, viewName, false);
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
            }
            catch (Exception ex)
            {
                // _logger.LogError(ex, "Error rendering view to string: {ViewName}", viewName);
                throw;
            }
        }
    }
}