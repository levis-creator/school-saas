namespace Soma.Common.Permissions;

public static class SomaPermissions
{
    // Users / identity
    public const string UsersRead    = "users.read";
    public const string UsersWrite   = "users.write";
    public const string UsersInvite  = "users.invite";
    public const string UsersDelete  = "users.delete";

    // Students
    public const string StudentsRead   = "students.read";
    public const string StudentsWrite  = "students.write";
    public const string StudentsDelete = "students.delete";
    public const string StudentsImport = "students.import";
    public const string StudentsExport = "students.export";

    // Scoped student reads — narrow the data, not just the gate. A holder of
    // students.read.own sees only the student record linked to their own user
    // account; students.read.children sees only students they're a guardian of;
    // students.read (unscoped) sees the full roster. See IStudentDataScope.
    public const string StudentsReadOwn      = "students.read.own";
    public const string StudentsReadChildren = "students.read.children";

    // Fees / M-Pesa
    public const string FeesRead       = "fees.read";
    public const string FeesWrite      = "fees.write";
    public const string MpesaInitiate  = "fees.mpesa.initiate";

    // Academics
    public const string MarksWrite          = "marks.write";
    public const string ReportCardsGenerate = "report_cards.generate";

    // Attendance / timetable
    public const string AttendanceWrite = "attendance.write";
    public const string TimetableWrite  = "timetable.write";

    // Communications
    public const string CommsSendSms = "comms.send_sms";

    // Analytics / audit
    public const string AnalyticsRead = "analytics.read";
    public const string AuditRead     = "audit.read";

    // Settings
    public const string SettingsWrite = "settings.write";
}
