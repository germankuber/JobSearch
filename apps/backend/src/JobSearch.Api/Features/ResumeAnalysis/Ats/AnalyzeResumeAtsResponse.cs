namespace JobSearch.Api.Features.ResumeAnalysis.Ats;

public enum KnockoutSeverity
{
    PossiblyNegotiable,
    LikelyBlocker,
    HardBlocker
}

public enum GapSeverity
{
    Minor,
    Major,
    Blocker
}

public enum Verdict
{
    Apply,
    ApplyWithCaveats,
    ApplyViaReferralOnly,
    Skip
}

public record AtsKnockoutFail(
    string Requirement,
    KnockoutSeverity Severity,
    string Notes);

public record AtsCriticalGap(
    string JobDescriptionWants,
    string CvShows,
    GapSeverity Severity);

public record AtsRecommendation(
    string Section,
    string Change,
    int EstimatedScoreImpact);

public record AnalyzeResumeAtsResponse(
    int OverallScore,
    int MaxScore,
    Verdict Verdict,
    string VerdictLine,
    IReadOnlyList<AtsKnockoutFail> KnockoutFails,
    IReadOnlyList<AtsCriticalGap> CriticalGaps,
    IReadOnlyList<AtsRecommendation> Recommendations,
    DateTime AnalyzedAt);
