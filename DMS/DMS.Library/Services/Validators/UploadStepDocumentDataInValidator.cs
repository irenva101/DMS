using DMS.Library.Services.Models.Process.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class UploadStepDocumentDataInValidator : AbstractValidator<UploadStepDocumentDataIn>
    {
        public UploadStepDocumentDataInValidator()
        {
            RuleFor(x => x.StepId).NotEmpty();
            RuleFor(x => x.File).NotNull().WithMessage("The file is empty.");
            RuleFor(x => x.File).SetValidator(new FormFileValidator()).When(x => x.File != null);
        }
    }
}
