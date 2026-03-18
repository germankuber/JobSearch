namespace JobSearch.Api.Services.Linkedin;

public static class LinkedinSelectors
{
    // Job search and navigation
    public const string JobListItem = "li[data-occludable-job-id]";
    public const string JobCardClickable = ".job-card-container--clickable";
    public const string JobTitle = ".job-details-jobs-unified-top-card__job-title";
    public const string Company = ".job-details-jobs-unified-top-card__company-name";
    public const string JobDetailPanel = ".jobs-search__job-details";
    public const string JobDescription = ".jobs-description__content";
    public const string EasyApplyButton = ".jobs-apply-button--top-card .jobs-apply-button";
    public const string AlreadyApplied = ".artdeco-inline-feedback--success";

    // Modal
    public const string Modal = ".jobs-easy-apply-modal";
    public const string SuccessModal = "[id='post-apply-modal']";
    public const string DismissButton = ".artdeco-modal__dismiss";

    // Form navigation buttons
    public const string NextButton = "[data-easy-apply-next-button]";
    public const string SubmitButton = "[aria-label='Submit application']";
    public const string ReviewButton = "[aria-label='Review your application']";

    // Form elements
    public const string FormError = ".artdeco-inline-feedback--error";
    public const string FormErrorMessage = ".artdeco-inline-feedback__message";
    public const string FormElement = ".fb-dash-form-element";
    public const string FormElementWithError = ".fb-dash-form-element:has(.artdeco-inline-feedback--error)";

    // Daily limit
    public const string DailyLimitError = ".jobs-apply-button--top-card ~ .artdeco-inline-feedback--error";
    public const string EasyApplyButtonDisabled = ".jobs-apply-button[disabled]";

    // Form labels
    public const string FormQuestionLabel = "[data-test-text-entity-list-form-title]";
    public const string FormTextInputLabel = ".artdeco-text-input--label";
    public const string FormRadioLabel = "[data-test-form-builder-radio-button-form-component__title]";
    public const string FormCheckboxLabel = "[data-test-checkbox-form-title]";

    // Form inputs
    public const string FormSelect = "[data-test-text-entity-list-form-select]";
    public const string FormTextInput = "input[type='text']";
    public const string FormTextArea = "textarea";
    public const string FormRadio = "input[type='radio']";
    public const string FormCheckbox = "input[type='checkbox']";
    public const string FormSelectOption = "option";
}
