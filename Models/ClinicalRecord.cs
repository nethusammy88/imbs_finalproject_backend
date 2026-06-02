using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Child_Registration_and_Vaccination_Management_System.Models
{
    [Table("ClinicalRecords")]
    public class ClinicalRecord
    {
        [Key]
        public int RecordID { get; set; }

        [Required]
        [MaxLength(20)]
        public string UVID { get; set; } = string.Empty;

        [Required]
        public int AgeMonths { get; set; }

        [Required]
        public decimal Weight { get; set; }

        [Required]
        public decimal Height { get; set; }

        [MaxLength(255)]
        public string? Comments { get; set; }

        public DateTime RecordedDate { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string EnteredBy { get; set; } = string.Empty;
    }
}