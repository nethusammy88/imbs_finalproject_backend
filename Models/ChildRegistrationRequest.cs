namespace Child_Registration_and_Vaccination_Management_System.Models
{
    // This perfectly matches the 'backendPayload' sent from RegisterChild.jsx
    public class ChildRegistrationRequest
    {
        public string Uvid { get; set; } = string.Empty;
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
        public string Password { get; set; } = string.Empty;
    }
}