namespace Soma.Modules.Platform.Entities;

// Drives the colour + icon of the banner. Stored as a string in Postgres (per
// §19 of prompt.md: "Enums stored as strings (HasConversion<string>())").
public enum AnnouncementSeverity
{
    Info,
    Warning,
    Error,
}
