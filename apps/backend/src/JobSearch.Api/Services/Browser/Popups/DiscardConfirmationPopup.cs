namespace JobSearch.Api.Services.Browser.Popups;

/// <summary>
/// "Discard application?" confirmation popup
/// Appears when trying to close Easy Apply modal without completing
/// </summary>
public class DiscardConfirmationPopup : ILinkedinPopup
{
    public string Name => "DiscardConfirmation";
    // Detect by looking for dialog with "Discard" in title or a Discard button
    public string DetectionSelector => "[data-test-dialog-title*='Discard'], h2:has-text('Discard')";
    // Click the Discard button
    public string ActionButtonSelector => "[data-test-dialog-primary-btn], button:has-text('Discard')";
    public bool ShouldDismiss => true;
    public int Priority => 5;
}
