namespace JobSearch.Api.Services.Browser;

public interface IBrowserAutomation
{
    Task<BrowserPage> NewPageAsync(CancellationToken cancellationToken = default);
    Task<bool> IsConnectedAsync();
}

public interface IBrowserPage : IAsyncDisposable
{
    Task NavigateAsync(string url, CancellationToken cancellationToken = default);
    Task<string> GetTitleAsync(CancellationToken cancellationToken = default);
    Task FillAsync(string selector, string value, CancellationToken cancellationToken = default);
    Task ClickAsync(string selector, CancellationToken cancellationToken = default);
    Task WaitForSelectorAsync(string selector, CancellationToken cancellationToken = default);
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

    public Task WaitForSelectorAsync(string selector, CancellationToken cancellationToken = default) =>
        page.WaitForSelectorAsync(selector, cancellationToken);

    public ValueTask DisposeAsync() => page.DisposeAsync();
}
