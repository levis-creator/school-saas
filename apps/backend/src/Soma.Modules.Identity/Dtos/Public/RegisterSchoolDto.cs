namespace Soma.Modules.Identity.Dtos.Public;

public sealed record RegisterSchoolDto(
    string Subdomain,
    string SchoolName,
    string OwnerEmail,
    string OwnerFirstName,
    string OwnerLastName,
    string OwnerPassword);
