using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Dtos;
using Soma.Common.Exceptions;
using Soma.Common.Utils;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Fees.Dtos;
using Soma.Modules.Fees.Entities;
using Soma.Modules.Fees.Mpesa;
using Soma.Modules.Fees.Services;

namespace Soma.Infrastructure.Fees;

public sealed class FeesService : IFeesService
{
    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly IClock _clock;
    private readonly IDarajaClient _daraja;
    private readonly IAuditService _audit;

    public FeesService(
        SomaDbContext db,
        ICurrentSchool currentSchool,
        IClock clock,
        IDarajaClient daraja,
        IAuditService audit)
    {
        _db = db;
        _currentSchool = currentSchool;
        _clock = clock;
        _daraja = daraja;
        _audit = audit;
    }

    public async Task<FeeStructureResponseDto> CreateStructureAsync(CreateFeeStructureDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var schoolId = _currentSchool.Id;
        var total = request.Items.Sum(i => i.AmountKes);

        var structure = new FeeStructure
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            Name = request.Name,
            AcademicYear = request.AcademicYear,
            TotalKes = total,
            IsActive = true,
        };
        _db.FeeStructures.Add(structure);

        var items = request.Items.Select(i => new FeeStructureItem
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            FeeStructureId = structure.Id,
            Name = i.Name,
            AmountKes = i.AmountKes,
        }).ToList();
        _db.FeeStructureItems.AddRange(items);

        await _db.SaveChangesAsync(ct);
        return FeeStructureResponseDto.From(structure, items);
    }

    public async Task<PaginatedResponse<FeeStructureResponseDto>> ListStructuresAsync(PaginationDto pagination, CancellationToken ct = default)
    {
        EnsureTenant();
        var page = Math.Max(1, pagination.Page);
        var size = Math.Clamp(pagination.PageSize, 1, 200);

        var total = await _db.FeeStructures.CountAsync(ct);
        var structures = await _db.FeeStructures
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(ct);

        var structureIds = structures.Select(s => s.Id).ToList();
        var items = await _db.FeeStructureItems
            .Where(i => structureIds.Contains(i.FeeStructureId))
            .ToListAsync(ct);

        var grouped = items.ToLookup(i => i.FeeStructureId);
        var dtos = structures
            .Select(s => FeeStructureResponseDto.From(s, grouped[s.Id]))
            .ToList();

        return new PaginatedResponse<FeeStructureResponseDto>(dtos, page, size, total);
    }

    public async Task<FeeStructureResponseDto?> GetStructureAsync(Guid id, CancellationToken ct = default)
    {
        EnsureTenant();
        var s = await _db.FeeStructures.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (s is null)
        {
            return null;
        }
        var items = await _db.FeeStructureItems
            .Where(i => i.FeeStructureId == id)
            .ToListAsync(ct);
        return FeeStructureResponseDto.From(s, items);
    }

    public async Task<FeeAssignmentResponseDto> AssignAsync(AssignFeeDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var schoolId = _currentSchool.Id;

        var structure = await _db.FeeStructures.FirstOrDefaultAsync(s => s.Id == request.FeeStructureId, ct)
            ?? throw new NotFoundException("fee_structure_not_found", "Fee structure not found.");

        var alreadyAssigned = await _db.FeeAssignments
            .AnyAsync(a => a.StudentId == request.StudentId
                            && a.FeeStructureId == request.FeeStructureId
                            && a.Status != FeeAssignmentStatus.Cancelled, ct);
        if (alreadyAssigned)
        {
            throw new ConflictException("Student already has this fee structure assigned.");
        }

        var assignment = new FeeAssignment
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            StudentId = request.StudentId,
            FeeStructureId = request.FeeStructureId,
            TotalKes = structure.TotalKes,
            PaidKes = 0m,
            Status = FeeAssignmentStatus.Outstanding,
            DueDate = request.DueDate,
        };
        _db.FeeAssignments.Add(assignment);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(nameof(FeeAssignment), assignment.Id.ToString(),
            AuditAction.BusinessEvent, "fee.assigned", ct: ct);

        return FeeAssignmentResponseDto.From(assignment);
    }

    public async Task<FeeAssignmentResponseDto?> GetAssignmentAsync(Guid id, CancellationToken ct = default)
    {
        EnsureTenant();
        var a = await _db.FeeAssignments.FirstOrDefaultAsync(x => x.Id == id, ct);
        return a is null ? null : FeeAssignmentResponseDto.From(a);
    }

    public async Task<MpesaInitiationResponseDto> InitiateMpesaAsync(Guid assignmentId, InitiateMpesaDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var schoolId = _currentSchool.Id;

        var assignment = await _db.FeeAssignments.FirstOrDefaultAsync(a => a.Id == assignmentId, ct)
            ?? throw new NotFoundException("fee_assignment_not_found", "Fee assignment not found.");

        if (assignment.OutstandingKes <= 0)
        {
            throw new ConflictException("This fee assignment has no outstanding balance.");
        }

        var amount = Math.Min(request.AmountKes, assignment.OutstandingKes);
        if (amount <= 0)
        {
            throw new DomainException("invalid_amount", "Amount must be greater than zero.");
        }

        var phone = KenyanPhone.Normalize(request.PhoneNumber)
            ?? throw new DomainException("invalid_phone", "Phone number is not a valid Kenyan number.");

        // Phone normalised at the boundary per §19.
        var response = await _daraja.StkPushAsync(new StkPushRequest(
            SchoolId: schoolId,
            PhoneNumber: phone,
            AmountKes: amount,
            AccountReference: assignment.Id.ToString("N").Substring(0, 12),
            Description: $"Soma fee payment {assignmentId.ToString("N").Substring(0, 8)}"),
            ct);

        _db.MpesaCheckoutRequests.Add(new MpesaCheckoutRequest
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            FeeAssignmentId = assignmentId,
            CheckoutRequestId = response.CheckoutRequestId,
            MerchantRequestId = response.MerchantRequestId,
            PhoneNumber = phone,
            AmountKes = amount,
            Status = MpesaCheckoutStatus.Initiated,
        });
        await _db.SaveChangesAsync(ct);

        return new MpesaInitiationResponseDto(
            response.CheckoutRequestId,
            response.MerchantRequestId,
            "Initiated");
    }

    private void EnsureTenant()
    {
        if (!_currentSchool.IsResolved)
        {
            throw new DomainException("no_tenant", "No school is in scope for this request.");
        }
    }
}
