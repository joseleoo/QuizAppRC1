namespace QuizApp.Api.Domain;

/// <summary>
/// Maps a score percentage to the short performance message shown in the API result
/// and in the completion email. Bands are applied to the rounded percentage.
/// </summary>
public sealed class PerformanceMessageFactory
{
    public const int ExcellentThreshold = 90;
    public const int GreatThreshold = 70;
    public const int PassThreshold = 50;

    public string ForPercentage(int percentage)
    {
        if (percentage >= ExcellentThreshold)
        {
            return "Excellent!";
        }

        if (percentage >= GreatThreshold)
        {
            return "Great!";
        }

        if (percentage >= PassThreshold)
        {
            return "Passed";
        }

        return "Needs work";
    }
}
