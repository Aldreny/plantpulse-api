using FluentValidation;

namespace PlantPulse.Application.Devices;

public sealed class CreateDeviceRequestValidator : AbstractValidator<CreateDeviceRequest>
{
    public CreateDeviceRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Device name is required.")
            .MinimumLength(2).MaximumLength(80);

        RuleFor(x => x.Location)
            .NotEmpty().WithMessage("Device location is required.")
            .MaximumLength(120);

        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public sealed class UpdateDeviceRequestValidator : AbstractValidator<UpdateDeviceRequest>
{
    public UpdateDeviceRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(80);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
