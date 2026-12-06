using DMS.Library.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace DMS.Library.Services.Validators
{
    // Size and type of an uploaded file; used by the validators of requests that carry a file
    public class FormFileValidator : AbstractValidator<IFormFile>
    {
        public FormFileValidator()
        {
            RuleFor(x => x.Length)
                .GreaterThan(0).WithMessage("The file is empty.")
                .LessThanOrEqualTo(FileRules.MaxFileSizeBytes).WithMessage("The file is larger than 50 MB.");
            RuleFor(x => x.FileName)
                .Must(name => FileRules.AllowedExtensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
                .WithMessage("This file type is not allowed.");
        }
    }
}
