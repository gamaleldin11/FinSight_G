using System.Security.Claims;
using BackEnd.Context;
using BackEnd.DTOs.Commands;
using BackEnd.DTOs.Queries;
using BackEnd.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using BackEnd.Hubs;

namespace BackEnd.Controllers
{
    /// <summary>
    /// Handles customer support tickets.
    /// - Authenticated users (any role) can submit tickets.
    /// - Only Admins can list all tickets and respond to them.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SupportController : ControllerBase
    {
        private readonly FinSightContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHubContext<FinSightHub, IFinSightClient> _hubContext;

        public SupportController(
            FinSightContext context, 
            UserManager<ApplicationUser> userManager,
            IHubContext<FinSightHub, IFinSightClient> hubContext)
        {
            _context     = context;
            _userManager = userManager;
            _hubContext  = hubContext;
        }

        // ─────────────────────────────────────────────
        // POST /api/Support/tickets
        // Any authenticated user can submit a support ticket.
        // ─────────────────────────────────────────────
        [HttpPost("tickets")]
        public async Task<IActionResult> SubmitTicket([FromBody] SupportTicketDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var ticket = new SupportTicket
            {
                UserId                = userId,  // string? — nullable matches existing schema
                FullName              = dto.FullName,
                Email                 = dto.Email,
                Subject               = dto.Subject,
                Message               = dto.Message,
                RequestAdminPrivileges= dto.RequestAdminPrivileges,
                Status                = "Open",
                CreatedAt             = DateTime.UtcNow
            };

            await _context.SupportTickets.AddAsync(ticket);
            await _context.SaveChangesAsync();

            await _hubContext.Clients.All.ReceiveTicketUpdate();

            return Ok(new { message = "Your support ticket has been submitted successfully.", ticketId = ticket.Id });
        }

        // ─────────────────────────────────────────────
        // GET /api/Support/tickets  [Admin only]
        // ─────────────────────────────────────────────
        [HttpGet("tickets")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllTickets([FromQuery] string? status = null)
        {
            var query = _context.SupportTickets.AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(t => t.Status == status);

            var tickets = await query
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new SupportTicketResponseDTO
                {
                    Id                    = t.Id,
                    UserId                = t.UserId,
                    FullName              = t.FullName,
                    Email                 = t.Email,
                    Subject               = t.Subject,
                    Message               = t.Message,
                    RequestAdminPrivileges= t.RequestAdminPrivileges,
                    Status                = t.Status,
                    AdminResponse         = t.AdminResponse,
                    CreatedAt             = t.CreatedAt
                })
                .ToListAsync();

            return Ok(tickets);
        }

        // ─────────────────────────────────────────────
        // GET /api/Support/tickets/my
        // Users can see their own tickets.
        // ─────────────────────────────────────────────
        [HttpGet("tickets/my")]
        public async Task<IActionResult> GetMyTickets()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var tickets = await _context.SupportTickets
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new SupportTicketResponseDTO
                {
                    Id                    = t.Id,
                    UserId                = t.UserId,
                    FullName              = t.FullName,
                    Email                 = t.Email,
                    Subject               = t.Subject,
                    Message               = t.Message,
                    RequestAdminPrivileges= t.RequestAdminPrivileges,
                    Status                = t.Status,
                    AdminResponse         = t.AdminResponse,
                    CreatedAt             = t.CreatedAt
                })
                .ToListAsync();

            return Ok(tickets);
        }

        // ─────────────────────────────────────────────
        // PUT /api/Support/tickets/{id}/respond  [Admin only]
        // ─────────────────────────────────────────────
        [HttpPut("tickets/{id}/respond")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RespondToTicket(int id, [FromBody] AdminTicketResponseDTO dto)
        {
            var ticket = await _context.SupportTickets.FindAsync(id);
            if (ticket == null)
                return NotFound($"Ticket #{id} not found.");

            ticket.AdminResponse = dto.Response;
            ticket.Status        = dto.Status ?? "Resolved";

            await _context.SaveChangesAsync();
            await _hubContext.Clients.All.ReceiveTicketUpdate();
            return Ok(new { message = "Response saved.", ticketId = id, status = ticket.Status });
        }
    }

    // Inline DTO used only in SupportController
    public class AdminTicketResponseDTO
    {
        public string Response { get; set; } = string.Empty;
        public string? Status  { get; set; }
    }
}
