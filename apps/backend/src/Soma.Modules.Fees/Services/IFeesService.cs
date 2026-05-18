using Soma.Common.Dtos;
using Soma.Modules.Fees.Dtos;

namespace Soma.Modules.Fees.Services;

public interface IFeesService
{
    Task<FeeStructureResponseDto> CreateStructureAsync(CreateFeeStructureDto request, CancellationToken ct = default);

    Task<PaginatedResponse<FeeStructureResponseDto>> ListStructuresAsync(PaginationDto pagination, CancellationToken ct = default);

    Task<FeeStructureResponseDto?> GetStructureAsync(Guid id, CancellationToken ct = default);

    Task<FeeAssignmentResponseDto> AssignAsync(AssignFeeDto request, CancellationToken ct = default);

    Task<FeeAssignmentResponseDto?> GetAssignmentAsync(Guid id, CancellationToken ct = default);

    Task<MpesaInitiationResponseDto> InitiateMpesaAsync(Guid assignmentId, InitiateMpesaDto request, CancellationToken ct = default);
}
