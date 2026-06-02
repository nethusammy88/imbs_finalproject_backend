using Child_Registration_and_Vaccination_Management_System.Data;
using Child_Registration_and_Vaccination_Management_System.Models;
using Child_Registration_and_Vaccination_Management_System.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Child_Registration_and_Vaccination_Management_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class VaccinationController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        // Inject Database Context and Email Service
        public VaccinationController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // --- 1. Fetch Eligible Children ---
        [HttpGet("eligible-children")]
        public async Task<IActionResult> GetEligibleChildren([FromQuery] string ageGroup, [FromQuery] string phmArea)
        {
            try
            {
                var eligibleChildren = await _context.Children
                    .Where(c => c.PHMArea == phmArea)
                    .Select(c => new { uvid = c.UVID }) // Map directly to match frontend 'uvid' property
                    .ToListAsync();

                return Ok(eligibleChildren);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching eligible children.", error = ex.Message });
            }
        }

        // --- 2. Schedule Vaccination ---
        [HttpPost("schedule")]
        public async Task<IActionResult> ScheduleVaccination([FromBody] ScheduleRequest request)
        {
            // Validate payload
            if (request.Uvids == null || !request.Uvids.Any())
            {
                return BadRequest(new { message = "No eligible children selected." });
            }

            try
            {
                var recordsToSave = new List<VaccinationRecord>();

                // Prepare records for bulk insert
                foreach (var uvid in request.Uvids)
                {
                    var newRecord = new VaccinationRecord
                    {
                        UVID = uvid,
                        VaccineName = request.Vaccine,
                        ScheduledDate = request.Date,
                        Time = request.Time,
                        Status = "Pending"
                    };

                    recordsToSave.Add(newRecord);
                }

                // 1. Save records to the database
                _context.VaccinationRecords.AddRange(recordsToSave);
                await _context.SaveChangesAsync();

                // 2. Dispatch email notifications to parents
                foreach (var uvid in request.Uvids)
                {
                    var child = await _context.Children.FirstOrDefaultAsync(c => c.UVID == uvid);

                    // Proceed only if the child has a valid parent email
                    if (child != null && !string.IsNullOrEmpty(child.Email))
                    {
                        string subject = "Vaccination Appointment Scheduled";
                        string message = $@"
                                         <div style='font-family: Arial, sans-serif; color: #002d5f; line-height: 1.6; max-width: 600px; margin: auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 10px;'>
                                         <h2 style='color: #0056b3; text-align: center; font-size: 18px;'>
                                         Vaccination Notification<br>එන්නත්කරණ දැනුම්දීම<br>தடுப்பூசி அறிவிப்பு
                                         </h2>
                                         <p><b>Dear Parent,</b></p>
                                         <p>Your child <b>{child.FullName}</b> has a scheduled appointment for the <b>{request.Vaccine}</b> vaccine.</p>
                                         <ul style='list-style-type: none; padding-left: 0;'>
                                         <li>📅 <b>Date:</b> {request.Date.ToString("yyyy-MM-dd")}</li>
                                         <li>⏰ <b>Time:</b> {request.Time}</li>
                                         </ul>
                                         <p>Please ensure you visit the hospital on time.</p>
                                         <p>Thank you,<br><b>Homagama Base Hospital</b></p>

                                         <hr style='border: 1px solid #ccc; margin: 20px 0;'>
                                         <p><b>හිතවත් දෙමාපියනි,</b></p>
                                         <p>ඔබේ දරුවා වන <b>{child.FullName}</b> හට <b>{request.Vaccine}</b> එන්නත ලබා දීම සඳහා දිනයක් සහ වේලාවක් වෙන් කර ඇත.</p>
                                         <ul style='list-style-type: none; padding-left: 0;'>
                                         <li>📅 <b>දිනය:</b> {request.Date.ToString("yyyy-MM-dd")}</li>
                                         <li>⏰ <b>වේලාව:</b> {request.Time}</li>
                                         </ul>
                                         <p>කරුණාකර නියමිත වේලාවට රෝහල වෙත පැමිණීමට කටයුතු කරන්න.</p>
                                         <p>ස්තූතියි,<br><b>හෝමාගම මූලික රෝහල</b></p>

                                         <hr style='border: 1px solid #ccc; margin: 25px 0;'>

                                         <p><b>அன்பான பெற்றோரே,</b></p>
                                         <p>உங்கள் குழந்தை <b>{child.FullName}</b> க்கு <b>{request.Vaccine}</b> தடுப்பூசி வழங்க திகதியும் நேரமும் ஒதுக்கப்பட்டுள்ளது.</p>
                                         <ul style='list-style-type: none; padding-left: 0;'>
                                         <li>📅 <b>திகதி:</b> {request.Date.ToString("yyyy-MM-dd")}</li>
                                         <li>⏰ <b>நேரம்:</b> {request.Time}</li>
                                         </ul>
                                         <p>குறித்த நேரத்தில் மருத்துவமனைக்கு சமூகமளிக்குமாறு கேட்டுக்கொள்கிறோம்.</p>
                                         <p>நன்றி,<br><b>ஹோமாகம ஆதார மருத்துவமனை</b></p>
                                         </div>";

                        await _emailService.SendEmailAsync(child.Email, subject, message);
                    }
                }

                return Ok(new { message = "Schedule saved & notifications dispatched successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while saving the schedule.", error = ex.Message });
            }
        }
    }

    // --- DTO (Data Transfer Object) ---
    public class ScheduleRequest
    {
        public List<string> Uvids { get; set; } = new List<string>();
        public string AgeGroup { get; set; } = string.Empty;
        public string Vaccine { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string Time { get; set; }
    }
}