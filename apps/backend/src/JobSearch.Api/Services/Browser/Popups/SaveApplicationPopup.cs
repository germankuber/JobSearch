namespace JobSearch.Api.Services.Browser.Popups;

/// <summary>
/// "Save this application?" confirmation popup
/// Appears when closing Easy Apply modal without completing
/// We click "Discard" to not save incomplete applications
/// </summary>
public class SaveApplicationPopup : ILinkedinPopup
{
    public string Name => "SaveApplication";
    public string DetectionSelector => "[data-control-name='save_application_btn']"; // Detects by Save button presence
    public string ActionButtonSelector => "[data-control-name='discard_application_confirm_btn']"; // Click Discard
    public bool ShouldDismiss => true;
    public int Priority => 6;
}
