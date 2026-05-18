using Microsoft.EntityFrameworkCore;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

public sealed class PlatformMeService : IPlatformMeService
{
    private readonly PlatformDbContext _db;

    public PlatformMeService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<PlatformMeProfile?> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        return await _db.PlatformUsers
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new PlatformMeProfile(u.Email, u.FirstName, u.LastName))
            .FirstOrDefaultAsync(ct);
    }
}
