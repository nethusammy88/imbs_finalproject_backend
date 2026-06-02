using Child_Registration_and_Vaccination_Management_System.Models;
using Microsoft.EntityFrameworkCore;

namespace Child_Registration_and_Vaccination_Management_System.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // These properties allow you to query your tables
        public DbSet<User> Users { get; set; }
        public DbSet<Child> Children { get; set; }
        public DbSet<Midwife> Midwives { get; set; }
        public DbSet<ClinicalRecord> ClinicalRecords { get; set; }
        public DbSet<SystemSetting> SystemSettings { get; set; }
        public DbSet<VaccinationRecord> VaccinationRecords { get; set; }
    }
}