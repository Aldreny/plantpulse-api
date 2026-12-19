using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlantPulse.Application.Rules;

namespace PlantPulse.Api.Controllers;

/// <summary>Threshold rules. Admin only.</summary>
[ApiController]
[Route("api/rules")]
[Authorize(Policy = "AdminOnly")]
[Produces("application/json")]
public sealed class RulesController : ControllerBase
{
    private readonly IRuleService _rules;

    public RulesController(IRuleService rules) => _rules = rules;

    /// <summary>Lists every rule, enabled or not.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ThresholdRuleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ThresholdRuleDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _rules.GetAllAsync(cancellationToken));

    /// <summary>Returns one rule.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ThresholdRuleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ThresholdRuleDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await _rules.GetByIdAsync(id, cancellationToken));

    /// <summary>Creates a rule that targets one device or every device of a type.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ThresholdRuleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ThresholdRuleDto>> Create([FromBody] CreateThresholdRuleRequest request, CancellationToken cancellationToken)
    {
        var rule = await _rules.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = rule.Id }, rule);
    }

    /// <summary>Replaces a rule, including whether it is enabled.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ThresholdRuleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ThresholdRuleDto>> Update(Guid id, [FromBody] UpdateThresholdRuleRequest request, CancellationToken cancellationToken) =>
        Ok(await _rules.UpdateAsync(id, request, cancellationToken));

    /// <summary>Deletes a rule. Alerts it already opened are kept.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _rules.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
