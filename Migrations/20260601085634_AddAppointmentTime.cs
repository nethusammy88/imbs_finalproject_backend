using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Child_Registration_and_Vaccination_Management_System.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Time",
                table: "VaccinationRecords",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Time",
                table: "VaccinationRecords");
        }
    }
}
