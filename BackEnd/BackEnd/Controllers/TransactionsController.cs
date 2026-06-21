using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using BackEnd.DTOs.Commands;
using BackEnd.Models;
using BackEnd.Services;
using Microsoft.AspNetCore.Authorization;

namespace BackEnd.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionsController : ControllerBase
    {
        private readonly ITransactionService _transactionService;
        private readonly UserManager<ApplicationUser> _userManager;

        public TransactionsController(
            ITransactionService transactionService,
            UserManager<ApplicationUser> userManager)
        {
            _transactionService = transactionService;
            _userManager = userManager;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadTransactions([FromForm] IFormFile file)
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

            var command = new UploadTransactionsCommand
            {
                File = file,
                CompanyId = user.CompanyId.Value
            };

            try
            {
                var count = await _transactionService.UploadTransactionsAsync(
                    command,
                    user.UserName ?? user.Email ?? "System"
                );

                return Ok(new
                {
                    Message = $"{count} transactions imported successfully."
                });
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
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest("The current user is not associated with any company.");

            var transactions = await _transactionService.GetTransactionsByCompanyAsync(user.CompanyId.Value);

            return Ok(transactions);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTransaction(int id, [FromBody] UpdateTransactionDto dto)
        {
            if (dto == null)
                return BadRequest("Invalid transaction data.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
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
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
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
    }
}


/*
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using BackEnd.DTOs.Commands;
using BackEnd.Services;

namespace BackEnd.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionsController : ControllerBase
    {
        private readonly ITransactionService _transactionService;

        public TransactionsController(ITransactionService transactionService)
        {
            _transactionService = transactionService;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadTransactions(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No file was uploaded or file is empty.");
            }

            var command = new UploadTransactionsCommand
            {
                File = file,
                CompanyId = 4
            };

            try
            {
                var count = await _transactionService.UploadTransactionsAsync(command, "TestUser");

                return Ok(new
                {
                    Success = true,
                    ImportedCount = count,
                    Message = $"{count} transactions imported successfully."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    Success = false,
                    Error = ex.Message
                });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetTransactions()
        {
            try
            {
                var transactions = await _transactionService.GetTransactionsByCompanyAsync(4);
                return Ok(transactions);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    Success = false,
                    Error = ex.Message
                });
            }
        }

        // =========================
        // UPDATE TRANSACTION
        // =========================
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTransaction(int id, [FromBody] UpdateTransactionDto dto)
        {
            try
            {
                var updated = await _transactionService.UpdateTransactionAsync(id, dto, "TestUser");

                if (!updated)
                {
                    return NotFound(new
                    {
                        Success = false,
                        Message = "Transaction not found."
                    });
                }

                return Ok(new
                {
                    Success = true,
                    Message = "Transaction updated successfully."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    Success = false,
                    Error = ex.Message
                });
            }
        }

        // =========================
        // DELETE TRANSACTION
        // =========================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTransaction(int id)
        {
            try
            {
                var deleted = await _transactionService.DeleteTransactionAsync(id);

                if (!deleted)
                {
                    return NotFound(new
                    {
                        Success = false,
                        Message = "Transaction not found."
                    });
                }

                return Ok(new
                {
                    Success = true,
                    Message = "Transaction deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    Success = false,
                    Error = ex.Message
                });
            }
        }
    }
}
*/

/*
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using BackEnd.DTOs.Commands;
using BackEnd.Models;
using BackEnd.Services;

namespace BackEnd.Controllers
{
    //[Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionsController : ControllerBase
    {
        private readonly ITransactionService _transactionService;
        private readonly UserManager<ApplicationUser> _userManager;

        public TransactionsController(
            ITransactionService transactionService,
            UserManager<ApplicationUser> userManager)
        {
            _transactionService = transactionService;
            _userManager = userManager;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadTransactions(IFormFile file)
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

            var command = new UploadTransactionsCommand
            {
                File = file,
                CompanyId = user.CompanyId.Value
            };

            try
            {
                var count = await _transactionService.UploadTransactionsAsync(
                    command,
                    user.UserName ?? user.Email ?? "System"
                );

                return Ok(new
                {
                    Message = $"{count} transactions imported successfully."
                });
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
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest("The current user is not associated with any company.");

            var transactions =
                await _transactionService.GetTransactionsByCompanyAsync(user.CompanyId.Value);

            return Ok(transactions);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTransaction(int id, [FromBody] UpdateTransactionCommand command)
        {
            if (command == null)
                return BadRequest("Invalid request body.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest("The current user is not associated with any company.");

            try
            {
                var updated = await _transactionService.UpdateTransactionAsync(
                    id,
                    command,
                    user.CompanyId.Value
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
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Unauthorized();

            if (user.CompanyId == null)
                return BadRequest("The current user is not associated with any company.");

            try
            {
                var deleted = await _transactionService.DeleteTransactionAsync(id, user.CompanyId.Value);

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
    }
}*/
