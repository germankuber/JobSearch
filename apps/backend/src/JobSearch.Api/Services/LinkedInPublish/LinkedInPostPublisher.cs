using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;

namespace JobSearch.Api.Services.LinkedInPublish;

public interface ILinkedInPostPublisher
{
    Task<string?> PublishPostAsync(string content, CancellationToken cancellationToken = default);
}

public class LinkedInPostPublisher(
    IBrowserAutomation browserAutomation,
    IStructuredLogger<LinkedInPostPublisher> logger) : ILinkedInPostPublisher
{
    private const string ModuleName = "LinkedInPostPublisher";
    private const string LinkedInFeedUrl = "https://www.linkedin.com/feed/";

    // Selectors for creating a post
    private static class Selectors
    {
        // Button with "Start a post" text
        public const string StartPostButton = "button.artdeco-button--tertiary span.t-normal strong";
        public const string StartPostButtonAlt = "button.share-box-feed-entry__trigger";

        // Modal that opens
        public const string PostModal = "div.share-box-v2__modal";

        // Quill text editor inside the modal
        public const string PostTextArea = "div.ql-editor[contenteditable='true']";

        // Post button (becomes enabled after typing)
        public const string PostButton = "button.share-actions__primary-action";
    }

    public async Task<string?> PublishPostAsync(string content, CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent(ModuleName, "PublishPost_Started",
            ("ContentLength", content.Length));

        await using var page = await browserAutomation.NewPageAsync(cancellationToken);

        try
        {
            // Navigate to LinkedIn feed
            await page.NavigateAsync(LinkedInFeedUrl, cancellationToken);
            await page.WaitAsync(3000, cancellationToken);

            logger.LogInformationEvent(ModuleName, "NavigatedToFeed");

            // Click "Start a post" button - try multiple selectors
            var startPostVisible = await page.IsVisibleAsync(Selectors.StartPostButton, cancellationToken);
            if (startPostVisible)
            {
                await page.ClickAsync(Selectors.StartPostButton, cancellationToken);
            }
            else
            {
                startPostVisible = await page.IsVisibleAsync(Selectors.StartPostButtonAlt, cancellationToken);
                if (startPostVisible)
                {
                    await page.ClickAsync(Selectors.StartPostButtonAlt, cancellationToken);
                }
                else
                {
                    throw new InvalidOperationException("Could not find 'Start a post' button. Make sure you're logged into LinkedIn.");
                }
            }

            await page.WaitAsync(2000, cancellationToken);
            logger.LogInformationEvent(ModuleName, "ClickedStartPost");

            // Wait for the modal to appear
            var modalVisible = await page.IsVisibleAsync(Selectors.PostModal, cancellationToken);
            if (!modalVisible)
            {
                await page.WaitAsync(1500, cancellationToken);
                modalVisible = await page.IsVisibleAsync(Selectors.PostModal, cancellationToken);
            }

            if (!modalVisible)
            {
                throw new InvalidOperationException("Post modal did not appear");
            }

            logger.LogInformationEvent(ModuleName, "ModalOpened");

            // Wait for the text editor
            var textAreaVisible = await page.IsVisibleAsync(Selectors.PostTextArea, cancellationToken);
            if (!textAreaVisible)
            {
                await page.WaitAsync(1000, cancellationToken);
                textAreaVisible = await page.IsVisibleAsync(Selectors.PostTextArea, cancellationToken);
            }

            if (!textAreaVisible)
            {
                throw new InvalidOperationException("Post text area did not appear");
            }

            // Click on the editor to focus it
            await page.ClickAsync(Selectors.PostTextArea, cancellationToken);
            await page.WaitAsync(300, cancellationToken);

            // For Quill editor, we need to use JavaScript to set the content
            // because Fill doesn't work well with contenteditable divs
            // First escape HTML entities, then escape for JavaScript string
            var escapedContent = content
                .Replace("&", "&amp;")   // Must be first to avoid double-escaping
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "");

            await page.EvaluateAsync($@"
                const editor = document.querySelector(""{Selectors.PostTextArea}"");
                if (editor) {{
                    editor.innerHTML = ""{escapedContent}"".split('\\n').map(line => '<p>' + (line || '<br>') + '</p>').join('');
                    editor.dispatchEvent(new Event('input', {{ bubbles: true }}));
                }}
            ", cancellationToken);

            await page.WaitAsync(1000, cancellationToken);

            logger.LogInformationEvent(ModuleName, "FilledContent",
                ("ContentLength", content.Length));

            // Wait for Post button to become enabled
            await page.WaitAsync(500, cancellationToken);

            // Click Post button
            var postButtonVisible = await page.IsVisibleAsync(Selectors.PostButton, cancellationToken);
            if (!postButtonVisible)
            {
                throw new InvalidOperationException("Post button not found");
            }

            await page.ClickAsync(Selectors.PostButton, cancellationToken);
            await page.WaitAsync(4000, cancellationToken);

            logger.LogInformationEvent(ModuleName, "PublishPost_Completed");

            // Try to get the current URL
            var currentUrl = await page.GetUrlAsync(cancellationToken);

            // Close the browser completely after publishing
            await browserAutomation.CloseBrowserAsync();

            return currentUrl;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "PublishPost_Failed",
                ("Error", ex.Message));
            throw;
        }
    }
}
