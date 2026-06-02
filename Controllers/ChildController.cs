using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Child_Registration_and_Vaccination_Management_System.Data;
using Child_Registration_and_Vaccination_Management_System.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Data;

namespace Child_Registration_and_Vaccination_Management_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChildController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ChildController(ApplicationDbContext context)
        {
            _context = context;
        }

        // --- NEW: Fetch Child Profile with Real Vaccination Data ---
        [HttpGet("profile/{uvid}")]
        [Authorize] // Any logged-in user can attempt this, but we filter inside
        public async Task<IActionResult> GetChildProfile(string uvid)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var username = User.Identity?.Name;

            // SECURITY: If the user is a Parent, their Username MUST match the requested UVID
            if (role == "Parent" && username != uvid)
            {
                return Forbid(); // Blocks parents from guessing other UVIDs
            }

            var child = await _context.Children.FirstOrDefaultAsync(c => c.UVID == uvid);
            if (child == null)
            {
                return NotFound(new { message = "Child record not found." });
            }

            // SECURITY: If Midwife, verify the child is in her area (Optional strictness)
            if (role == "Midwife")
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
                var midwife = await _context.Midwives.FirstOrDefaultAsync(m => m.UserID == user!.UserID);
                if (midwife != null && child.PHMArea != midwife.PHMArea)
                {
                    return Forbid(); // Midwife trying to view outside her area
                }
            }

            // Fetch actual vaccination history from the database
            var vaccines = await _context.VaccinationRecords
                .Where(v => v.UVID == uvid)
                .OrderByDescending(v => v.DateGiven)
                .ToListAsync();

            // Find the closest upcoming vaccine (if any exist in the future)
            var upcoming = await _context.VaccinationRecords
                .Where(v => v.UVID == uvid && v.NextDueDate != null && v.NextDueDate > DateTime.UtcNow)
                .OrderBy(v => v.NextDueDate)
                .FirstOrDefaultAsync();

            // Structure the exact JSON payload the React frontend expects
            var response = new
            {
                uvid = child.UVID,
                fullName = child.FullName,
                dob = child.DOB.ToString("yyyy-MM-dd"),
                gender = child.Gender,
                allergies = string.IsNullOrEmpty(child.SpecialComments) ? "None" : child.SpecialComments,

                vaccinationHistory = vaccines.Select(v => new
                {
                    vaccineName = v.VaccineName,
                    date = v.DateGiven.ToString(),
                    status = "Completed"
                }),

                nextVaccine = upcoming != null ? new
                {
                    name = upcoming.VaccineName + " (Next Dose)",
                    date = upcoming.NextDueDate?.ToString("yyyy.MM.dd")
                } : null
            };

            return Ok(response);
        }

        // --- Keep your existing Endpoints Below (`list`, `next-uvid`, `register`) ---

        [HttpGet("list")]
        [Authorize(Roles = "Admin,Staff,Midwife")]
        public async Task<IActionResult> GetChildList()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var username = User.Identity?.Name;

            if (role == "Admin" || role == "Staff")
            {
                var allChildren = await _context.Children.Select(c => new
                {
                    uvid = c.UVID,
                    fullName = c.FullName,
                    phmArea = c.PHMArea,
                    motherName = c.MotherName,
                    contactNumber = c.ContactNumber
                }).ToListAsync();
                return Ok(allChildren);
            }
            else if (role == "Midwife")
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
                if (user == null) return Unauthorized();

                var midwife = await _context.Midwives.FirstOrDefaultAsync(m => m.UserID == user.UserID);
                if (midwife == null || string.IsNullOrEmpty(midwife.PHMArea)) return Ok(new List<object>());

                var areaChildren = await _context.Children.Where(c => c.PHMArea == midwife.PHMArea)
                    .Select(c => new
                    {
                        uvid = c.UVID,
                        fullName = c.FullName,
                        phmArea = c.PHMArea,
                        motherName = c.MotherName,
                        contactNumber = c.ContactNumber
                    }).ToListAsync();
                return Ok(areaChildren);
            }
            return Forbid();
        }

        [HttpGet("next-uvid")]
        public async Task<IActionResult> GetNextUvid()
        {
            var latestChild = await _context.Children.OrderByDescending(c => c.UVID).FirstOrDefaultAsync();
            if (latestChild == null || !latestChild.UVID.StartsWith("UVID2026")) return Ok(new { nextUvid = "UVID2026001" });

            string numericPart = latestChild.UVID.Replace("UVID2026", "");
            if (int.TryParse(numericPart, out int lastNumber)) return Ok(new { nextUvid = $"UVID2026{(lastNumber + 1).ToString("D3")}" });

            return Ok(new { nextUvid = "UVID2026001" });
        }

        [HttpPost("register")]
        public async Task<IActionResult> RegisterChild([FromBody] ChildRegistrationRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Uvid)) return BadRequest(new { message = "Invalid data." });

            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var existingChild = await _context.Children.FirstOrDefaultAsync(c => c.UVID == request.Uvid);
                if (existingChild != null) return StatusCode(StatusCodes.Status409Conflict, new { message = "UVID taken.", requireNewId = true });

                var newUser = new User { Username = request.Uvid, Password = request.Password, Role = "Parent", Email = request.Email ?? "N/A", CreatedAt = DateTime.UtcNow };
                _context.Users.Add(newUser);
                await _context.SaveChangesAsync();

                var newChild = new Child
                {
                    UVID = request.Uvid,
                    FullName = request.FullName,
                    DOB = request.Dob,
                    Gender = request.Gender,
                    BirthWeight = request.BirthWeight,
                    BirthHeight = request.BirthHeight,
                    MotherName = request.MotherName,
                    FatherName = request.FatherName,
                    PHMArea = request.PhmArea,
                    ContactNumber = request.ContactNumber,
                    Email = request.Email,
                    ResidentialAddress = request.ResidentialAddress,
                    SpecialComments = request.SpecialComments,
                    RegisteredDate = DateTime.UtcNow,
                    UserID = newUser.UserID
                };
                _context.Children.Add(newChild);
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

        // --- NEW: Fetch Full Raw Data for Editing ---
        [HttpGet("detail/{uvid}")]
        [Authorize(Roles = "Admin")] // Strictly Admin only
        public async Task<IActionResult> GetChildDetailForEdit(string uvid)
        {
            var child = await _context.Children.FirstOrDefaultAsync(c => c.UVID == uvid);
            if (child == null)
            {
                return NotFound(new { message = "Child record not found." });
            }

            return Ok(child); // Returns the exact raw DB object to populate the React form
        }

        // --- NEW: Update Existing Child Record ---
        [HttpPut("edit/{uvid}")]
        [Authorize(Roles = "Admin")] // Strictly Admin only
        public async Task<IActionResult> EditChild(string uvid, [FromBody] EditChildRequest request)
        {
            if (request == null)
            {
                return BadRequest(new { message = "Invalid update data." });
            }

            var child = await _context.Children.FirstOrDefaultAsync(c => c.UVID == uvid);
            if (child == null)
            {
                return NotFound(new { message = "Child record not found in the database." });
            }

            try
            {
                // Update the fields
                child.FullName = request.FullName;
                child.DOB = request.Dob;
                child.Gender = request.Gender;
                child.BirthWeight = request.BirthWeight;
                child.BirthHeight = request.BirthHeight;
                child.MotherName = request.MotherName;
                child.FatherName = request.FatherName;
                child.PHMArea = request.PhmArea;
                child.ContactNumber = request.ContactNumber;
                child.Email = request.Email;
                child.ResidentialAddress = request.ResidentialAddress;
                child.SpecialComments = request.SpecialComments;

                // Save changes to the database
                await _context.SaveChangesAsync();

                return Ok(new { message = "Child record updated successfully!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Edit Error: {ex.InnerException?.Message ?? ex.Message}");
                return StatusCode(500, new { message = "An error occurred while updating the database." });
            }
        }

        public class EditChildRequest
        {
            public string FullName { get; set; } = string.Empty;
            public DateTime Dob { get; set; }
            public string Gender { get; set; } = string.Empty;
            public decimal BirthWeight { get; set; }
            public decimal BirthHeight { get; set; }
            public string MotherName { get; set; } = string.Empty;
            public string? FatherName { get; set; }
            public string PhmArea { get; set; } = string.Empty;
            public string ContactNumber { get; set; } = string.Empty;
            public string? Email { get; set; }
            public string? ResidentialAddress { get; set; }
            public string? SpecialComments { get; set; }
        }
    }
}