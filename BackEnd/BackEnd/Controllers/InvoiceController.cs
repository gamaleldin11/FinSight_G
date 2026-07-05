using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using BackEnd.DTOs.Commands;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using BackEnd.Services;
using Hangfire;

namespace BackEnd.Controllers
{
    [Authorize]
    [Route("api/invoices")]
    [Route("api/[controller]")]
    [ApiController]
    public class InvoiceController : ControllerBase
    {
        private readonly IInvoiceService _invoiceService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IBackgroundJobClient _backgroundJobs;

        public InvoiceController(IInvoiceService invoiceService, UserManager<ApplicationUser> userManager, IBackgroundJobClient backgroundJobs)
        {
            _invoiceService = invoiceService;
            _userManager = userManager;
            _backgroundJobs = backgroundJobs;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadInvoices(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No file was uploaded or file is empty.");
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Unauthorized();
            }

            if (user.CompanyId == null)
            {
                return BadRequest("The current user is not associated with any company.");
            }

            var command = new UploadInvoicesCommand
            {
                File = file,
                CompanyId = user.CompanyId.Value
            };

            // Unexpected failures bubble to the global exception handler (logged + ProblemDetails).
            var count = await _invoiceService.UploadInvoicesAsync(command, user.UserName ?? user.Email ?? "System");

            // Uploaded invoices (esp. paid ones that create cash transactions) change the forecast
            // inputs — regenerate it in the background so the dashboard chart reflects the new data.
            _backgroundJobs.Enqueue<ForecastingJob>(job => job.ExecuteAsync(user.CompanyId.Value));

            return Ok(new { Message = $"{count} invoices/bills imported successfully. Your forecast is being recalculated." });
        }

        /// <summary>
        /// [Jira Task: KAN-162 / US-10.2]
        /// Retrieves the list of invoices and bills associated with the currently authenticated user's company.
        /// Supports server-side paging with a maximum page size of 100.
        /// </summary>
        /// <param name="pageNumber">The requested page number (1-based).</param>
        /// <param name="pageSize">The requested page size (maximum 100).</param>
        /// <param name="status">Optional invoice status filter: Pending, Overdue, or Paid.</param>
        /// <returns>A paginated response containing InvoiceBillDTO items.</returns>
        [HttpGet]
        public async Task<IActionResult> GetInvoices([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 100, [FromQuery] string? status = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Unauthorized();
            }

            if (user.CompanyId == null)
            {
                return BadRequest("The current user is not associated with any company.");
            }

            if (pageNumber < 1) pageNumber = 1;
            pageSize = Math.Clamp(pageSize, 1, 100);

            if (!string.IsNullOrWhiteSpace(status))
            {
                status = status.Trim();
                if (!string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new { Error = "Invalid status filter. Use Pending, Overdue, or Paid." });
                }
            }

            var invoices = await _invoiceService.GetInvoicesByCompanyAsync(user.CompanyId.Value, pageNumber, pageSize, status);
            return Ok(invoices);
        }

        /// <summary>
        /// Marks the specified invoice or bill as paid, creates the transaction, and regenerates forecast metrics.
        /// </summary>
        /// <param name="id">The ID of the InvoiceBill to pay.</param>
        /// <returns>The updated InvoiceBillDTO.</returns>
        [HttpPost("{id}/mark-paid")]
        public async Task<IActionResult> MarkAsPaid(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Unauthorized();
            }

            if (user.CompanyId == null)
            {
                return BadRequest("The current user is not associated with any company.");
            }

            try
            {
                var result = await _invoiceService.MarkAsPaidAsync(id, user.CompanyId.Value, user.UserName ?? user.Email ?? "System");
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }
    }
}
