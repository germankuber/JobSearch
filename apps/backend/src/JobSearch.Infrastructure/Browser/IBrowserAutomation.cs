namespace JobSearch.Infrastructure.Browser;

public interface IBrowserAutomation
{
    Task<BrowserPage> NewPageAsync(CancellationToken cancellationToken = default);
    Task<bool> IsConnectedAsync();
    Task<BrowserPage?> WaitForNewPageAsync(Func<Task> action, CancellationToken cancellationToken = default);
    Task CloseBrowserAsync();
}

public interface IBrowserPage : IAsyncDisposable
{
    Task NavigateAsync(string url, CancellationToken cancellationToken = default);
    Task<string> GetTitleAsync(CancellationToken cancellationToken = default);
    Task FillAsync(string selector, string value, CancellationToken cancellationToken = default);
    Task ClickAsync(string selector, CancellationToken cancellationToken = default);
    Task PressKeyAsync(string selector, string key, CancellationToken cancellationToken = default);
    Task WaitForSelectorAsync(string selector, CancellationToken cancellationToken = default);
    Task WaitAsync(int milliseconds, CancellationToken cancellationToken = default);
    Task<bool> IsVisibleAsync(string selector, CancellationToken cancellationToken = default);
    Task<string?> GetTextContentAsync(string selector, CancellationToken cancellationToken = default);
    Task<int> CountAsync(string selector, CancellationToken cancellationToken = default);
    Task ClickNthAsync(string selector, int index, CancellationToken cancellationToken = default);
    Task<string> GetUrlAsync(CancellationToken cancellationToken = default);
    Task SelectOptionAsync(string selector, string value, CancellationToken cancellationToken = default);
    Task<string?> GetAttributeAsync(string selector, string attribute, CancellationToken cancellationToken = default);
    Task<List<string>> GetAllTextContentsAsync(string selector, CancellationToken cancellationToken = default);

    // Nth element methods - for handling multiple elements with same selector
    Task<string?> GetTextContentNthAsync(string selector, int index, CancellationToken cancellationToken = default);
    Task<bool> IsVisibleNthAsync(string selector, int index, CancellationToken cancellationToken = default);
    Task<int> CountNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default);
    Task<List<string>> GetAllTextContentsNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default);
    Task FillNthAsync(string selector, int index, string value, CancellationToken cancellationToken = default);
    Task SelectOptionNthAsync(string selector, int index, string value, CancellationToken cancellationToken = default);

    // InnerText methods - returns only visible text (respects CSS, ignores hidden elements)
    Task<string?> GetInnerTextAsync(string selector, CancellationToken cancellationToken = default);
    Task<string?> GetInnerTextNthAsync(string selector, int index, CancellationToken cancellationToken = default);
    Task<List<string>> GetAllInnerTextsAsync(string selector, CancellationToken cancellationToken = default);
    Task<List<string>> GetAllInnerTextsNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default);

    // Fill/Select inside Nth parent element - finds child within Nth parent
    Task FillInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, CancellationToken cancellationToken = default);
    Task SelectOptionInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, CancellationToken cancellationToken = default);
    Task ClickInsideNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default);

    // First element inside Nth parent - for when multiple matches exist within the parent
    Task FillFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, CancellationToken cancellationToken = default);
    Task ClickFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default);
    Task<bool> IsVisibleFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default);

    // Human-like typing - types text character by character with random delays
    Task TypeHumanLikeFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, int minDelayMs = 30, int maxDelayMs = 100, CancellationToken cancellationToken = default);

    // Type text using keyboard simulation (works with contenteditable)
    Task TypeAsync(string selector, string value, int delayMs = 0, CancellationToken cancellationToken = default);

    // JavaScript evaluation
    Task<T> EvaluateAsync<T>(string expression, CancellationToken cancellationToken = default);
    Task EvaluateAsync(string expression, CancellationToken cancellationToken = default);

    // Get all attribute values for elements matching selector
    Task<List<string>> GetAllAttributeValuesAsync(string selector, string attribute, CancellationToken cancellationToken = default);

    // File upload
    Task SetInputFilesAsync(string selector, string filePath, CancellationToken cancellationToken = default);
    Task SetInputFilesAsync(string selector, byte[] fileContent, string fileName, CancellationToken cancellationToken = default);
}

public class BrowserPage(IBrowserPage page) : IAsyncDisposable
{
    public Task NavigateAsync(string url, CancellationToken cancellationToken = default) =>
        page.NavigateAsync(url, cancellationToken);

    public Task<string> GetTitleAsync(CancellationToken cancellationToken = default) =>
        page.GetTitleAsync(cancellationToken);

    public Task FillAsync(string selector, string value, CancellationToken cancellationToken = default) =>
        page.FillAsync(selector, value, cancellationToken);

    public Task ClickAsync(string selector, CancellationToken cancellationToken = default) =>
        page.ClickAsync(selector, cancellationToken);

    public Task PressKeyAsync(string selector, string key, CancellationToken cancellationToken = default) =>
        page.PressKeyAsync(selector, key, cancellationToken);

    public Task WaitForSelectorAsync(string selector, CancellationToken cancellationToken = default) =>
        page.WaitForSelectorAsync(selector, cancellationToken);

    public Task WaitAsync(int milliseconds, CancellationToken cancellationToken = default) =>
        page.WaitAsync(milliseconds, cancellationToken);

    public Task<bool> IsVisibleAsync(string selector, CancellationToken cancellationToken = default) =>
        page.IsVisibleAsync(selector, cancellationToken);

