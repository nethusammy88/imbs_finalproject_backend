using Child_Registration_and_Vaccination_Management_System.Data;
using Child_Registration_and_Vaccination_Management_System.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;

namespace Child_Registration_and_Vaccination_Management_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // Requires login for the whole controller, but specific roles are defined below
    public class MidwifeController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public MidwifeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // --- 1. Fetch Midwife List (Admin & Staff Only) ---
        [HttpGet("list")]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> GetMidwifeList()
        {
            var midwives = await _context.Midwives
                .Select(m => new {
                    employeeID = m.EmployeeID,
                    fullName = m.FullName,
                    phmArea = m.PHMArea,
                    contactNumber = m.ContactNumber,
                    email = m.Email
                })
                .ToListAsync();

            return Ok(midwives);
        }

        // --- 2. Delete Midwife (Admin Only) ---
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteMidwife(string id)
        {
            // Transaction ensures both Midwife profile AND Login User are deleted safely
            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var midwife = await _context.Midwives.FirstOrDefaultAsync(m => m.EmployeeID == id);
                if (midwife == null)
                {
                    return NotFound(new { message = "Midwife record not found." });
                }

                // Find the associated Login Account
                var user = await _context.Users.FirstOrDefaultAsync(u => u.UserID == midwife.UserID);

                // Delete the Midwife profile
                _context.Midwives.Remove(midwife);

                // Delete the User login credentials
                if (user != null)
                {
                    _context.Users.Remove(user);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Midwife and associated user account deleted successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"Delete Error: {ex.InnerException?.Message ?? ex.Message}");
                return StatusCode(500, new { message = "An error occurred while deleting the record." });
            }
        }

        // --- 3. Get Next ID (Admin Only) ---
        [HttpGet("next-id")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetNextEmployeeId()
        {
            var latestMidwife = await _context.Midwives.OrderByDescending(m => m.EmployeeID).FirstOrDefaultAsync();
            if (latestMidwife == null || !latestMidwife.EmployeeID.StartsWith("MW2026"))
                return Ok(new { nextId = "MW2026001" });

            string numericPart = latestMidwife.EmployeeID.Replace("MW2026", "");
            if (int.TryParse(numericPart, out int lastNumber))
                return Ok(new { nextId = $"MW2026{(lastNumber + 1).ToString("D3")}" });

            return Ok(new { nextId = "MW2026001" });
        }

        // --- 4. Register Midwife (Admin Only) ---
        [HttpPost("register")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RegisterMidwife([FromBody] MidwifeRegistrationRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.EmployeeID)) return BadRequest(new { message = "Invalid registration data." });

            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var existingMidwife = await _context.Midwives.FirstOrDefaultAsync(m => m.EmployeeID == request.EmployeeID);
                if (existingMidwife != null) return StatusCode(StatusCodes.Status409Conflict, new { message = "Employee ID taken.", requireNewId = true });

                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email || u.Username == request.EmployeeID);
                if (existingUser != null) return BadRequest(new { message = "User with this Email or Employee ID already exists." });

                var newUser = new User { Username = request.EmployeeID, Password = request.Password, Role = "Midwife", Email = request.Email, CreatedAt = DateTime.UtcNow };
                _context.Users.Add(newUser);
                await _context.SaveChangesAsync();

                var newMidwife = new Midwife { EmployeeID = request.EmployeeID, FullName = request.FullName, PHMArea = request.PhmArea, ContactNumber = request.ContactNumber, Email = request.Email, UserID = newUser.UserID, ProfileImage = request.ProfileImage };
                _context.Midwives.Add(newMidwife);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
                return Ok(new { message = "Registered successfully!" });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "Server error." });
            }
        }

        // --- Fetch Profile with Photo ---
        [HttpGet("profile/{id}")]
        [Authorize]
        public async Task<IActionResult> GetMidwifeProfile(string id)
        {
            var midwife = await _context.Midwives.FirstOrDefaultAsync(m => m.EmployeeID == id);
            if (midwife == null) return NotFound(new { message = "Midwife not found." });

            // Return the full object including the base64 string
            return Ok(midwife);
        }

        [HttpPut("update/{id}")]
        [Authorize]
        public async Task<IActionResult> UpdateMidwife(string id, [FromBody] MidwifeUpdateRequest request)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var username = User.Identity?.Name;

            var midwife = await _context.Midwives.FirstOrDefaultAsync(m => m.EmployeeID == id);
            if (midwife == null) return NotFound();

            // 1. Admin: Can change FullName, PHMArea, Email, Contact, AND Photo
            if (role == "Admin")
            {
                midwife.FullName = request.FullName;
                midwife.PHMArea = request.PhmArea;
                midwife.Email = request.Email;
                midwife.ContactNumber = request.ContactNumber;
                if (!string.IsNullOrEmpty(request.ProfileImage)) midwife.ProfileImage = request.ProfileImage;
            }
            // 2. Midwife (Self): Can change ContactNumber AND Photo
            else if (role == "Midwife" && username == id)
            {
                midwife.ContactNumber = request.ContactNumber;
                if (!string.IsNullOrEmpty(request.ProfileImage)) midwife.ProfileImage = request.ProfileImage;
            }
            // 3. Staff: NO EDITING ALLOWED
            else
            {
                return Forbid("Staff members do not have permission to edit midwife profiles.");
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Profile updated successfully." });
        }
    }

    // Add Request DTO
    public class MidwifeRegistrationRequest
    {
        public string EmployeeID { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string PhmArea { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? ProfileImage { get; set; }
    }

    // Update Request DTO
    public class MidwifeUpdateRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string PhmArea { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string ProfileImage {  get; set; } = string.Empty;
    }
}