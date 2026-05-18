namespace Soma.Modules.Platform.Dtos;

// Symmetric with SuspendSchoolDto — a reason is mandatory so the audit trail
// (captured by AuditInterceptor) has the *why* and not just the *what*.
public sealed record SuspendSubscriptionDto(string Reason);

public sealed record CancelSubscriptionDto(string Reason);
