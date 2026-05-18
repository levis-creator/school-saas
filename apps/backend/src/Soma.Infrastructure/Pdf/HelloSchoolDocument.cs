using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Soma.Infrastructure.Pdf;

// Smoke-test PDF used to verify the QuestPDF pipeline end-to-end before any
// real document (report cards, statements) is built on top.
public sealed class HelloSchoolDocument : IDocument
{
    private readonly string _schoolName;

    public HelloSchoolDocument(string schoolName)
    {
        _schoolName = schoolName;
    }

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(2, Unit.Centimetre);
            page.PageColor(Colors.White);
            page.Content().Column(col =>
            {
                col.Item().Text($"Hello, {_schoolName}")
                    .FontSize(32)
                    .Bold();
                col.Item().Text("Soma backend — QuestPDF smoke test")
                    .FontSize(12);
            });
        });
    }
}
