using System.ComponentModel.DataAnnotations;

namespace Child_Registration_and_Vaccination_Management_System.Models
{
    public class SystemSetting
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Category { get; set; } 

        [Required]
        [MaxLength(100)]
        public string Value { get; set; }   
    }
}