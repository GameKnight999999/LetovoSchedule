using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using LetovoSchedule.Data;

namespace LetovoSchedule.Components.Account;

// Remove the "else if (EmailSender is IdentityNoOpEmailSender)" block from RegisterConfirmation.razor after updating with a real implementation.
internal sealed class IdentityNoOpEmailSender : IEmailSender<ApplicationUser>
{
    private readonly IEmailSender emailSender = new NoOpEmailSender();

    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink) =>
        emailSender.SendEmailAsync(email, "Подтверждение email", $"Подтвердите аккаунт по ссылке: <a href='{confirmationLink}'>подтвердить</a>. Если вы не запрашивали это письмо, проигнорируйте его.");

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        emailSender.SendEmailAsync(email, "Сброс пароля", $"Сбросьте пароль по ссылке: <a href='{resetLink}'>сбросить</a>. Если вы не запрашивали сброс, проигнорируйте письмо.");

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) =>
        emailSender.SendEmailAsync(email, "Сброс пароля", $"Сбросьте пароль с помощью кода: {resetCode}. Если вы не запрашивали сброс, проигнорируйте письмо.");
}
