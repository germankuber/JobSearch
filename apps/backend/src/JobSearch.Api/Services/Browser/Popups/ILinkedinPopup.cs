namespace JobSearch.Api.Services.Browser.Popups;

/// <summary>
/// Represents a LinkedIn popup that may appear during automation
/// </summary>
public interface ILinkedinPopup
{
    /// <summary>
    /// Unique name for logging and identification
    /// </summary>
    string Name { get; }

    /// <summary>
    /// CSS selector to detect if this popup is visible
    /// </summary>
    string DetectionSelector { get; }

    /// <summary>
    /// CSS selector for the button to click to handle this popup
    /// </summary>
    string ActionButtonSelector { get; }

    /// <summary>
    /// If true, this popup should be dismissed/closed
    /// If false, clicking the action button continues the flow
    /// </summary>
    bool ShouldDismiss { get; }

    /// <summary>
    /// Priority for checking (lower = checked first)
    /// </summary>
    int Priority { get; }
}
