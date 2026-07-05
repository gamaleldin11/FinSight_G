using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using BackEnd.DTOs.Commands;
using BackEnd.Models;
using BackEnd.Services;
using Hangfire;

namespace BackEnd.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionsController : ControllerBase
    {
        private readonly ITransactionService _transactionService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IBackgroundJobClient _backgroundJobs;

        public TransactionsController(
            ITransactionService transactionService,
            UserManager<ApplicationUser> userManager,
            IBackgroundJobClient backgroundJobs)
        {
            _transactionService = transactionService;
            _userManager = userManager;
            _backgroundJobs = backgroundJobs;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadTransactions([FromForm] UploadTransactionsCommand command)
        {
            if (command.File == null || command.File.Length == 0)
            {
                return BadRequest(new { Message = "No file was uploaded or file is empty." });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest(new { Message = "The current user is not associated with any company." });

            // force company from logged-in user, not from frontend
            command.CompanyId = user.CompanyId.Value;

            try
            {
                var count = await _transactionService.UploadTransactionsAsync(
                    command,
                    user.UserName ?? user.Email ?? "System"
                );

                // Uploaded data changes the company's cash history, so regenerate the forecast
                // that powers the dashboard chart. Runs in the background (Hangfire) so the upload
                // response returns immediately and isn't blocked by Nixtla/LangFlow.
                _backgroundJobs.Enqueue<ForecastingJob>(job => job.ExecuteAsync(command.CompanyId));

                return Ok(new
                {
                    Message = $"{count} transactions imported successfully. Your forecast is being recalculated.",
                    Count = count
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { Error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetTransactions()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest(new { Message = "The current user is not associated with any company." });

            var transactions = await _transactionService.GetTransactionsByCompanyAsync(user.CompanyId.Value);
            return Ok(transactions);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTransaction(int id, [FromBody] UpdateTransactionDto dto)
        {
            if (dto == null)
                return BadRequest(new { Message = "Invalid transaction data." });

            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            try
            {
                var updated = await _transactionService.UpdateTransactionAsync(
                    id,
                    dto,
                    user.UserName ?? user.Email ?? "System"
                );

                if (!updated)
                    return NotFound(new { Message = "Transaction not found." });

                return Ok(new { Message = "Transaction updated successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { Error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTransaction(int id)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            try
            {
                var deleted = await _transactionService.DeleteTransactionAsync(
                    id,
                    user.UserName ?? user.Email ?? "System"
                );

                if (!deleted)
                    return NotFound(new { Message = "Transaction not found." });

                return Ok(new { Message = "Transaction deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { Error = ex.Message });
            }
        }

        private async Task<ApplicationUser?> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _userManager.FindByIdAsync(userId);
        }
    }
}
