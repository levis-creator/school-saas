using Soma.Common.Permissions;

namespace Soma.Modules.Fees.Permissions;

public static class FeesPermissions
{
    public const string Read           = SomaPermissions.FeesRead;
    public const string Write          = SomaPermissions.FeesWrite;
    public const string MpesaInitiate  = SomaPermissions.MpesaInitiate;
}
