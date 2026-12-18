using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers;

[ApiController]
[Route("api/todos")]
[Authorize(Policy = "ActiveUser")]
[AutoValidateAntiforgeryToken]
public class ToDoApiController(
    IToDoService toDoService) : ControllerBase
{
    // ==================================================
    // AUTHENTICATION HELPER
    // ==================================================

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(
            ClaimTypes.NameIdentifier);
    }


    // ==================================================
    // READ OPERATIONS
    // ==================================================

    // GET: /api/todos
    [HttpGet]
    public async Task<IActionResult> GetTasks()
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var tasks =
            await toDoService.GetMyTasksAsync(userId);

        var response = tasks
            .Select(ToDoResponse.FromEntity)
            .ToList();

        return Ok(response);
    }

    // GET: /api/todos/10
    [HttpGet("{toDoId:int}")]
    public async Task<IActionResult> GetTask(
        int toDoId)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var task =
            await toDoService.GetMyTaskAsync(
                toDoId,
                userId);

        if (task is null)
        {
            return NotFound();
        }

        return Ok(
            ToDoResponse.FromEntity(task));
    }


    // ==================================================
    // DASHBOARD SUMMARY
    // ==================================================

    // GET: /api/todos/summary
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var tasks =
            await toDoService.GetMyTasksAsync(userId);

        var summary =
            ToDoSummaryResponse.FromTasks(tasks);

        return Ok(summary);
    }


    // ==================================================
    // PERSONAL TASK CRUD
    // ==================================================

    // POST: /api/todos
    [HttpPost]
    public async Task<IActionResult> CreatePersonal(
        [FromBody] PersonalTaskInputModel model)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var created = await toDoService.CreatePersonalAsync(model, userId);
            return StatusCode(
                StatusCodes.Status201Created,
                ToDoResponse.FromEntity(created));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // POST: /api/todos/10/update
    [HttpPost("{toDoId:int}/update")]
    [HttpPut("{toDoId:int}")]
    public async Task<IActionResult> UpdatePersonal(
        int toDoId,
        [FromBody] PersonalTaskInputModel model)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var updated = await toDoService.UpdatePersonalAsync(toDoId, model, userId);
            if (updated is null)
            {
                return NotFound();
            }

            return Ok(ToDoResponse.FromEntity(updated));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // POST: /api/todos/10/delete
    [HttpPost("{toDoId:int}/delete")]
    [HttpDelete("{toDoId:int}")]
    public async Task<IActionResult> DeletePersonal(
        int toDoId)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var deleted = await toDoService.DeletePersonalAsync(toDoId, userId);
            if (!deleted)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }


    // ==================================================
    // TASK COMPLETION
    // ==================================================

    [HttpPost("{toDoId:int}/reopen")]
    public async Task<IActionResult> Reopen(int toDoId)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        return await toDoService.ReopenAsync(toDoId, userId)
            ? NoContent() : NotFound();
    }

    // POST: /api/todos/10/complete
    [HttpPost("{toDoId:int}/complete")]
    public async Task<IActionResult> Complete(
        int toDoId)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var completed =
            await toDoService.CompleteAsync(
                toDoId,
                userId);

        if (!completed)
        {
            return NotFound();
        }

        return NoContent();
    }
}