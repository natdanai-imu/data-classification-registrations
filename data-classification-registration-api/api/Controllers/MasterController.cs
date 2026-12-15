using api.Interfaces;
using api.Models.Requests;
using Microsoft.AspNetCore.Mvc;
 
namespace api.Controllers;
 
[ApiController]
[Route("api/[controller]")]
public class MasterController : ControllerBase
{
    private readonly IMasterService _masterService;
 
    public MasterController(IMasterService masterService)
    {
        _masterService = masterService;
    }
 
    [HttpGet("registration-statuses")]
    public async Task<IActionResult> GetRegistrationStatuses()
    {
        var result = await _masterService.GetRegistrationStatusesAsync();
        return Ok(result);
    }

    [HttpGet("destruction-statuses")]
    public async Task<IActionResult> GetDestructionStatuses()
    {
        var result = await _masterService.GetDestructionStatusesAsync();
        return Ok(result);
    }
 
    [HttpGet("destruction-cycles")]
    public async Task<IActionResult> GetDestructionCycles()
    {
        var result = await _masterService.GetDestructionCyclesAsync();
        return Ok(result);
    }
 
    [HttpGet("destruction-rounds")]
    public async Task<IActionResult> GetDestructionRounds()
    {
        var result = await _masterService.GetDestructionRoundsAsync();
        return Ok(result);
    }
 
    [HttpGet("document-types")]
    public async Task<IActionResult> GetDocumentTypes()
    {
        var result = await _masterService.GetDocumentTypesAsync();
        return Ok(result);
    }
 
    [HttpGet("classification-levels")]
    public async Task<IActionResult> GetClassificationLevels()
    {
        var levels = await _masterService.GetClassificationLevelsAsync();
        return Ok(levels);
    }
 
    [HttpGet("classification-reasons")]
    public async Task<IActionResult> GetClassificationReasons()
    {
        var result = await _masterService.GetClassificationReasonsAsync();
        return Ok(result);
    }
 
    [HttpGet("data-roles")]
    public async Task<IActionResult> GetDataRoles()
    {
        var result = await _masterService.GetDataRolesAsync();
        return Ok(result);
    }
 
    [HttpGet("storage-types")]
    public async Task<IActionResult> GetStorageTypes()
    {
        var result = await _masterService.GetStorageTypesAsync();
        return Ok(result);
    }
 
    [HttpGet("systems")]
    public async Task<IActionResult> GetSystems()
    {
        var result = await _masterService.GetSystemsAsync();
        return Ok(result);
    }
 
    [HttpGet("destruction-batch-statuses")]
    public async Task<IActionResult> GetDestructionBatchStatuses()
    {
        var result = await _masterService.GetDestructionBatchStatusesAsync();
        return Ok(result);
    }
 
    [HttpGet("months")]
    public async Task<IActionResult> GetMonths()
    {
        var result = await _masterService.GetMonthsAsync();
        return Ok(result);
    }
 
    [HttpGet("user-roles")]
    public async Task<IActionResult> GetUserRoles()
    {
        var result = await _masterService.GetUserRolesAsync();
        return Ok(result);
    }
 
    [HttpGet("standard-answers")]
    public async Task<IActionResult> GetStandardAnswers()
    {
        var result = await _masterService.GetStandardAnswersAsync();
        return Ok(result);
    }
 
    [HttpGet("years")]
    public async Task<IActionResult> GetYears()
    {
        var result = await _masterService.GetYearsAsync();
        return Ok(result);
    }
 
    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartmentTree([FromQuery]DepartmentTreeRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }
        try
        {
            var treeData = await _masterService.GetDepartmentTreeAsync(request.Level, request.Department);
            return Ok(new { status = "success", data = treeData });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "error", message = ex.Message });
        }
    }
}