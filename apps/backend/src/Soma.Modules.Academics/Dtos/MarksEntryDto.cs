namespace Soma.Modules.Academics.Dtos;

public sealed record MarksEntryDto(IReadOnlyList<MarkEntryItemDto> Marks);

public sealed record MarkEntryItemDto(
    Guid StudentId,
    string Subject,
    decimal Score,
    decimal MaxScore);
