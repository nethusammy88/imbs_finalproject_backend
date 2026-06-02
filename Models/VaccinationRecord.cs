using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Child_Registration_and_Vaccination_Management_System.Models
{
    [Table("VaccinationRecords")]
    public class VaccinationRecord
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string UVID { get; set; } = string.Empty;
        [Required]
        public string VaccineName { get; set; } = string.Empty;
        [Required]
        public DateTime ScheduledDate { get; set; }
        [Required]
        public string Status { get; set; } = "Pending";
        public string? Comments { get; set; }
        public DateTime? DateGiven { get; set; }
        public DateTime? NextDueDate { get; set; }
        public string? Remarks { get; set; }
        public string Time { get; set; }
    }
}