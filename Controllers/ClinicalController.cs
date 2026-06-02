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
    [Authorize(Roles = "Admin,Midwife,Staff")] // Prevents Parents from entering fake clinical data
    public class ClinicalController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ClinicalController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost("update")]
        public async Task<IActionResult> UpdateClinicalData([FromBody] ClinicalUpdateRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Uvid))
            {
                return BadRequest(new { message = "Invalid clinical data submitted." });
            }

            // Verify the child exists
            var child = await _context.Children.FirstOrDefaultAsync(c => c.UVID == request.Uvid);
            if (child == null)
            {
                return NotFound(new { message = $"Child with UVID {request.Uvid} not found in system." });
            }

            var username = User.Identity?.Name ?? "Unknown";

            using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                // 1. Save Growth/Physical Metrics
                var clinicalRecord = new ClinicalRecord
                {
                    UVID = request.Uvid,
                    AgeMonths = request.AgeMonths,
                    Weight = request.Weight,
                    Height = request.Height,
                    Comments = request.Allergies,
                    RecordedDate = DateTime.UtcNow,
                    EnteredBy = username
                };

                _context.ClinicalRecords.Add(clinicalRecord);

                // 2. Process Vaccination Data (if provided in the form)
                if (!string.IsNullOrWhiteSpace(request.VaccineName))
                {
                    DateTime actualDateGiven = DateTime.UtcNow; // Default fallback

                    if (DateTime.TryParse(request.DateGiven, out DateTime parsedDate))
                    {
                        actualDateGiven = parsedDate;
                    }
                    else if (DateTime.TryParse(request.MissedDate, out DateTime parsedMissed))
                    {
                        actualDateGiven = parsedMissed; // Mark it on the day they came in late
                    }

                    DateTime? nextDate = null;
                    if (DateTime.TryParse(request.NextVaccineDate, out DateTime parsedNext))
                    {
                        nextDate = parsedNext;
                    }

                    var vaccineRecord = new VaccinationRecord
                    {
                        UVID = request.Uvid,
                        VaccineName = request.VaccineName,
                        DateGiven = actualDateGiven,
                        NextDueDate = nextDate,
                        Remarks = !string.IsNullOrEmpty(request.MissedDate) ? $"Delayed/Missed orig schedule. {request.Allergies}" : request.Allergies
                    };

                    _context.VaccinationRecords.Add(vaccineRecord);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Clinical records and growth metrics updated successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"Clinical Update Error: {ex.InnerException?.Message ?? ex.Message}");
                return StatusCode(500, new { message = "A server error occurred while saving records." });
            }
        }
    }

    // DTO matching the React Frontend payload
    public class ClinicalUpdateRequest
    {
        public string Uvid { get; set; } = string.Empty;
        public int AgeMonths { get; set; }
        public decimal Weight { get; set; }
        public decimal Height { get; set; }
        public string? VaccineName { get; set; }
        public string? DateGiven { get; set; }
        public string? NextVaccineDate { get; set; }
        public string? MissedDate { get; set; }
        public string? Allergies { get; set; }
    }
}