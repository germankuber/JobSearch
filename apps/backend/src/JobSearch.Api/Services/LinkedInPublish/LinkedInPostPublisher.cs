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
        // New LinkedIn UI - various selectors to find "Start a post"
        public const string StartPostButton = "[aria-label=\"Start a post\"]";
        public const string StartPostButtonAlt = "div[role='button']:has-text('Start a post')";
        public const string StartPostButtonAlt2 = "text='Start a post'";
        // Old selectors
        public const string StartPostButtonAlt3 = "button.share-box-feed-entry__trigger";
        public const string StartPostButtonAlt4 = "button.artdeco-button--tertiary";

        // Modal that opens - use specific selectors for the share modal
        public const string PostModal = "div.share-box-v2__modal";
        public const string PostModalAlt = "div[role='dialog'][data-test-modal]";
        public const string PostModalAlt2 = "div.artdeco-modal[role='dialog']";

        // Quill text editor inside the modal
        public const string PostTextArea = "div.ql-editor[contenteditable='true']";
        public const string PostTextAreaAlt = "div[contenteditable='true'][role='textbox']";

        // Post button (becomes enabled after typing)
        public const string PostButton = "button.share-actions__primary-action";
        public const string PostButtonAlt = "button[aria-label='Post']";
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

            // Wait a bit more for dynamic content to load
            await page.WaitAsync(2000, cancellationToken);

            // Click "Start a post" button - try multiple selectors
            var allStartPostSelectors = new[]
            {
                Selectors.StartPostButton,
                Selectors.StartPostButtonAlt,
                Selectors.StartPostButtonAlt2,
                Selectors.StartPostButtonAlt3,
                Selectors.StartPostButtonAlt4
            };

            var startPostSelector = await TryFindVisibleSelectorAsync(page, allStartPostSelectors, cancellationToken);

            if (startPostSelector == null)
            {
                // Log which selectors we tried for debugging
                logger.LogWarningEvent(ModuleName, "StartPostButton_NotFound",
                    ("TriedSelectors", string.Join(", ", allStartPostSelectors)));

                throw new InvalidOperationException("Could not find 'Start a post' button. Make sure you're logged into LinkedIn.");
            }

            logger.LogInformationEvent(ModuleName, "StartPostButton_Found",
                ("Selector", startPostSelector));

            await page.ClickAsync(startPostSelector, cancellationToken);

            await page.WaitAsync(2000, cancellationToken);
            logger.LogInformationEvent(ModuleName, "ClickedStartPost");

            // Wait for the modal to appear
            var modalSelectors = new[] { Selectors.PostModal, Selectors.PostModalAlt, Selectors.PostModalAlt2 };
            var modalSelector = await TryFindVisibleSelectorAsync(page, modalSelectors, cancellationToken);

            if (modalSelector == null)
            {
                await page.WaitAsync(1500, cancellationToken);
                modalSelector = await TryFindVisibleSelectorAsync(page, modalSelectors, cancellationToken);
            }

            if (modalSelector == null)
            {
                throw new InvalidOperationException("Post modal did not appear");
            }

            logger.LogInformationEvent(ModuleName, "ModalOpened");

            // Wait for the text editor
            var textAreaSelector = await TryFindVisibleSelectorAsync(page,
                [Selectors.PostTextArea, Selectors.PostTextAreaAlt],
                cancellationToken);

            if (textAreaSelector == null)
            {
                await page.WaitAsync(1000, cancellationToken);
                textAreaSelector = await TryFindVisibleSelectorAsync(page,
                    [Selectors.PostTextArea, Selectors.PostTextAreaAlt],
                    cancellationToken);
            }

            if (textAreaSelector == null)
            {
                throw new InvalidOperationException("Post text area did not appear");
            }

            // Click on the editor to focus it
            await page.ClickAsync(textAreaSelector, cancellationToken);
            await page.WaitAsync(500, cancellationToken);

            // Use Playwright's Fill which works with contenteditable elements
            await page.FillAsync(textAreaSelector, content, cancellationToken);

            await page.WaitAsync(2000, cancellationToken);

            logger.LogInformationEvent(ModuleName, "FilledContent",
                ("ContentLength", content.Length));

            // Wait for Post button to become enabled (retry up to 10 times)
            var postButtonEnabled = false;
            for (var i = 0; i < 10 && !postButtonEnabled; i++)
            {
                await page.WaitAsync(1000, cancellationToken);

                // Check if button is enabled by checking if it doesn't have disabled attribute
                postButtonEnabled = await page.EvaluateAsync<bool>(@"
                    (() => {
                        const btn = document.querySelector('button.share-actions__primary-action');
                        return btn && !btn.disabled && !btn.classList.contains('artdeco-button--disabled');
                    })()
                ", cancellationToken);

                if (!postButtonEnabled)
                {
                    logger.LogInformationEvent(ModuleName, "WaitingForPostButton",
                        ("Attempt", i + 1));

                    // Try re-triggering the input event
                    await page.EvaluateAsync(@"
                        const editor = document.querySelector('div.ql-editor[contenteditable=""true""]');
                        if (editor && editor.textContent.trim().length > 0) {
                            editor.dispatchEvent(new InputEvent('input', {
                                bubbles: true,
                                cancelable: true,
                                inputType: 'insertText'
                            }));
                        }
                    ", cancellationToken);
                }
            }

            if (!postButtonEnabled)
            {
                throw new InvalidOperationException("Post button did not become enabled after filling content. LinkedIn may not have detected the text input.");
            }

            logger.LogInformationEvent(ModuleName, "PostButtonEnabled");

            // Click Post button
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

    private static async Task<string?> TryFindVisibleSelectorAsync(
        BrowserPage page,
        string[] selectors,
        CancellationToken cancellationToken)
    {
        foreach (var selector in selectors)
        {
            if (await page.IsVisibleAsync(selector, cancellationToken))
            {
                return selector;
            }
        }
        return null;
    }
}
