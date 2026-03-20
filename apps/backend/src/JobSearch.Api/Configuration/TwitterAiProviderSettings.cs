namespace JobSearch.Api.Configuration;

public class TwitterAiProviderSettings
{
    public const string SectionName = "TwitterAiProvider";

    public string FilteringModelId { get; set; } = "gpt-4o-mini";
    public string ReplyModelId { get; set; } = "gpt-4.1";
}
