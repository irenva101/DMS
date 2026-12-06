using DMS.Library.Constants;
using DMS.Library.Services.Models.BusinessTransaction.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class UploadStepDocumentDataInValidator : AbstractValidator<UploadStepDocumentDataIn>
    {
        public UploadStepDocumentDataInValidator()
        {
            RuleFor(x => x.StepId).NotEmpty();
            RuleFor(x => x.File).NotNull().WithMessage("The file is empty.");
            RuleFor(x => x.File.Length)
                .GreaterThan(0).WithMessage("The file is empty.")
                .LessThanOrEqualTo(FileRules.MaxFileSizeBytes).WithMessage("The file is larger than 50 MB.")
                .When(x => x.File != null);
            RuleFor(x => x.File.FileName)
                .Must(name => FileRules.AllowedExtensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
                .WithMessage("This file type is not allowed.")
                .When(x => x.File != null);
        }
    }
}
