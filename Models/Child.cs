using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace Child_Registration_and_Vaccination_Management_System.Models
{
    [Table("Children")]
    public class Child
    {
        [Key]
        [MaxLength(20)]
        public string UVID { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public DateTime DOB { get; set; }

        [Required]
        [MaxLength(10)]
        public string Gender { get; set; } = string.Empty;

        public decimal? BirthWeight { get; set; }
        public decimal? BirthHeight { get; set; }

        [Required]
        [MaxLength(50)]
        public string PHMArea { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string MotherName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? FatherName { get; set; }

        [MaxLength(15)]
        public string? ContactNumber { get; set; }

        [MaxLength(100)]
        public string? Email { get; set; }

        [MaxLength(255)]
        public string? ResidentialAddress { get; set; }

        public string? SpecialComments { get; set; }
        public DateTime? RegisteredDate { get; set; }

        // Foreign Key Linking back to the User table
        [Required]
        public int UserID { get; set; }
    }
}