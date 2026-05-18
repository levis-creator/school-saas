using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Soma.Infrastructure.Academics;

// Minimal report card layout — schools customise via brand colour + logo later
// (Phase 14 platform admin / template editor).
public sealed class ReportCardDocument : IDocument
{
    private readonly ReportCardPayload _payload;

    public ReportCardDocument(ReportCardPayload payload)
    {
        _payload = payload;
    }

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(2, Unit.Centimetre);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(t => t.FontSize(11));

            page.Header().Column(col =>
            {
                col.Item().Text(_payload.SchoolName).FontSize(20).Bold();
                col.Item().Text("Report Card").FontSize(14);
                col.Item().PaddingTop(4).Text($"Exam: {_payload.ExamName}");
                col.Item().Text($"Term: {_payload.Term} • {_payload.AcademicYear}");
                col.Item().Text($"Student: {_payload.StudentName}");
                col.Item().Text($"Admission No: {_payload.AdmissionNumber}");
                col.Item().Text($"Class: {_payload.ClassName}");
            });

            page.Content().PaddingVertical(12).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);
                    c.RelativeColumn(1);
                    c.RelativeColumn(1);
                    c.RelativeColumn(1);
                    c.RelativeColumn(1);
                });

                table.Header(h =>
                {
                    h.Cell().Text("Subject").Bold();
                    h.Cell().AlignRight().Text("Score").Bold();
                    h.Cell().AlignRight().Text("Out of").Bold();
                    h.Cell().AlignRight().Text("Grade").Bold();
                    h.Cell().AlignRight().Text("Position").Bold();
                });

                foreach (var row in _payload.Subjects)
                {
                    table.Cell().Text(row.Subject);
                    table.Cell().AlignRight().Text(row.Score.ToString("0.##"));
                    table.Cell().AlignRight().Text(row.MaxScore.ToString("0.##"));
                    table.Cell().AlignRight().Text(row.Grade ?? "—");
                    table.Cell().AlignRight().Text(row.Position?.ToString() ?? "—");
                }

                table.Cell().ColumnSpan(1).PaddingTop(8).Text("Total").Bold();
                table.Cell().AlignRight().PaddingTop(8).Text(_payload.TotalScore.ToString("0.##")).Bold();
                table.Cell().AlignRight().PaddingTop(8).Text(_payload.TotalMaxScore.ToString("0.##")).Bold();
                table.Cell().AlignRight().PaddingTop(8).Text(_payload.OverallGrade ?? "—").Bold();
                table.Cell().AlignRight().PaddingTop(8).Text(_payload.MeanScorePercentage.ToString("0.0") + "%").Bold();
            });

            page.Footer().AlignCenter().Text($"Generated {_payload.GeneratedAt:u}").FontSize(9);
        });
    }
}

public sealed record ReportCardPayload(
    string SchoolName,
    string ExamName,
    string AcademicYear,
    string Term,
    string StudentName,
    string AdmissionNumber,
    string ClassName,
    IReadOnlyList<ReportCardSubjectRow> Subjects,
    decimal TotalScore,
    decimal TotalMaxScore,
    decimal MeanScorePercentage,
    string? OverallGrade,
    DateTimeOffset GeneratedAt);

public sealed record ReportCardSubjectRow(
    string Subject,
    decimal Score,
    decimal MaxScore,
    string? Grade,
    int? Position);
