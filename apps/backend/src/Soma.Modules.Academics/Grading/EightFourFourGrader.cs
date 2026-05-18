namespace Soma.Modules.Academics.Grading;

// 8-4-4 grading bands per Kenyan KCSE conventions:
//   80-100 = A,  75-79 = A-,  70-74 = B+,  65-69 = B,  60-64 = B-,
//   55-59 = C+, 50-54 = C,   45-49 = C-,  40-44 = D+, 35-39 = D,
//   30-34 = D-, 0-29 = E.
//
// Score is expressed as percentage of MaxScore so the same grader works for
// exams with different total marks.
public static class EightFourFourGrader
{
    public static string Grade(decimal score, decimal maxScore)
    {
        if (maxScore <= 0)
        {
            return "—";
        }
        var pct = score / maxScore * 100m;
        return pct switch
        {
            >= 80m => "A",
            >= 75m => "A-",
            >= 70m => "B+",
            >= 65m => "B",
            >= 60m => "B-",
            >= 55m => "C+",
            >= 50m => "C",
            >= 45m => "C-",
            >= 40m => "D+",
            >= 35m => "D",
            >= 30m => "D-",
            _      => "E",
        };
    }
}
