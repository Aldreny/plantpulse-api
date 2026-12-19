using PlantPulse.Application.Common.Interfaces;
using PlantPulse.Application.Devices;
using PlantPulse.Domain.Entities;
using PlantPulse.Domain.Exceptions;

namespace PlantPulse.Application.Rules;

public sealed class RuleService : IRuleService
{
    private readonly IRuleRepository _rules;
    private readonly IDeviceRepository _devices;
    private readonly IUnitOfWork _unitOfWork;

    public RuleService(IRuleRepository rules, IDeviceRepository devices, IUnitOfWork unitOfWork)
    {
        _rules = rules;
        _devices = devices;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ThresholdRuleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rules = await _rules.GetAllAsync(true, cancellationToken);
        var devices = (await _devices.GetAllAsync(true, cancellationToken)).ToDictionary(device => device.Id);
        return rules.Select(rule => Map(rule, devices)).ToList();
    }

    public async Task<ThresholdRuleDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rule = await _rules.GetByIdAsync(id, cancellationToken)
                   ?? throw NotFoundException.For("Rule", id);
        var devices = (await _devices.GetAllAsync(true, cancellationToken)).ToDictionary(device => device.Id);
        return Map(rule, devices);
    }

    public async Task<ThresholdRuleDto> CreateAsync(CreateThresholdRuleRequest request, CancellationToken cancellationToken = default)
    {
        if (request.DeviceId is not null && await _devices.GetByIdAsync(request.DeviceId.Value, cancellationToken) is null)
        {
            throw NotFoundException.For("Device", request.DeviceId.Value);
        }

        var rule = ThresholdRule.Create(
            request.Name,
            request.Metric,
            request.Operator,
            request.Threshold,
            request.WindowSeconds,
            request.Severity,
            request.DeviceId,
            request.DeviceType,
            request.Description);

        await _rules.AddAsync(rule, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var devices = (await _devices.GetAllAsync(true, cancellationToken)).ToDictionary(device => device.Id);
        return Map(rule, devices);
    }

    public async Task<ThresholdRuleDto> UpdateAsync(Guid id, UpdateThresholdRuleRequest request, CancellationToken cancellationToken = default)
    {
        var rule = await _rules.GetByIdAsync(id, cancellationToken)
                   ?? throw NotFoundException.For("Rule", id);

        if (request.DeviceId is not null && await _devices.GetByIdAsync(request.DeviceId.Value, cancellationToken) is null)
        {
            throw NotFoundException.For("Device", request.DeviceId.Value);
        }

        rule.UpdateDetails(
            request.Name,
            request.Metric,
            request.Operator,
            request.Threshold,
            request.WindowSeconds,
            request.Severity,
            request.DeviceId,
            request.DeviceType,
            request.Description);

        if (request.IsEnabled)
        {
            rule.Enable();
        }
        else
        {
            rule.Disable();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var devices = (await _devices.GetAllAsync(true, cancellationToken)).ToDictionary(device => device.Id);
        return Map(rule, devices);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var rule = await _rules.GetByIdAsync(id, cancellationToken)
                   ?? throw NotFoundException.For("Rule", id);

        _rules.Remove(rule);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static ThresholdRuleDto Map(ThresholdRule rule, IReadOnlyDictionary<Guid, Device> devices) => new(
        rule.Id,
        rule.Name,
        rule.Description,
        rule.DeviceId,
        rule.DeviceId is not null && devices.TryGetValue(rule.DeviceId.Value, out var device) ? device.Name : null,
        rule.DeviceType,
        rule.Metric,
        rule.Operator,
        rule.Threshold,
        rule.WindowSeconds,
        rule.Severity,
        rule.IsEnabled);
}
