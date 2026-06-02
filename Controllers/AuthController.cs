using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Child_Registration_and_Vaccination_Management_System.Data; // Ensure this matches your DbContext namespace

namespace Child_Registration_and_Vaccination_Management_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;

        // Inject both the Database Context and Configuration (for JWT secrets)
        public AuthController(ApplicationDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // 1. Validate the incoming request model
            if (request == null || string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest(new { message = "Username and password are required." });
            }

            // 2. Query the actual Users table in MS SQL
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == request.Username);

            // 3. Validate user and password 
            // ⚠️ NOTE: Currently doing direct string comparison since DB defaults to "1234". 
            // In production, this MUST use BCrypt or ASP.NET PasswordHasher!
            if (user == null || user.Password != request.Password)
            {
                return Unauthorized(new { message = "Invalid Username or Password!" });
            }

            // 4. Fetch Role-specific details (FullName and PHMArea for the frontend context)
            string fullName = user.Role + " User";
            string? phmArea = null;

            if (user.Role == "Parent")
            {
                var child = await _context.Children.FirstOrDefaultAsync(c => c.UserID == user.UserID);
                if (child != null)
                {
                    fullName = child.FullName;
                    phmArea = child.PHMArea;
                }
            }
            else if (user.Role == "Midwife")
            {
                // Ensure your DbContext has a DbSet<Midwife> Midwives
                var midwife = await _context.Midwives.FirstOrDefaultAsync(m => m.UserID == user.UserID);
                if (midwife != null)
                {
                    fullName = midwife.FullName;
                    phmArea = midwife.PHMArea;
                }
            }

            // 5. Generate the valid JWT Token
            var tokenString = GenerateJwtToken(user.Username, user.Role);

            // 6. Return the exact payload expected by login.jsx
            return Ok(new
            {
                token = tokenString,
                username = user.Username,
                fullName = fullName,
                role = user.Role,
                phmArea = phmArea,
                message = "Login successful!"
            });
        }

        // Helper method to generate the JWT Token
        private string GenerateJwtToken(string username, string role)
        {
            var jwtSettings = _config.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, username),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, role)
            };

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}