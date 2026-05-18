using Microsoft.Extensions.Logging;
using Soma.Common.Email;

namespace Soma.Infrastructure.Email;

// Stub email sender for dev/test that logs messages instead of sending. The
// real Resend integration lands with Phase 11 (Communications).
public sealed class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "[email] to={ToEmail} subject={Subject}",
            message.ToEmail,
            message.Subject);
        return Task.CompletedTask;
    }
}
