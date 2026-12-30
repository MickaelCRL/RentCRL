using FluentValidation;
using RentCRL.Domain;

namespace RentCRL.Presentation.Users
{
    public class CreateUserModelValidator : AbstractValidator<CreateUserModel>
    {
        public CreateUserModelValidator()
        {
            RuleFor(u => u.FirstName).NotEmpty();
            RuleFor(u => u.LastName).NotEmpty();
            RuleFor(u => u.PhoneNumber).NotEmpty().Matches(Regexes.PhoneNumber);
        }
    }
}
