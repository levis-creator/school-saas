using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;

namespace Soma.Infrastructure.Pdf;

public static class PdfSetup
{
    public static IServiceCollection AddSomaPdf(this IServiceCollection services)
    {
        // QuestPDF community license is free for revenue under USD 1M/year.
        // Switch to LicenseType.Professional once we cross that threshold.
        QuestPDF.Settings.License = LicenseType.Community;
        return services;
    }
}
