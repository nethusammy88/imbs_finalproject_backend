using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Child_Registration_and_Vaccination_Management_System.Models
{
    // Important: Your SQL script named this table "Midwife" (singular)
    [Table("Midwife")]
    public class Midwife
    {
        [Key]
        [MaxLength(50)]
        public string EmployeeID { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? PHMArea { get; set; }

        public string? ContactNumber { get; set; }

        [MaxLength(100)]
        public string? Email { get; set; }

        public int? UserID { get; set; }

        public string? ProfileImage { get; set; }
    }
}