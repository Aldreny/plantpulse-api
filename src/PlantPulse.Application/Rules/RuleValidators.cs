using FluentValidation;
using PlantPulse.Domain.Entities;

namespace PlantPulse.Application.Rules;

public sealed class CreateThresholdRuleRequestValidator : AbstractValidator<CreateThresholdRuleRequest>
{
    public CreateThresholdRuleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(3).MaximumLength(120);
        RuleFor(x => x.Metric).IsInEnum();
        RuleFor(x => x.Operator).IsInEnum();
        RuleFor(x => x.Severity).IsInEnum();
        RuleFor(x => x.WindowSeconds)
            .InclusiveBetween(ThresholdRule.MinWindowSeconds, ThresholdRule.MaxWindowSeconds)
            .WithMessage($"The window must be between {ThresholdRule.MinWindowSeconds} and {ThresholdRule.MaxWindowSeconds} seconds.");
        RuleFor(x => x.Threshold).InclusiveBetween(-100m, 1000m);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x)
            .Must(request => request.DeviceId is not null ^ request.DeviceType is not null)
            .WithMessage("Target either one device or one device type.");
    }
}

public sealed class UpdateThresholdRuleRequestValidator : AbstractValidator<UpdateThresholdRuleRequest>
{
    public UpdateThresholdRuleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(3).MaximumLength(120);
        RuleFor(x => x.Metric).IsInEnum();
        RuleFor(x => x.Operator).IsInEnum();
        RuleFor(x => x.Severity).IsInEnum();
        RuleFor(x => x.WindowSeconds).InclusiveBetween(ThresholdRule.MinWindowSeconds, ThresholdRule.MaxWindowSeconds);
        RuleFor(x => x.Threshold).InclusiveBetween(-100m, 1000m);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x)
            .Must(request => request.DeviceId is not null ^ request.DeviceType is not null)
            .WithMessage("Target either one device or one device type.");
    }
}
