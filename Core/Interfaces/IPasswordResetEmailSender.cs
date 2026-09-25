namespace AlAmwaj.Core.Interfaces;

public interface IPasswordResetEmailSender
{
    Task SendResetLinkAsync(string email, string resetUrl, CancellationToken cancellationToken = default);
}

