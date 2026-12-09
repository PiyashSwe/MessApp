using FluentValidation;
using MessApp.Application.Auth;
using MessApp.Application.Finance;
using MessApp.Application.Members;
using MessApp.Application.Meals;
using MessApp.Application.Months;
using MessApp.Application.Notifications;
using MessApp.Domain.Enums;
using System.Text;

namespace MessApp.Application.Validation;

internal static class ValidationRules
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    public static bool IsHalfMeal(decimal count) => count * 2 == decimal.Truncate(count * 2);
}

public class CreateMealRequestValidator : AbstractValidator<CreateMealRequest>
{
    public CreateMealRequestValidator()
    {
        RuleFor(x => x.MessMonthId).GreaterThan(0);
        RuleFor(x => x.MemberId).GreaterThan(0);
        RuleFor(x => x.Date).LessThanOrEqualTo(_ => ValidationRules.Today).WithMessage("Meal date cannot be in the future.");
        RuleFor(x => x.Count).InclusiveBetween(0m, 99m).Must(ValidationRules.IsHalfMeal)
            .WithMessage("Meal count must be from 0 to 99 in whole or half increments.");
    }
}

public class UpdateMealRequestValidator : AbstractValidator<UpdateMealRequest>
{
    public UpdateMealRequestValidator() => RuleFor(x => x.Count).InclusiveBetween(0m, 99m)
        .Must(ValidationRules.IsHalfMeal).WithMessage("Meal count must be from 0 to 99 in whole or half increments.");
}

public class CreateBazarRequestValidator : AbstractValidator<CreateBazarRequest>
{
    public CreateBazarRequestValidator()
    {
        RuleFor(x => x.MessMonthId).GreaterThan(0);
        RuleFor(x => x.Date).LessThanOrEqualTo(_ => ValidationRules.Today).WithMessage("Date cannot be in the future.");
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(9999999999999999.99m);
        RuleFor(x => x.BoughtByMemberId).GreaterThan(0);
        RuleFor(x => x.Note).MaximumLength(300);
    }
}

public class UpdateBazarRequestValidator : AbstractValidator<UpdateBazarRequest>
{
    public UpdateBazarRequestValidator()
    {
        RuleFor(x => x.Date).LessThanOrEqualTo(_ => ValidationRules.Today).WithMessage("Date cannot be in the future.");
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(9999999999999999.99m);
        RuleFor(x => x.BoughtByMemberId).GreaterThan(0);
        RuleFor(x => x.Note).MaximumLength(300);
    }
}

public class CreateDepositRequestValidator : AbstractValidator<CreateDepositRequest>
{
    public CreateDepositRequestValidator()
    {
        RuleFor(x => x.MessMonthId).GreaterThan(0);
        RuleFor(x => x.MemberId).GreaterThan(0);
        RuleFor(x => x.Date).LessThanOrEqualTo(_ => ValidationRules.Today).WithMessage("Date cannot be in the future.");
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(9999999999999999.99m);
        RuleFor(x => x.Note).MaximumLength(300);
    }
}

public class UpdateDepositRequestValidator : AbstractValidator<UpdateDepositRequest>
{
    public UpdateDepositRequestValidator()
    {
        RuleFor(x => x.MemberId).GreaterThan(0);
        RuleFor(x => x.Date).LessThanOrEqualTo(_ => ValidationRules.Today).WithMessage("Date cannot be in the future.");
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(9999999999999999.99m);
        RuleFor(x => x.Note).MaximumLength(300);
    }
}

public class CreateExtraCostRequestValidator : AbstractValidator<CreateExtraCostRequest>
{
    public CreateExtraCostRequestValidator()
    {
        RuleFor(x => x.MessMonthId).GreaterThan(0);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.SplitType).IsInEnum();
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(9999999999999999.99m);
        RuleFor(x => x.Note).MaximumLength(300);
    }
}

public class UpdateExtraCostRequestValidator : AbstractValidator<UpdateExtraCostRequest>
{
    public UpdateExtraCostRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.SplitType).IsInEnum();
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(9999999999999999.99m);
        RuleFor(x => x.Note).MaximumLength(300);
    }
}

public class CreateMonthRequestValidator : AbstractValidator<CreateMonthRequest>
{
    public CreateMonthRequestValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2020, 2100);
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
    }
}

public class CreateMemberRequestValidator : AbstractValidator<CreateMemberRequest>
{
    public CreateMemberRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.JoinDate).Must(x => x is null || x <= ValidationRules.Today).WithMessage("Join date cannot be in the future.");
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public class UpdateMemberRequestValidator : AbstractValidator<UpdateMemberRequest>
{
    public UpdateMemberRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(100);
    }
}

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Password).MinimumLength(8).MaximumLength(72)
            .Must(x => x is not null && Encoding.UTF8.GetByteCount(x) <= 72).WithMessage("Password must not exceed 72 UTF-8 bytes.")
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a number.");
        RuleFor(x => x.MemberName).NotEmpty().MaximumLength(100);
    }
}

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(72);
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(72)
            .Must(x => x is not null && Encoding.UTF8.GetByteCount(x) <= 72).WithMessage("Password must not exceed 72 UTF-8 bytes.")
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a number.")
            .NotEqual(x => x.CurrentPassword).WithMessage("New password must be different from the current password.");
    }
}

public class CreateMealRequestCommandValidator : AbstractValidator<CreateMealRequestCommand>
{
    public CreateMealRequestCommandValidator()
    {
        RuleFor(x => x.MessMonthId).GreaterThan(0);
        RuleFor(x => x.Date).GreaterThanOrEqualTo(_ => ValidationRules.Today).WithMessage("Meal requests must be for today or a future date.");
        RuleFor(x => x.Count).InclusiveBetween(0m, 99m).Must(ValidationRules.IsHalfMeal)
            .WithMessage("Meal count must be from 0 to 99 in whole or half increments.");
        RuleFor(x => x.Note).MaximumLength(300);
    }
}

public class ReviewMealRequestValidator : AbstractValidator<ReviewMealRequest>
{
    public ReviewMealRequestValidator() => RuleFor(x => x.Note).MaximumLength(300);
}

public class RegisterPushTokenRequestValidator : AbstractValidator<RegisterPushTokenRequest>
{
    public RegisterPushTokenRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(512);
        RuleFor(x => x.Platform).Must(x => x is not null && (x.Equals("android", StringComparison.OrdinalIgnoreCase)
            || x.Equals("ios", StringComparison.OrdinalIgnoreCase))).WithMessage("Platform must be android or ios.");
    }
}
