namespace JobSearch.Api.Services.Browser.Popups;

/// <summary>
/// LinkedIn Premium upsell popup
/// May appear during application process trying to sell Premium
/// </summary>
public class PremiumUpsellPopup : ILinkedinPopup
{
    public string Name => "PremiumUpsell";
    public string DetectionSelector => ".premium-upsell-modal";
    public string ActionButtonSelector => ".artdeco-modal__dismiss";
    public bool ShouldDismiss => true;
    public int Priority => 20;
}
