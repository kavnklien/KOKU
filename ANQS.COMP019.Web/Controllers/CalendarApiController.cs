using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers;

[ApiController]
[Route("api/calendar")]
[Authorize(Policy = "ActiveUser")]
[AutoValidateAntiforgeryToken]
public class CalendarApiController(
    ICalendarService calendarService,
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
    // ANTI-FORGERY TOKEN
    // ==================================================

    // GET: /api/calendar/antiforgery
    [HttpGet("antiforgery")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public IActionResult GetAntiforgeryToken(
        [FromServices] IAntiforgery antiforgery)
    {
        var tokens =
            antiforgery.GetAndStoreTokens(HttpContext);

        return Ok(new
        {
            headerName = tokens.HeaderName,
            requestToken = tokens.RequestToken
        });
    }


    // ==================================================
    // READ OPERATIONS
    // ==================================================

    // GET: /api/calendar
    [HttpGet]
    public async Task<IActionResult> GetEntries()
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var calendars =
            await calendarService.GetVisibleEntriesAsync(
                userId);

        var response = calendars
            .Select(CalendarResponse.FromEntity)
            .ToList();

        return Ok(response);
    }

    // GET: /api/calendar/15
    [HttpGet("{calendarId:int}")]
    public async Task<IActionResult> GetEntry(
        int calendarId)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var calendar =
            await calendarService.GetVisibleEntryAsync(
                calendarId,
                userId);

        if (calendar is null)
        {
            return NotFound();
        }

        return Ok(
            CalendarResponse.FromEntity(calendar));
    }


    // ==================================================
    // CREATE OPERATION
    // ==================================================

    // POST: /api/calendar
    [HttpPost]
    [Authorize(Roles = Roles.Admin + "," + Roles.Officer)]
    public async Task<IActionResult> Create(
        [FromBody] CalendarInputModel model)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var calendar =
                await calendarService.CreateAsync(
                    model,
                    userId);

            return StatusCode(
                StatusCodes.Status201Created,
                CalendarResponse.FromEntity(calendar));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ValidationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }


    // ==================================================
    // UPDATE OPERATION
    // ==================================================

    // PUT: /api/calendar/15
    [HttpPost("{calendarId:int}/update")]
    [HttpPut("{calendarId:int}")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Officer)]
    public async Task<IActionResult> Update(
        int calendarId,
        [FromBody] CalendarInputModel model)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var calendar =
                await calendarService.UpdateAsync(
                    calendarId,
                    model,
                    userId);

            if (calendar is null)
            {
                return NotFound();
            }

            return Ok(
                CalendarResponse.FromEntity(calendar));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ValidationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }


    // ==================================================
    // ARCHIVE OPERATION
    // ==================================================

    // POST: /api/calendar/15/archive
    [HttpPost("{calendarId:int}/archive")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Officer)]
    public async Task<IActionResult> Archive(
        int calendarId)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var archived =
                await calendarService.ArchiveAsync(
                    calendarId,
                    userId);

            if (!archived)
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
    // STUDENT TASK ASSIGNMENT
    // ==================================================

    // POST: /api/calendar/15/assign-tasks
    [HttpPost("{calendarId:int}/assign-tasks")]
    [Authorize(Roles = Roles.Admin + "," + Roles.Officer)]
    public async Task<IActionResult> AssignTasks(
        int calendarId)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var createdTasks =
                await toDoService.AssignCalendarTasksAsync(
                    calendarId,
                    userId);

            return Ok(new
            {
                calendarId,
                createdTasks
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (DBConcurrencyException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ValidationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }
}