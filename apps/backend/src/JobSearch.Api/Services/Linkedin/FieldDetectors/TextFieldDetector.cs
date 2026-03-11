using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FieldDetectors;

public class TextFieldDetector : BaseFieldTypeDetector
{
    public override FormFieldType FieldType => FormFieldType.Text;
    public override string Selector => LinkedinSelectors.FormTextInput;
}
