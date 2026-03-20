using JobSearch.Infrastructure.Browser;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Services.Browser.Popups;

/// <summary>
/// Handles LinkedIn popups that may interrupt the Easy Apply flow
/// </summary>
public class LinkedinPopupHandler(IStructuredLogger<LinkedinPopupHandler> logger)
{
    private readonly List<ILinkedinPopup> _popups =
    [
        new SafetyReminderPopup(),
        new DiscardConfirmationPopup(),
        new SaveApplicationPopup(),
        new PremiumUpsellPopup()
    ];

    /// <summary>
    /// Checks for and handles any visible popup
    /// </summary>
    /// <returns>True if a popup was handled, false if no popup found</returns>
    public async Task<bool> HandlePopupsAsync(BrowserPage page, CancellationToken cancellationToken = default)
    {
        foreach (var popup in _popups.OrderBy(p => p.Priority))
        {
            if (await TryHandlePopupAsync(page, popup, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks for and handles a specific popup
    /// </summary>
    private async Task<bool> TryHandlePopupAsync(
        BrowserPage page,
        ILinkedinPopup popup,
        CancellationToken cancellationToken)
    {
        try
        {
            var urlBefore = await page.GetUrlAsync(cancellationToken);

            logger.LogInformationEvent("linkedin", "popup_checking",
                ("PopupName", popup.Name),
                ("DetectionSelector", popup.DetectionSelector),
                ("UrlBefore", urlBefore));

            var isVisible = await page.IsVisibleAsync(popup.DetectionSelector, cancellationToken);
            if (!isVisible)
            {
                logger.LogInformationEvent("linkedin", "popup_not_visible",
                    ("PopupName", popup.Name));
                return false;
            }

            logger.LogInformationEvent("linkedin", "popup_detected",
                ("PopupName", popup.Name),
                ("ShouldDismiss", popup.ShouldDismiss),
                ("ActionSelector", popup.ActionButtonSelector));

            logger.LogInformationEvent("linkedin", "popup_clicking_button",
                ("PopupName", popup.Name),
                ("ActionSelector", popup.ActionButtonSelector));

            await page.ClickAsync(popup.ActionButtonSelector, cancellationToken);

            logger.LogInformationEvent("linkedin", "popup_button_clicked",
                ("PopupName", popup.Name));

            await page.WaitAsync(1000, cancellationToken);

            var urlAfter = await page.GetUrlAsync(cancellationToken);

            logger.LogInformationEvent("linkedin", "popup_handled",
                ("PopupName", popup.Name),
                ("UrlBefore", urlBefore),
                ("UrlAfter", urlAfter),
                ("UrlChanged", urlBefore != urlAfter));

            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("linkedin", "popup_handle_error",
                ("PopupName", popup.Name),
                ("Error", ex.Message));
            return false;
        }
    }

    /// <summary>
    /// Repeatedly checks for popups until none are found
    /// </summary>
    public async Task HandleAllPopupsAsync(
        BrowserPage page,
        int maxIterations = 5,
        CancellationToken cancellationToken = default)
    {
        for (var i = 0; i < maxIterations; i++)
        {
            var handled = await HandlePopupsAsync(page, cancellationToken);
            if (!handled)
                break;

            await page.WaitAsync(500, cancellationToken);
        }
    }
}
