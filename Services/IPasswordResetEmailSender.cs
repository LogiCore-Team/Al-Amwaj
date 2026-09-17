namespace AlAmwaj.Services;

public interface IPasswordResetEmailSender
{
    Task SendResetLinkAsync(string email, string resetUrl, CancellationToken cancellationToken = default);
}
