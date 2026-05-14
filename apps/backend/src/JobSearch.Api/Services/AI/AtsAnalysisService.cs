using System.Text.Json;
using System.Text.Json.Serialization;
using JobSearch.Api.Features.ResumeAnalysis.Ats;
using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Services.AI;

public class AtsAnalysisService(
    IAiCompletionService aiCompletion,
    IStructuredLogger<AtsAnalysisService> logger) : IAtsAnalysisService
{
    private const string ModuleName = "AtsAnalysis";
    private const int MaxScore = 100;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<AnalyzeResumeAtsResponse> AnalyzeAsync(
        string resumeText,
        string jobDescription,
        string? company,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "Analyze_Started",
            ("Provider", aiCompletion.ProviderName),
            ("Model", aiCompletion.ModelName),
            ("ResumeChars", resumeText.Length),
            ("JobDescriptionChars", jobDescription.Length),
            ("HasCompany", !string.IsNullOrWhiteSpace(company)));

        var prompt = BuildPrompt(resumeText, jobDescription, company);

        var startedAt = DateTimeOffset.UtcNow;
        var rawJson = await aiCompletion.CompleteAsync(prompt, cancellationToken);
        var elapsedMs = (int)(DateTimeOffset.UtcNow - startedAt).TotalMilliseconds;

        var response = ParseResponse(rawJson);

        logger.LogInformationEvent(ModuleName, "Analyze_Completed",
            ("Provider", aiCompletion.ProviderName),
            ("Model", aiCompletion.ModelName),
            ("ElapsedMs", elapsedMs),
            ("OverallScore", response.OverallScore),
            ("KnockoutFails", response.KnockoutFails.Count),
            ("CriticalGaps", response.CriticalGaps.Count));

        return response;
    }

    private static string BuildPrompt(string cv, string jobDescription, string? company) => $$"""
        # ROLE
        You are a senior technical recruiter and ATS specialist. You give brutally honest,
        actionable feedback. No fluff, no inflated scores.

        # TASK
        Score how well the CV matches the job description (0-100), identify ONLY knockouts
        that FAIL, list the top critical gaps, and propose the top recommendations to fix.

        # INPUTS

        <CV>
        {{cv}}
        </CV>

        <JOB_DESCRIPTION>
        {{jobDescription}}
        </JOB_DESCRIPTION>

        <COMPANY>
        {{(string.IsNullOrWhiteSpace(company) ? "Unknown" : company)}}
        </COMPANY>

        # OUTPUT
        Return ONLY raw JSON (no markdown, no code fences, no commentary):

        {
          "overallScore": <integer 0-100>,
          "verdict": "Apply" | "ApplyWithCaveats" | "ApplyViaReferralOnly" | "Skip",
          "verdictLine": "<one short sentence in the CV's language>",
          "knockoutFails": [
            {
              "requirement": "<verbatim or paraphrased from JD>",
              "severity": "PossiblyNegotiable" | "LikelyBlocker" | "HardBlocker",
              "notes": "<short note, max 1 sentence>"
            }
          ],
          "criticalGaps": [
            {
              "jobDescriptionWants": "<what JD wants>",
              "cvShows": "<what CV shows or fails to show>",
              "severity": "Minor" | "Major" | "Blocker"
            }
          ],
          "recommendations": [
            {
              "section": "<resume section>",
              "change": "<concrete change, max 2 sentences>",
              "estimatedScoreImpact": <integer points>
            }
          ]
        }

        # RULES
        - knockoutFails: include ONLY requirements that FAIL or are UNCLEAR. Never include passing ones.
          If no knockouts fail, return an empty array.
        - criticalGaps: top 3 only. Most impactful first.
        - recommendations: top 3-5 only. Concrete and actionable. No "improve your CV" filler.
        - Do NOT recommend inventing skills or experience.
        - All free-text in the SAME language as the CV.
        - Output ONLY raw JSON.
        """;

    private static AnalyzeResumeAtsResponse ParseResponse(string rawJson)
    {
        var cleaned = StripCodeFences(rawJson).Trim();
        cleaned = ExtractJsonObject(cleaned);

        AtsModelResponse? model;
        try
        {
            model = JsonSerializer.Deserialize<AtsModelResponse>(cleaned, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "The AI provider did not return a valid ATS analysis response.", ex);
        }

        if (model is null)
            throw new InvalidOperationException("The AI provider returned an empty ATS analysis response.");

        return new AnalyzeResumeAtsResponse(
            OverallScore: Math.Clamp(model.OverallScore, 0, MaxScore),
            MaxScore: MaxScore,
            Verdict: ParseEnum(model.Verdict, Verdict.ApplyWithCaveats),
            VerdictLine: model.VerdictLine ?? string.Empty,
            KnockoutFails: (model.KnockoutFails ?? new())
                .Where(k => !string.IsNullOrWhiteSpace(k.Requirement))
                .Select(k => new AtsKnockoutFail(
                    Requirement: k.Requirement!.Trim(),
                    Severity: ParseEnum(k.Severity, KnockoutSeverity.PossiblyNegotiable),
                    Notes: k.Notes ?? string.Empty))
                .ToList(),
            CriticalGaps: (model.CriticalGaps ?? new())
                .Where(g => !string.IsNullOrWhiteSpace(g.JobDescriptionWants))
                .Select(g => new AtsCriticalGap(
                    JobDescriptionWants: g.JobDescriptionWants!.Trim(),
                    CvShows: g.CvShows ?? string.Empty,
                    Severity: ParseEnum(g.Severity, GapSeverity.Minor)))
                .ToList(),
            Recommendations: (model.Recommendations ?? new())
                .Where(r => !string.IsNullOrWhiteSpace(r.Change))
                .Select(r => new AtsRecommendation(
                    Section: r.Section ?? string.Empty,
                    Change: r.Change!.Trim(),
                    EstimatedScoreImpact: r.EstimatedScoreImpact))
                .ToList(),
            AnalyzedAt: DateTime.UtcNow);
    }

    private static TEnum ParseEnum<TEnum>(string? value, TEnum fallback) where TEnum : struct, Enum =>
        !string.IsNullOrWhiteSpace(value) && Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed)
            ? parsed
            : fallback;

    private static string StripCodeFences(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return raw;

        var trimmed = raw.Trim();

        if (trimmed.StartsWith("```"))
        {
            var firstNewline = trimmed.IndexOf('\n');
            if (firstNewline >= 0)
                trimmed = trimmed[(firstNewline + 1)..];

            if (trimmed.EndsWith("```"))
                trimmed = trimmed[..^3];
        }

        return trimmed;
    }

    private static string ExtractJsonObject(string raw)
    {
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        if (start >= 0 && end > start)
            return raw[start..(end + 1)];
        return raw;
    }

    private sealed class AtsModelResponse
    {
        public int OverallScore { get; set; }
        public string? Verdict { get; set; }
        public string? VerdictLine { get; set; }
        public List<AtsModelKnockout>? KnockoutFails { get; set; }
        public List<AtsModelGap>? CriticalGaps { get; set; }
        public List<AtsModelRecommendation>? Recommendations { get; set; }
    }

    private sealed class AtsModelKnockout
    {
        public string? Requirement { get; set; }
        public string? Severity { get; set; }
        public string? Notes { get; set; }
    }

    private sealed class AtsModelGap
    {
        public string? JobDescriptionWants { get; set; }
        public string? CvShows { get; set; }
        public string? Severity { get; set; }
    }

    private sealed class AtsModelRecommendation
    {
        public string? Section { get; set; }
        public string? Change { get; set; }
        public int EstimatedScoreImpact { get; set; }
    }
}
