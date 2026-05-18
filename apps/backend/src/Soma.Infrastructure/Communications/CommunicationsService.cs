using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Common.Utils;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Communications.Dtos;
using Soma.Modules.Communications.Entities;
using Soma.Modules.Communications.Services;
using Soma.Modules.Communications.Sms;
using Soma.Modules.Communications.Templates;

namespace Soma.Infrastructure.Communications;

public sealed class CommunicationsService : ICommunicationsService
{
    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly ISmsClient _sms;
    private readonly IClock _clock;
    private readonly ILogger<CommunicationsService> _logger;

    public CommunicationsService(
        SomaDbContext db,
        ICurrentSchool currentSchool,
        ISmsClient sms,
        IClock clock,
        ILogger<CommunicationsService> logger)
    {
        _db = db;
        _currentSchool = currentSchool;
        _sms = sms;
        _clock = clock;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SmsMessageDto>> SendBulkSmsAsync(SendSmsDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        if (!SmsTemplates.IsKnown(request.TemplateCode))
        {
            throw new DomainException("unknown_template",
                $"SMS template '{request.TemplateCode}' is not registered. Add it to SmsTemplates first.");
        }

        var body = SmsTemplates.Render(request.TemplateCode, request.Placeholders);
        var schoolId = _currentSchool.Id;
        var now = _clock.UtcNow;

        // Send sequentially for predictability in tests; production routes
        // through Hangfire (BackgroundJob.Enqueue) for fanout.
        var messages = new List<SmsMessage>();
        foreach (var raw in request.Recipients.Distinct())
        {
            var normalised = KenyanPhone.Normalize(raw);
            if (normalised is null)
            {
                _logger.LogWarning("Skipping invalid recipient '{Raw}'", raw);
                continue;
            }

            var msg = new SmsMessage
            {
                Id = Guid.CreateVersion7(),
                SchoolId = schoolId,
                Recipient = normalised,
                TemplateCode = request.TemplateCode,
                Body = body,
                Status = SmsStatus.Queued,
                Provider = _sms.ProviderName,
                CreatedAt = now,
            };
            _db.SmsMessages.Add(msg);
            messages.Add(msg);
        }

        if (messages.Count == 0)
        {
            return Array.Empty<SmsMessageDto>();
        }

        await _db.SaveChangesAsync(ct);

        // Dispatch — would be a Hangfire job in production.
        foreach (var msg in messages)
        {
            var result = await _sms.SendAsync(new SmsSendRequest(schoolId, msg.Recipient, msg.Body), ct);
            if (result.Accepted)
            {
                msg.Status = SmsStatus.Sent;
                msg.ProviderMessageId = result.ProviderMessageId;
                msg.SentAt = _clock.UtcNow;
            }
            else
            {
                msg.Status = SmsStatus.Failed;
                msg.FailureReason = result.FailureReason;
            }
        }
        await _db.SaveChangesAsync(ct);

        return messages.Select(SmsMessageDto.From).ToList();
    }

    public async Task<IReadOnlyList<SmsMessageDto>> ListSmsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        EnsureTenant();
        var p = Math.Max(1, page);
        var s = Math.Clamp(pageSize, 1, 200);
        var rows = await _db.SmsMessages
            .OrderByDescending(m => m.CreatedAt)
            .Skip((p - 1) * s).Take(s)
            .ToListAsync(ct);
        return rows.Select(SmsMessageDto.From).ToList();
    }

    public async Task HandleDeliveryReportAsync(DeliveryReportDto report, CancellationToken ct = default)
    {
        // No JWT, no tenant — lookup by provider id, bypass tenant filter.
        var msg = await _db.SmsMessages
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.ProviderMessageId == report.Id, ct);

        if (msg is null)
        {
            _logger.LogWarning("Unmatched SMS delivery report for {ProviderMessageId}", report.Id);
            return;
        }

        // Idempotent — terminal states don't get overwritten by duplicate reports.
        if (msg.Status is SmsStatus.Delivered or SmsStatus.Failed or SmsStatus.Rejected)
        {
            return;
        }

        msg.Status = report.Status switch
        {
            "Success" => SmsStatus.Delivered,
            "Failed"  => SmsStatus.Failed,
            "Rejected"=> SmsStatus.Rejected,
            _         => SmsStatus.Sent,
        };
        msg.DeliveredAt = report.DeliveredAt ?? _clock.UtcNow;
        msg.FailureReason = report.FailureReason;
        await _db.SaveChangesAsync(ct);
    }

    private void EnsureTenant()
    {
        if (!_currentSchool.IsResolved)
        {
            throw new DomainException("no_tenant", "No school is in scope for this request.");
        }
    }
}
