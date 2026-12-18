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