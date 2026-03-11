namespace JobSearch.Api.Services.Browser.Popups;

/// <summary>
/// "Save this application?" confirmation popup
/// Appears when closing Easy Apply modal without completing
/// We click "Discard" to not save incomplete applications
/// </summary>
public class SaveApplicationPopup : ILinkedinPopup
{
    public string Name => "SaveApplication";
    // Detect by looking for a button with "Discard" text
    public string DetectionSelector => "button:has-text('Discard')";
    // Click the Discard button using text selector (Playwright supports this)
    public string ActionButtonSelector => "button:has-text('Discard')";
    public bool ShouldDismiss => true;
    public int Priority => 6;
}
