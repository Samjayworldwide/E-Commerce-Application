using E_CommerceApplication.Infrastructure.Models;

namespace E_CommerceApplication.Infrastructure.EmailInfrastructure.Interface;

public interface IEmailService
{
    Task SendEmailAsync(EmailDetails emailDetails);
}