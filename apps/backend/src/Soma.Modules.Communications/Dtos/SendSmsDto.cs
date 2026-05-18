namespace Soma.Modules.Communications.Dtos;

public sealed record SendSmsDto(
    IReadOnlyList<string> Recipients,
    string TemplateCode,
    IReadOnlyDictionary<string, string> Placeholders);
