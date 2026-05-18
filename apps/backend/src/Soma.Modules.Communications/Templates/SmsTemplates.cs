namespace Soma.Modules.Communications.Templates;

// §19: SMS messages MUST come from templates declared here. Inline strings are
// rejected during code review. Templates take a placeholder dictionary so each
// caller knows exactly which variables they need to supply.
public static class SmsTemplates
{
    public const string FeesReminderCode = "fees.reminder";
    public const string FeesPaymentReceiptCode = "fees.receipt";
    public const string AttendanceAbsenceCode = "attendance.absence";
    public const string ExamResultsAvailableCode = "exams.results_available";

    private static readonly Dictionary<string, string> Bodies = new(StringComparer.OrdinalIgnoreCase)
    {
        [FeesReminderCode] =
            "Hello {{guardian}}, this is a fee reminder for {{student}}. Outstanding KES {{amount}}, due {{due_date}}. Pay via M-Pesa Paybill.",
        [FeesPaymentReceiptCode] =
            "Receipt: KES {{amount}} received for {{student}} on {{paid_at}}. Reference {{receipt_number}}. Thank you.",
        [AttendanceAbsenceCode] =
            "Hello {{guardian}}, {{student}} was marked absent on {{date}}. Reply to this message if this was unintentional.",
        [ExamResultsAvailableCode] =
            "Hello {{guardian}}, {{student}}'s {{exam_name}} report card is available. Log in at {{dashboard_url}} to view.",
    };

    public static bool IsKnown(string code) => Bodies.ContainsKey(code);

    public static string Render(string code, IReadOnlyDictionary<string, string> placeholders)
    {
        if (!Bodies.TryGetValue(code, out var body))
        {
            throw new ArgumentException($"Unknown SMS template '{code}'.", nameof(code));
        }

        foreach (var kvp in placeholders)
        {
            body = body.Replace("{{" + kvp.Key + "}}", kvp.Value, StringComparison.OrdinalIgnoreCase);
        }
        return body;
    }
}
