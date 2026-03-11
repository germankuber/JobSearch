using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FieldDetectors;

public class TextAreaFieldDetector : BaseFieldTypeDetector
{
    public override FormFieldType FieldType => FormFieldType.TextArea;
    public override string Selector => LinkedinSelectors.FormTextArea;
}
