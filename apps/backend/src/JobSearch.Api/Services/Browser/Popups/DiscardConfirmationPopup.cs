namespace JobSearch.Api.Services.Browser.Popups;

/// <summary>
/// "Discard application?" confirmation popup
/// Appears when trying to close Easy Apply modal without completing
/// </summary>
public class DiscardConfirmationPopup : ILinkedinPopup
{
    public string Name => "DiscardConfirmation";
    public string DetectionSelector => "[data-test-dialog-title='Discard application']";
    public string ActionButtonSelector => "[data-test-dialog-primary-btn]";
    public bool ShouldDismiss => true;
    public int Priority => 5;
}