    public Task<string?> GetTextContentAsync(string selector, CancellationToken cancellationToken = default) =>
        page.GetTextContentAsync(selector, cancellationToken);

    public Task<int> CountAsync(string selector, CancellationToken cancellationToken = default) =>
        page.CountAsync(selector, cancellationToken);

    public Task ClickNthAsync(string selector, int index, CancellationToken cancellationToken = default) =>
        page.ClickNthAsync(selector, index, cancellationToken);

    public Task<string> GetUrlAsync(CancellationToken cancellationToken = default) =>
        page.GetUrlAsync(cancellationToken);

    public Task SelectOptionAsync(string selector, string value, CancellationToken cancellationToken = default) =>
        page.SelectOptionAsync(selector, value, cancellationToken);

    public Task<string?> GetAttributeAsync(string selector, string attribute, CancellationToken cancellationToken = default) =>
        page.GetAttributeAsync(selector, attribute, cancellationToken);

    public Task<List<string>> GetAllTextContentsAsync(string selector, CancellationToken cancellationToken = default) =>
        page.GetAllTextContentsAsync(selector, cancellationToken);

    public Task<string?> GetTextContentNthAsync(string selector, int index, CancellationToken cancellationToken = default) =>
        page.GetTextContentNthAsync(selector, index, cancellationToken);

    public Task<bool> IsVisibleNthAsync(string selector, int index, CancellationToken cancellationToken = default) =>
        page.IsVisibleNthAsync(selector, index, cancellationToken);

    public Task<int> CountNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        page.CountNthAsync(parentSelector, parentIndex, childSelector, cancellationToken);

    public Task<List<string>> GetAllTextContentsNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        page.GetAllTextContentsNthAsync(parentSelector, parentIndex, childSelector, cancellationToken);

    public Task FillNthAsync(string selector, int index, string value, CancellationToken cancellationToken = default) =>
        page.FillNthAsync(selector, index, value, cancellationToken);

    public Task SelectOptionNthAsync(string selector, int index, string value, CancellationToken cancellationToken = default) =>
        page.SelectOptionNthAsync(selector, index, value, cancellationToken);

    public Task<string?> GetInnerTextAsync(string selector, CancellationToken cancellationToken = default) =>
        page.GetInnerTextAsync(selector, cancellationToken);

    public Task<string?> GetInnerTextNthAsync(string selector, int index, CancellationToken cancellationToken = default) =>
        page.GetInnerTextNthAsync(selector, index, cancellationToken);

    public Task<List<string>> GetAllInnerTextsAsync(string selector, CancellationToken cancellationToken = default) =>
        page.GetAllInnerTextsAsync(selector, cancellationToken);

    public Task<List<string>> GetAllInnerTextsNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        page.GetAllInnerTextsNthAsync(parentSelector, parentIndex, childSelector, cancellationToken);

    public Task FillInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, CancellationToken cancellationToken = default) =>
        page.FillInsideNthAsync(parentSelector, parentIndex, childSelector, value, cancellationToken);

    public Task SelectOptionInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, CancellationToken cancellationToken = default) =>
        page.SelectOptionInsideNthAsync(parentSelector, parentIndex, childSelector, value, cancellationToken);

    public Task ClickInsideNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        page.ClickInsideNthAsync(parentSelector, parentIndex, childSelector, cancellationToken);

    public Task FillFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, CancellationToken cancellationToken = default) =>
        page.FillFirstInsideNthAsync(parentSelector, parentIndex, childSelector, value, cancellationToken);

    public Task ClickFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        page.ClickFirstInsideNthAsync(parentSelector, parentIndex, childSelector, cancellationToken);

    public Task<bool> IsVisibleFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, CancellationToken cancellationToken = default) =>
        page.IsVisibleFirstInsideNthAsync(parentSelector, parentIndex, childSelector, cancellationToken);

    public Task TypeHumanLikeFirstInsideNthAsync(string parentSelector, int parentIndex, string childSelector, string value, int minDelayMs = 30, int maxDelayMs = 100, CancellationToken cancellationToken = default) =>
        page.TypeHumanLikeFirstInsideNthAsync(parentSelector, parentIndex, childSelector, value, minDelayMs, maxDelayMs, cancellationToken);

    public Task TypeAsync(string selector, string value, int delayMs = 0, CancellationToken cancellationToken = default) =>
        page.TypeAsync(selector, value, delayMs, cancellationToken);

    public Task<T> EvaluateAsync<T>(string expression, CancellationToken cancellationToken = default) =>
        page.EvaluateAsync<T>(expression, cancellationToken);

    public Task EvaluateAsync(string expression, CancellationToken cancellationToken = default) =>
        page.EvaluateAsync(expression, cancellationToken);

    public Task<List<string>> GetAllAttributeValuesAsync(string selector, string attribute, CancellationToken cancellationToken = default) =>
        page.GetAllAttributeValuesAsync(selector, attribute, cancellationToken);

    public Task SetInputFilesAsync(string selector, string filePath, CancellationToken cancellationToken = default) =>
        page.SetInputFilesAsync(selector, filePath, cancellationToken);

    public Task SetInputFilesAsync(string selector, byte[] fileContent, string fileName, CancellationToken cancellationToken = default) =>
        page.SetInputFilesAsync(selector, fileContent, fileName, cancellationToken);

    public ValueTask DisposeAsync() => page.DisposeAsync();
}
