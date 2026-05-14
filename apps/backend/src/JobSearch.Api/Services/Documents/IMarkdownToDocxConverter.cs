namespace JobSearch.Api.Services.Documents;

public interface IMarkdownToDocxConverter
{
    byte[] Convert(string markdown);
}
