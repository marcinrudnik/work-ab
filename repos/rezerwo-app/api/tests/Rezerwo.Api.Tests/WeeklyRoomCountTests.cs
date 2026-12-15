using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Rezerwo.Api.Infrastructure;

namespace Rezerwo.Api.Tests;

// Finance week: Monday 06:00 local time (inclusive) until the next Monday 06:00 (exclusive),
// in each office's own time zone. The tested week (2026-10-19..26) contains the end of DST
// on Sunday 2026-10-25, so its boundaries have different UTC offsets.
//   Warsaw: 2026-10-19T04:00Z .. 2026-10-26T05:00Z
//   Lisbon: 2026-10-19T05:00Z .. 2026-10-26T06:00Z
// The seed data generated for the factory clock (2026-12-01) has no bookings in that week.
[TestFixture]
public sealed class WeeklyRoomCountTests
{
    private const int Wisla = 1, Odra = 2, Warta = 3, Narew = 4, Pilica = 5;
    private const int Tejo = 7, Douro = 8, Sado = 9;

    private static readonly Dictionary<int, int> AllRooms = new()
    {
        [Wisla] = 2,
        [Odra] = 1,
        [Warta] = 0,
        [Narew] = 0,
        [Pilica] = 0,
        [Tejo] = 2,
        [Douro] = 0,
        [Sado] = 0,
    };

    [TestCase("2026-10-21T12:00:00Z", TestName = "Mid-week clock")]
    [TestCase("2026-10-26T04:30:00Z", TestName = "Monday before 06:00 local time")]
    public async Task Rooms_return_confirmed_bookings_starting_in_each_office_week(string now)
    {
        using var app = await CreateAppAsync(now);
        using var client = app.CreateClient();

        Assert.That(await CountsAsync(client, "/rooms"), Is.EquivalentTo(AllRooms));
    }

    [Test]
    public async Task Office_filter_keeps_counts()
    {
        using var app = await CreateAppAsync("2026-10-21T12:00:00Z");
        using var client = app.CreateClient();

        Assert.That(
            await CountsAsync(client, "/rooms?officeId=2"),
            Is.EquivalentTo(new Dictionary<int, int> { [Tejo] = 2, [Douro] = 0, [Sado] = 0 })
        );
    }

    [Test]
    public async Task Equipment_filter_ignores_case_and_keeps_counts()
    {
        using var app = await CreateAppAsync("2026-10-21T12:00:00Z");
        using var client = app.CreateClient();

        Assert.That(
            await CountsAsync(client, "/rooms?equipment=TABLICA"),
            Is.EquivalentTo(
                new Dictionary<int, int> { [Wisla] = 2, [Odra] = 1, [Warta] = 0, [Douro] = 0 }
            )
        );
    }

    [Test]
    public async Task Only_room_list_returns_weekly_count()
    {
        using var app = await CreateAppAsync("2026-10-21T12:00:00Z");
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", "1");

        foreach (
            var path in new[] { "/offices", $"/rooms/{Wisla}/availability?date=2026-10-22" }
        )
            Assert.That(await client.GetStringAsync(path), Does.Not.Contain("weekly_booking_count"), path);
    }

    private static async Task<Dictionary<int, int>> CountsAsync(HttpClient client, string path)
    {
        var rooms = await client.GetFromJsonAsync<JsonElement[]>(path);
        return rooms!.ToDictionary(
            room => room.GetProperty("id").GetInt32(),
            room => room.GetProperty("weekly_booking_count").GetInt32()
        );
    }

    private static async Task<ApiFactory> CreateAppAsync(string now)
    {
        var app = new ApiFactory();
        var db = app.Services.GetRequiredService<Db>();
        await using var c = db.Open();

        // Warsaw
        await InsertAsync(c, Wisla, "2026-10-19T04:00:00Z", "confirmed"); // start boundary: counted
        await InsertAsync(c, Wisla, "2026-10-22T10:00:00Z", "confirmed"); // counted
        await InsertAsync(c, Wisla, "2026-10-26T05:00:00Z", "confirmed"); // end boundary: not counted
        await InsertAsync(c, Wisla, "2026-10-19T03:00:00Z", "confirmed", hours: 3); // overlaps only
        await InsertAsync(c, Wisla, "2026-10-21T10:00:00Z", "cancelled");
        await InsertAsync(c, Odra, "2026-10-26T04:59:00Z", "confirmed"); // after DST change: counted
        await InsertAsync(c, Warta, "2026-10-20T10:00:00Z", "cancelled");

        // Lisbon
        await InsertAsync(c, Tejo, "2026-10-19T04:30:00Z", "confirmed"); // in Warsaw's week only
        await InsertAsync(c, Tejo, "2026-10-19T05:00:00Z", "confirmed"); // start boundary: counted
        await InsertAsync(c, Tejo, "2026-10-26T05:30:00Z", "confirmed"); // counted
        await InsertAsync(c, Tejo, "2026-10-26T06:00:00Z", "confirmed"); // end boundary: not counted

        app.Clock.AdjustTime(DateTimeOffset.Parse(now));
        return app;
    }

    private static Task InsertAsync(
        Microsoft.Data.Sqlite.SqliteConnection c,
        int room,
        string startsAtUtc,
        string status,
        int hours = 1
    )
    {
        var start = DateTimeOffset.Parse(startsAtUtc).UtcDateTime;
        return c.ExecuteAsync(
            "INSERT INTO bookings(room_id,organizer_id,cost_center_id,title,attendees_count,"
                + "starts_at_utc,ends_at_utc,status,cost_minor,created_at_utc,cancelled_at_utc) "
                + "VALUES(@room,1,1,'Test tygodnia',1,@start,@end,@status,0,@created,@cancelled)",
            new
            {
                room,
                start,
                end = start.AddHours(hours),
                status,
                created = start.AddDays(-2),
                cancelled = status == "cancelled" ? start.AddHours(-1) : (DateTime?)null,
            }
        );
    }
}
