namespace Child_Registration_and_Vaccination_Management_System.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string message);
    }
}