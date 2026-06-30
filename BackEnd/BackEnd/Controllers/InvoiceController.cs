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

        public InvoiceController(IInvoiceService invoiceService, UserManager<ApplicationUser> userManager)
        {
            _invoiceService = invoiceService;
            _userManager = userManager;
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

            try
            {
                var count = await _invoiceService.UploadInvoicesAsync(command, user.UserName ?? user.Email ?? "System");
                return Ok(new { Message = $"{count} invoices/bills imported successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { Error = ex.Message });
            }
        }

        /// <summary>
        /// [Jira Task: KAN-162 / US-10.2]
        /// Retrieves the list of invoices and bills associated with the currently authenticated user's company.
        /// Projects them to light-weight DTOs for visual representation in the FrontEnd dashboard.
        /// </summary>
        /// <returns>A list of InvoiceBillDTO items.</returns>
        [HttpGet]
        public async Task<IActionResult> GetInvoices()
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
                var invoices = await _invoiceService.GetInvoicesByCompanyAsync(user.CompanyId.Value);
                return Ok(invoices);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { Error = ex.Message });
            }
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
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { Error = ex.Message });
            }
        }
    }
}
