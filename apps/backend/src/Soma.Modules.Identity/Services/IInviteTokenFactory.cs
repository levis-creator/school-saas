namespace Soma.Modules.Identity.Services;

public readonly record struct InviteToken(string Raw, string Hash);

// Shared between self-serve onboarding and platform-admin onboarding so both
// flows store identically-shaped EmailVerificationTokenHash values.
public interface IInviteTokenFactory
{
    InviteToken Create();

    string Hash(string raw);
}
