using FluentValidation;

namespace PlantPulse.Application.Ingest;

/// <summary>Rules for one reading, shared by the single and the batch endpoint.</summary>
public sealed class ReadingSubmissionValidator : AbstractValidator<ReadingSubmission>
{
    public ReadingSubmissionValidator()
    {
        RuleFor(reading => reading.ClientReadingId)
            .NotEmpty().WithMessage("Every reading needs a clientReadingId so resends can be recognised.");

        RuleFor(reading => reading.RecordedAt)
            .NotEmpty().WithMessage("Every reading needs a recordedAt timestamp.");

        RuleFor(reading => reading.Temperature)
            .InclusiveBetween(-100m, 500m).When(reading => reading.Temperature.HasValue);

        RuleFor(reading => reading.Pressure)
            .InclusiveBetween(0m, 1000m).When(reading => reading.Pressure.HasValue);

        RuleFor(reading => reading)
            .Must(reading => reading.Temperature.HasValue || reading.Pressure.HasValue || reading.Running.HasValue)
            .WithMessage("A reading must carry temperature, pressure or running state.");
    }
}

public sealed class IngestRequestValidator : AbstractValidator<IngestRequest>
{
    public IngestRequestValidator()
    {
        RuleFor(request => request.Readings)
            .NotEmpty().WithMessage("Send at least one reading.")
            .Must(readings => readings.Count <= 500).WithMessage("A batch may contain at most 500 readings.");

        RuleForEach(request => request.Readings).SetValidator(new ReadingSubmissionValidator());
    }
}
