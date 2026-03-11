namespace JobSearch.Api.Services.Browser.Popups;

/// <summary>
/// "Save this application?" confirmation popup
/// Appears when closing Easy Apply modal without completing
/// We click "Discard" to not save incomplete applications
/// </summary>
public class SaveApplicationPopup : ILinkedinPopup
{
    public string Name => "SaveApplication";
    // Detect by dialog title containing "Save" or by the artdeco dialog with discard option
    public string DetectionSelector => "[data-test-dialog-title*='Save'], .artdeco-modal__header:has-text('Save')";
    // Click the Discard button (secondary action)
    public string ActionButtonSelector => "[data-test-dialog-secondary-btn], button:has-text('Discard')";
    public bool ShouldDismiss => true;
    public int Priority => 6;
}
