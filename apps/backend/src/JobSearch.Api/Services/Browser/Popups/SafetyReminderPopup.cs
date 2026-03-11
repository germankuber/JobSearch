namespace JobSearch.Api.Services.Browser.Popups;

/// <summary>
/// "Job search safety reminder" popup
/// Appears sometimes before Easy Apply modal opens
/// </summary>
public class SafetyReminderPopup : ILinkedinPopup
{
    public string Name => "SafetyReminder";
    public string DetectionSelector => ".job-trust-pre-apply-safety-tips-modal__content";
    public string ActionButtonSelector => "[id='jobs-apply-button-id']";
    public bool ShouldDismiss => false;
    public int Priority => 10;
}
