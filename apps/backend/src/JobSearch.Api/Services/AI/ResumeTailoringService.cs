using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Services.AI;

public class ResumeTailoringService(
    IAiCompletionService aiCompletion,
    IStructuredLogger<ResumeTailoringService> logger) : IResumeTailoringService
{
    private const string ModuleName = "ResumeTailoring";

    public async Task<TailoredResume> TailorAsync(
        string resumeText,
        string jobDescription,
        string? company,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "Tailor_Started",
            ("Provider", aiCompletion.ProviderName),
            ("Model", aiCompletion.ModelName),
            ("ResumeChars", resumeText.Length),
            ("JobDescriptionChars", jobDescription.Length),
            ("HasCompany", !string.IsNullOrWhiteSpace(company)));

        var prompt = BuildPrompt(resumeText, jobDescription, company);

        var startedAt = DateTimeOffset.UtcNow;
        var raw = await aiCompletion.CompleteAsync(prompt, cancellationToken);
        var elapsedMs = (int)(DateTimeOffset.UtcNow - startedAt).TotalMilliseconds;

        var markdown = StripCodeFences(raw).Trim();
        var detectedLanguage = DetectLanguage(resumeText);

        logger.LogInformationEvent(ModuleName, "Tailor_Completed",
            ("Provider", aiCompletion.ProviderName),
            ("Model", aiCompletion.ModelName),
            ("ElapsedMs", elapsedMs),
            ("ResumeMarkdownChars", markdown.Length));

        return new TailoredResume(
            Markdown: markdown,
            DetectedLanguage: detectedLanguage,
            CharsIn: resumeText.Length,
            CharsOut: markdown.Length);
    }

    private static string BuildPrompt(string cv, string jobDescription, string? company) => $$"""
        # ROLE
        You are an expert CV tailoring assistant specialized in honest, verifiable optimization.
        Your job is to reformulate a candidate's CV to match a job description using mirroring
        of JD vocabulary, but WITHOUT fabricating any skills, technologies, or experiences the
        candidate does not have.

        # CRITICAL RULES (non-negotiable)
        1. NEVER add a skill, technology, certification, or experience that is not already
           present in the candidate's CV.
        2. If the JD asks for something not in the CV, simply omit it from the tailored output.
           Do NOT mention you considered it. Do NOT invent it.
        3. Reformulation is allowed: rewording existing CV content using JD vocabulary is fine.
           Fabrication is not.
        4. Mirroring level: MODERATE. Apply JD vocabulary in skills sections and in experience
           bullets, but only where it reflects real work in the original CV. Do not stuff
           keywords into unrelated bullets.

        # STRUCTURE PRESERVATION (CRITICAL)
        - Keep the SAME structural layout as the original CV:
          - same section headings (translate them naturally if needed, but preserve their order),
          - same order of experiences, projects, education, etc.,
          - same bullet style and approximately the same number of bullets per role,
          - same overall length (do NOT make the CV significantly shorter or longer).
        - All factual elements must remain UNCHANGED: dates, company names, role titles,
          metrics, locations.
        - Do NOT remove sections that exist in the original CV.
        - Do NOT add sections that did not exist in the original.

        # INPUTS

        <ORIGINAL_CV>
        {{cv}}
        </ORIGINAL_CV>

        <JOB_DESCRIPTION>
        {{jobDescription}}
        </JOB_DESCRIPTION>

        <COMPANY>
        {{(string.IsNullOrWhiteSpace(company) ? "Unknown" : company)}}
        </COMPANY>

        # OUTPUT
        Return ONLY the tailored CV in well-structured Markdown:
        - Use `#` for the candidate's name (top of the document).
        - Use `##` for major section headings (Summary, Experience, Skills, Education, etc.).
        - Use `###` for sub-headings (each role or project).
        - Use `-` for bullet lists.
        - Use `**bold**` for emphasis on tool names, metrics, role titles.
        - All text MUST be in the SAME language as the original CV.
        - Do NOT wrap the output in code fences.
        - Do NOT include any introduction, explanation, or commentary before or after the CV.
        """;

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

        return trimmed.Trim();
    }

    private static string DetectLanguage(string text)
    {
        var lower = text.ToLowerInvariant();
        var spanishHits = new[] { " el ", " la ", " los ", " las ", " que ", " una ", " uno ", " años", "experiencia" }
            .Count(s => lower.Contains(s));
        var englishHits = new[] { " the ", " and ", " of ", " in ", " with ", " years ", "experience" }
            .Count(s => lower.Contains(s));

        return spanishHits > englishHits ? "es" : "en";
    }
}
