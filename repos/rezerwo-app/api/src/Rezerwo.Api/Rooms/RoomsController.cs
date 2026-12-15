using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rezerwo.Api.Infrastructure;
using Rezerwo.Finance.Weeks;

namespace Rezerwo.Api.Rooms;

[ApiController, Route("rooms")]
public class RoomsController(Db db, TimeProvider time) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<Room>> List(
        [FromQuery] int? officeId,
        [FromQuery] string? equipment
    )
    {
        await using var c = db.Open();
        var rows = (
            await c.QueryAsync<RoomRow>(
                "SELECT r.id,r.office_id,r.name,r.capacity,r.hourly_rate_minor,r.equipment,"
                    + "r.is_active,o.time_zone FROM rooms r JOIN offices o ON o.id=r.office_id "
                    + "WHERE (@officeId IS NULL OR r.office_id=@officeId) AND r.is_active=1",
                new { officeId }
            )
        )
            .Select(r => new
            {
                r,
                Equipment = JsonSerializer.Deserialize<string[]>(r.equipment ?? "[]")
                    ?? Array.Empty<string>(),
            })
            .Where(r =>
                equipment is null
                || r.Equipment.Contains(equipment, StringComparer.OrdinalIgnoreCase)
            )
            .ToList();

        var now = time.GetUtcNow();
        var counts = new Dictionary<int, int>();
        // Bounds are computed once per selected office, in that office's time zone.
        foreach (var office in rows.GroupBy(r => (r.r.office_id, r.r.time_zone)))
        {
            var (start, end) = CurrentWeekUtc(
                now,
                TimeZoneInfo.FindSystemTimeZoneById(office.Key.time_zone)
            );
            var officeCounts = await c.QueryAsync<RoomCountRow>(
                "SELECT room_id,COUNT(*) booking_count FROM bookings "
                    + "WHERE room_id IN @ids AND status='confirmed' "
                    + "AND starts_at_utc >= @start AND starts_at_utc < @end GROUP BY room_id",
                new
                {
                    ids = office.Select(r => r.r.id).ToArray(),
                    start,
                    end,
                }
            );
            foreach (var count in officeCounts)
                counts[count.room_id] = count.booking_count;
        }

        return rows.Select(r => new Room(
            r.r.id,
            r.r.office_id,
            r.r.name,
            r.r.capacity,
            r.r.hourly_rate_minor,
            r.Equipment.Length > 0 ? r.Equipment : null,
            r.r.is_active != 0,
            counts.GetValueOrDefault(r.r.id)
        ));
    }

    // Finance week (OpenWiki workshop: openwiki/week-policy.md#finance-week):
    // Monday 06:00 local time, inclusive, until 06:00 local time the next Monday, exclusive.
    private static (DateTime start, DateTime end) CurrentWeekUtc(
        DateTimeOffset now,
        TimeZoneInfo zone
    )
    {
        // LocalDay returns the office's local date (DateOnly), not a UTC instant.
        // Bounds returns local (Kind Unspecified) Monday 06:00 and the next Monday 06:00.
        var day = FinanceWeek.LocalDay(now, zone);
        var (start, end) = FinanceWeek.Bounds(day, zone);
        // Before Monday 06:00 local time the previous finance week is still current.
        if (TimeZoneInfo.ConvertTime(now, zone).DateTime < start)
            (start, end) = FinanceWeek.Bounds(day.AddDays(-7), zone);
        // Convert each bound separately: a DST change inside the week shifts the UTC offset.
        return (TimeZoneInfo.ConvertTimeToUtc(start, zone), TimeZoneInfo.ConvertTimeToUtc(end, zone));
    }

    [HttpGet("{id:int}/availability")]
    public async Task<IActionResult> Availability(int id, [FromQuery] DateOnly date)
    {
        await using var c = db.Open();
        var zoneId = await c.ExecuteScalarAsync<string>(
            "SELECT o.time_zone FROM rooms r JOIN offices o ON o.id=r.office_id WHERE r.id=@id",
            new { id }
        );
        if (zoneId is null)
            return new NotFoundResult();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var localStart = new DateTimeOffset(
            date.ToDateTime(TimeOnly.MinValue),
            zone.GetUtcOffset(date.ToDateTime(TimeOnly.MinValue))
        ).ToUniversalTime();
        var day = FinanceWeek.LocalDay(localStart, zone);
        var localEnd = FinanceWeek.FollowingMidnightUtc(day, zone);
        var rows = await c.QueryAsync<object>(
            "SELECT starts_at_utc startsAtUtc,ends_at_utc endsAtUtc FROM bookings "
                + "WHERE room_id=@id AND status='confirmed' AND starts_at_utc < @end "
                + "AND ends_at_utc > @start ORDER BY starts_at_utc",
            new
            {
                id,
                start = localStart.UtcDateTime,
                end = localEnd.UtcDateTime,
            }
        );
        return Ok(rows);
    }
}

file sealed record RoomRow(
    int id,
    int office_id,
    string name,
    int capacity,
    int hourly_rate_minor,
    string? equipment,
    int is_active,
    string time_zone
);

file sealed record RoomCountRow(int room_id, int booking_count);
