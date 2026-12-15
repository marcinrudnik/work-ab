using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Rezerwo.Api.Infrastructure;

namespace Rezerwo.Api.Tests;

// Finance week (OpenWiki workshop: openwiki/week-policy.md, section finance-week):
// Monday 06:00 local time (inclusive) until the next Monday 06:00 (exclusive), in each
// office's own time zone. The tested week 2026-03-23..30 contains the start of DST on
// Sunday 2026-03-29, so each boundary has its own UTC offset:
//   Warsaw: 2026-03-23T05:00Z (+01:00) .. 2026-03-30T04:00Z (+02:00)
//   Lisbon: 2026-03-23T06:00Z (+00:00) .. 2026-03-30T05:00Z (+01:00)
// Converting the end with the start offset would give 05:00Z (Warsaw) and 06:00Z (Lisbon);
// the end-boundary bookings below would then be counted.
// The seed data generated for the factory clock (2026-12-01) has no bookings in March or
// April 2026. Room ids come from SqliteExtensions.SeedAsync.
[TestFixture]
public sealed class WeeklyRoomCountTests
{
    // Warsaw (office 1); Bzura (6) is inactive and never listed.
    private const int Wisla = 1, Odra = 2, Warta = 3, Narew = 4, Pilica = 5;

    // Lisbon (office 2).
    private const int Tejo = 7, Douro = 8, Sado = 9;

    // Both offices in the week 2026-03-23..30.
    private static readonly Dictionary<int, int> WeekOfMarch23 = new()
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

    [TestCase("2026-03-26T12:00:00Z", TestName = "Mid-week clock counts the week of 23-30 March")]
    [TestCase(
        "2026-03-30T03:30:00Z",
        TestName = "Monday before 06:00 local time in both offices still counts the previous week"
    )]
    public async Task Rooms_return_confirmed_bookings_starting_in_week_of_march_23(string now)
    {
        using var app = await CreateAppAsync(now);
        using var client = app.CreateClient();

        Assert.That(await CountsAsync(client, "/rooms"), Is.EquivalentTo(WeekOfMarch23));
    }

    [Test]
    public async Task One_instant_after_warsaw_start_and_before_lisbon_start_of_week_of_march_23()
    {
        // 05:30Z = 06:30 in Warsaw (week 23-30) and 05:30 in Lisbon (week 16-23).
        using var app = await CreateAppAsync("2026-03-23T05:30:00Z");
        using var client = app.CreateClient();

        Assert.That(
            await CountsAsync(client, "/rooms"),
            Is.EquivalentTo(
                new Dictionary<int, int>
                {
                    [Wisla] = 2,
                    [Odra] = 1,
                    [Warta] = 0,
                    [Narew] = 0,
                    [Pilica] = 0,
                    [Tejo] = 0,
                    [Douro] = 0,
                    [Sado] = 1,
                }
            )
        );
    }

    [Test]
    public async Task One_instant_after_warsaw_end_and_before_lisbon_end_of_week_of_march_23()
    {
        // 04:30Z = 06:30 in Warsaw (week 30 March-6 April) and 05:30 in Lisbon (week 23-30).
        using var app = await CreateAppAsync("2026-03-30T04:30:00Z");
        using var client = app.CreateClient();

        Assert.That(
            await CountsAsync(client, "/rooms"),
            Is.EquivalentTo(
                new Dictionary<int, int>
                {
                    [Wisla] = 0,
                    [Odra] = 1,
                    [Warta] = 0,
                    [Narew] = 1,
                    [Pilica] = 0,
                    [Tejo] = 2,
                    [Douro] = 0,
                    [Sado] = 0,
                }
            )
        );
    }

    [Test]
    public async Task Office_filter_keeps_counts()
    {
        using var app = await CreateAppAsync("2026-03-26T12:00:00Z");
        using var client = app.CreateClient();

        Assert.That(
            await CountsAsync(client, "/rooms?officeId=2"),
            Is.EquivalentTo(new Dictionary<int, int> { [Tejo] = 2, [Douro] = 0, [Sado] = 0 })
        );
    }

    [Test]
    public async Task Equipment_filter_ignores_case_and_keeps_counts()
    {
        using var app = await CreateAppAsync("2026-03-26T12:00:00Z");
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
        using var app = await CreateAppAsync("2026-03-26T12:00:00Z");
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", "1");

        foreach (
            var path in new[]
            {
                "/offices",
                $"/rooms/{Wisla}/availability?date=2026-03-26",
                "/bookings",
            }
        )
        {
            var response = await client.GetAsync(path);
            Assert.That(response.IsSuccessStatusCode, Is.True, path);
            Assert.That(
                await response.Content.ReadAsStringAsync(),
                Does.Not.Contain("weekly_booking_count"),
                path
            );
        }

        client.DefaultRequestHeaders.Remove("X-User-Id");
        client.DefaultRequestHeaders.Add("X-User-Id", "9");
        var created = await client.PostAsJsonAsync(
            "/admin/rooms",
            new
            {
                officeId = 1,
                name = "Test",
                capacity = 4,
                hourlyRateMinor = 4000,
                equipment = Array.Empty<string>(),
            }
        );
        Assert.That(created.IsSuccessStatusCode, Is.True, "/admin/rooms");
        Assert.That(
            await created.Content.ReadAsStringAsync(),
            Does.Not.Contain("weekly_booking_count"),
            "/admin/rooms"
        );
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

        // Warsaw, week 2026-03-23T05:00Z .. 2026-03-30T04:00Z
        await InsertAsync(c, Wisla, "2026-03-23T05:00:00Z", "confirmed"); // start boundary: counted
        await InsertAsync(c, Wisla, "2026-03-26T10:00:00Z", "confirmed"); // counted
        await InsertAsync(c, Wisla, "2026-03-26T12:00:00Z", "cancelled"); // cancelled: not counted
        await InsertAsync(c, Warta, "2026-03-23T04:30:00Z", "confirmed"); // starts before, ends inside
        await InsertAsync(c, Odra, "2026-03-30T03:00:00Z", "confirmed"); // after DST change: counted
        await InsertAsync(c, Odra, "2026-03-30T04:00:00Z", "confirmed"); // end boundary: next week
        await InsertAsync(c, Narew, "2026-03-31T10:00:00Z", "confirmed"); // next week

        // Lisbon, week 2026-03-23T06:00Z .. 2026-03-30T05:00Z
        await InsertAsync(c, Sado, "2026-03-23T05:30:00Z", "confirmed"); // starts before, ends inside
        await InsertAsync(c, Tejo, "2026-03-23T06:00:00Z", "confirmed"); // start boundary: counted
        await InsertAsync(c, Tejo, "2026-03-30T04:00:00Z", "confirmed"); // after DST change: counted
        await InsertAsync(c, Tejo, "2026-03-30T05:00:00Z", "confirmed"); // end boundary: next week
        await InsertAsync(c, Douro, "2026-03-25T10:00:00Z", "cancelled"); // cancelled: not counted

        app.Clock.AdjustTime(DateTimeOffset.Parse(now));
        return app;
    }

    private static Task InsertAsync(
        Microsoft.Data.Sqlite.SqliteConnection c,
        int room,
        string startsAtUtc,
        string status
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
                end = start.AddHours(1),
                status,
                created = start.AddDays(-2),
                cancelled = status == "cancelled" ? start.AddHours(-1) : (DateTime?)null,
            }
        );
    }
}
