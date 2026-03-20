using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace JobSearch.Api.Services.AI;

public class LinkedInPublishAiService(
    ApplicationDbContext dbContext,
    IHttpClientFactory httpClientFactory,
    IStructuredLogger<LinkedInPublishAiService> logger) : ILinkedInPublishAiService
{
    private const string ContentModelId = "gpt-4.1";
    private const string ModuleName = "LinkedInPublishAi";
    private const string JinaReaderBaseUrl = "https://r.jina.ai/";

    public async Task<string> GeneratePublishContentAsync(
        string url,
        string instructions,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "GenerateContent_Started",
            ("Url", url),
            ("InstructionsLength", instructions?.Length ?? 0),
            ("Model", ContentModelId));

        try
        {
            // Step 1: Fetch URL content using Jina Reader
            var urlContent = await FetchUrlContentAsync(url, cancellationToken);

            logger.LogInformationEvent(ModuleName, "JinaReader_ContentFetched",
                ("Url", url),
                ("ContentLength", urlContent.Length));

            // Step 2: Fetch author profile from resume
            var authorProfile = await GetAuthorProfileAsync(cancellationToken);

            logger.LogInformationEvent(ModuleName, "AuthorProfile_Fetched",
                ("HasProfile", !string.IsNullOrEmpty(authorProfile)),
                ("ProfileLength", authorProfile?.Length ?? 0));

            // Step 3: Generate post using OpenAI with the fetched content
            var kernel = await CreateKernelAsync(cancellationToken);

            var prompt = """
You are a professional LinkedIn content creator writing on behalf of a specific person.

## Author Profile
{{$authorProfile}}

## Writing Instructions
{{$instructions}}

## Original URL
{{$url}}

## Article Content
{{$urlContent}}

## Post Requirements

Write a LinkedIn post that:
- Opens with a single-line hook — a bold claim, a counterintuitive insight, or a direct statement. No "I just read..." or "This article made me think..."
- Flows naturally from the hook into 2-4 short punchy paragraphs
- Surfaces one specific insight from the article — not a summary, not a list of everything it covers
- Never fabricate claims, metrics, or examples from the article — only use what is explicitly stated in the content provided
- You MAY reference or extrapolate personal metrics and experiences from the author profile — these are the author's own claims to make
- Actively drives interaction: end with a direct question, a poll-style choice ("Which would you pick: A or B?"), or a challenge that makes people want to reply. It must follow naturally from the insight, never tacked on
- Target 900-1300 characters of post body (not counting hashtags and URL) — lean toward the longer end, never cut an idea short to save space
- Uses line breaks between ideas, no walls of text
- No filler phrases: avoid "game-changer", "exciting", "thrilled to share", "in today's world", "let that sink in"
- Voice must match the author profile — write as them, not about them

## Hashtags

After the URL, include 4-6 hashtags:
- Use hashtags with real volume on LinkedIn (#AI, #SoftwareEngineering, #Blockchain, #MachineLearning, #LLM)
- Mix 1-2 broad hashtags (high reach) with 2-3 niche ones (targeted audience)
- Derive them from the article topic and the author's domain
- Never generic filler like #Innovation, #Growth, or #Digital
- Prefer singular forms: #Rust over #RustLang, #Python over #PythonProgramming
- Place them on a single line at the very end

## Output Format

[post body]

[URL on its own line]

[hashtags on a single line]

Output only the post. No quotes, no labels, no explanations.
""";

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                Temperature = 0.7,
                MaxTokens = 1500
            };

            var function = kernel.CreateFunctionFromPrompt(prompt);
            var result = await kernel.InvokeAsync(function, new KernelArguments(executionSettings)
            {
                ["authorProfile"] = authorProfile ?? "No author profile available.",
                ["instructions"] = instructions,
                ["url"] = url,
                ["urlContent"] = urlContent
            }, cancellationToken);

            var content = result.GetValue<string>()?.Trim() ?? string.Empty;

            var contentPreview = content.Length > 150 ? content[..150] + "..." : content;

            logger.LogInformationEvent(ModuleName, "GenerateContent_Completed",
                ("ContentLength", content.Length),
                ("ContentPreview", contentPreview));

            return content;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "GenerateContent_Failed",
                ("Error", ex.Message),
                ("Model", ContentModelId),
                ("Url", url));
            throw;
        }
    }

    private async Task<string> FetchUrlContentAsync(string url, CancellationToken cancellationToken)
    {
        var jinaUrl = $"{JinaReaderBaseUrl}{url}";

        logger.LogInformationEvent(ModuleName, "JinaReader_FetchStarted",
            ("OriginalUrl", url),
            ("JinaUrl", jinaUrl));

        try
        {
            using var client = httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("Accept", "text/markdown");
            client.Timeout = TimeSpan.FromSeconds(30);

            var response = await client.GetStringAsync(jinaUrl, cancellationToken);

            // Truncate content if too long to avoid token limits
            const int maxContentLength = 15000;
            if (response.Length > maxContentLength)
            {
                logger.LogInformationEvent(ModuleName, "JinaReader_ContentTruncated",
                    ("OriginalLength", response.Length),
                    ("TruncatedLength", maxContentLength));
                response = response[..maxContentLength] + "\n\n[Content truncated...]";
            }

            return response;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "JinaReader_FetchFailed",
                ("Url", url),
                ("Error", ex.Message));
            throw new InvalidOperationException($"Failed to fetch content from URL: {ex.Message}", ex);
        }
    }

    private async Task<string?> GetAuthorProfileAsync(CancellationToken cancellationToken)
    {
        // Get the most recent resume with extracted text
        var resume = await dbContext.Resumes
            .Where(r => r.ExtractedText != null && r.ExtractedText.Length > 0)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return resume?.ExtractedText;
    }

    private async Task<Kernel> CreateKernelAsync(CancellationToken cancellationToken)
    {
        var globalConfig = await dbContext.GlobalConfigurations
            .FirstOrDefaultAsync(cancellationToken);

        if (globalConfig?.OpenAiApiKey is null or { Length: 0 })
        {
            throw new InvalidOperationException(
                "OpenAI API key is not configured. Please configure it in Settings.");
        }

        var builder = Kernel.CreateBuilder();
        builder.AddOpenAIChatCompletion(ContentModelId, globalConfig.OpenAiApiKey);

        return builder.Build();
    }
}
