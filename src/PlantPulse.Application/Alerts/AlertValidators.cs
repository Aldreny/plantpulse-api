using FluentValidation;

namespace PlantPulse.Application.Alerts;

public sealed class AlertDecisionRequestValidator : AbstractValidator<AlertDecisionRequest>
{
    public AlertDecisionRequestValidator()
    {
        RuleFor(x => x.Note).MaximumLength(500);
    }
}
