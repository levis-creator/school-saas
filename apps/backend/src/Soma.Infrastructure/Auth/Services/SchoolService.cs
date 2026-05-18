using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Infrastructure.Storage;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Identity.Dtos.Schools;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

public sealed class SchoolService : ISchoolService
{
    private static readonly Dictionary<string, string> AllowedLogoTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/png"] = ".png",
        ["image/jpeg"] = ".jpg",
        ["image/webp"] = ".webp",
    };

    private const long MaxLogoBytes = 2 * 1024 * 1024; // 2 MB

    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly IStorageService _storage;
    private readonly IAuditService _audit;

    public SchoolService(
        SomaDbContext db,
        ICurrentSchool currentSchool,
        IStorageService storage,
        IAuditService audit)
    {
        _db = db;
        _currentSchool = currentSchool;
        _storage = storage;
        _audit = audit;
    }

    public async Task<SchoolResponseDto> GetCurrentAsync(CancellationToken ct = default)
    {
        var school = await LoadCurrentSchoolAsync(ct);
        return SchoolResponseDto.From(school);
    }

    public async Task<SchoolResponseDto> UpdateLogoAsync(LogoUpload upload, CancellationToken ct = default)
    {
        var school = await LoadCurrentSchoolAsync(ct);

        if (!AllowedLogoTypes.TryGetValue(upload.ContentType, out var extension))
        {
            throw new DomainException("invalid_content_type",
                $"Unsupported content type '{upload.ContentType}'. Allowed: {string.Join(", ", AllowedLogoTypes.Keys)}.");
        }

        var actualExtension = Path.GetExtension(upload.FileName).ToLowerInvariant();
        if (!string.IsNullOrEmpty(actualExtension) && !actualExtension.Equals(extension, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("mime_extension_mismatch",
                $"Extension '{actualExtension}' does not match content type '{upload.ContentType}'.");
        }

        if (upload.Content.CanSeek && upload.Content.Length > MaxLogoBytes)
        {
            throw new DomainException("file_too_large", $"Logo must be ≤ {MaxLogoBytes / 1024} KB.");
        }

        var previousLogoUrl = school.LogoUrl;

        var key = $"logos/{school.Id}/{Guid.CreateVersion7()}{extension}";
        await _storage.UploadAsync(new StorageUpload(key, upload.Content, upload.ContentType), ct);

        var publicUrl = await _storage.GetPublicUrlAsync(key, ct);
        school.LogoUrl = publicUrl;
        await _db.SaveChangesAsync(ct);

        // Delete the previous logo only after the new one is persisted to avoid
        // leaving the school without a logo on partial failure.
        if (!string.IsNullOrEmpty(previousLogoUrl))
        {
            var previousKey = ExtractKey(previousLogoUrl);
            if (previousKey is not null)
            {
                await _storage.DeleteAsync(previousKey, ct);
            }
        }

        await _audit.LogAsync(
            entityType: nameof(School),
            entityId: school.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "school.logo.uploaded",
            beforeJson: null,
            afterJson: $"{{\"logo_url\":\"{publicUrl}\"}}",
            ct: ct);

        return SchoolResponseDto.From(school);
    }

    private async Task<School> LoadCurrentSchoolAsync(CancellationToken ct)
    {
        if (!_currentSchool.IsResolved)
        {
            throw new NotFoundException("school_not_resolved", "No school is in scope for this request.");
        }

        return await _db.Schools
            .FirstOrDefaultAsync(s => s.Id == _currentSchool.Id, ct)
            ?? throw new NotFoundException("school_not_found", "Current school not found.");
    }

    // Storage keys are encoded into public URLs; extract the relative key so
    // we can ask the storage service to delete the file directly.
    private static string? ExtractKey(string url)
    {
        const string marker = "/logos/";
        var index = url.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        return index < 0 ? null : url[(index + 1)..];
    }
}
