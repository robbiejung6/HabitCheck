using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace HabitCheck.Api.Controllers;

[ApiController]
[Route("api/habits")]
public class HabitsController(IHabitStore habits) : ControllerBase
{
    private string Owner => User.FindFirst("sub")!.Value;

    [HttpGet]
    public Habit[] Get() => habits.List(Owner);

    [HttpGet("{id:int}")]
    public ActionResult<Habit> GetById(int id) =>
        habits.Find(Owner, id) is { } habit ? Ok(habit) : NotFound();

    [HttpPost]
    public ActionResult<Habit> Create(CreateHabitRequest request)
    {
        var habit = habits.Add(Owner, request.Name.Trim());
        return CreatedAtAction(nameof(GetById), new { id = habit.Id }, habit);
    }

    [HttpGet("{id:int}/check-ins")]
    [ProducesResponseType<CheckInResponse[]>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<CheckInResponse[]> GetCheckIns(int id)
    {
        if (habits.Find(Owner, id) is not { } habit)
            return NotFound();

        return habits.ListCheckInDates(habit)
            .Select(date => new CheckInResponse(id, date)).ToArray();
    }

    [HttpPost("{id:int}/check-ins")]
    [ProducesResponseType<CheckInResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<CheckInResponse> CreateCheckIn(int id, CreateCheckInRequest request)
    {
        if (habits.Find(Owner, id) is not { } habit)
            return NotFound();

        if (!habits.TryAddCheckIn(habit, request.Date))
            return Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "This habit already has a check-in for that date.");

        return Created($"{Request.PathBase}/api/habits/{id}/check-ins/{request.Date:yyyy-MM-dd}",
            new CheckInResponse(id, request.Date));
    }
}

public record CreateHabitRequest([Required, StringLength(100)] string Name);

/// <summary>Calendar date on which the habit was completed.</summary>
public sealed record CreateCheckInRequest
{
    public required DateOnly Date { get; init; }
}

/// <summary>A recorded daily completion for one habit.</summary>
public sealed record CheckInResponse(int HabitId, DateOnly Date);
