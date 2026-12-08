using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Security.Claims;
using HabitCheck.Api.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace HabitCheck.Api.Tests;

public class DailyCheckInTests
{
    private readonly SymmetricSecurityKey key = new(RandomNumberGenerator.GetBytes(32));

    private WebApplicationFactory<HabitsController> CreateApp() =>
        new WebApplicationFactory<HabitsController>()
            .WithWebHostBuilder(builder => builder.UseSetting("Storage", "Memory")
                .ConfigureServices(services => services.PostConfigure<JwtBearerOptions>("Bearer", options =>
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidIssuer = "habitcheck-tests",
                        ValidAudience = "habitcheck-api",
                        IssuerSigningKey = key
                    })));

    private void SignIn(HttpClient client, string subject)
    {
        var token = new JwtSecurityToken("habitcheck-tests", "habitcheck-api",
            claims: [new Claim("sub", subject)],
            expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
    }

    [Fact]
    public async Task RepeatingDailyCheckInReturnsConflictAndKeepsOneHistoryEntry()
    {
        await using var app = CreateApp();
        using var client = app.CreateClient();
        using var anonymous = await client.GetAsync("/api/habits");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        SignIn(client, "Demo A");
        using var authenticated = await client.GetAsync("/api/habits");
        Assert.Equal(HttpStatusCode.OK, authenticated.StatusCode);

        using var created = await client.PostAsJsonAsync("/api/habits", new { name = "Walk after lunch" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var habit = await created.Content.ReadFromJsonAsync<Habit>();
        Assert.NotNull(habit);
        Assert.Equal("Walk after lunch", habit.Name);
        Assert.Contains((await client.GetFromJsonAsync<Habit[]>("/api/habits"))!,
            listed => listed.Id == habit.Id && listed.Name == habit.Name);

        var path = $"/api/habits/{habit.Id}/check-ins";
        var date = new DateOnly(2026, 12, 4);
        using var first = await client.PostAsJsonAsync(path, new { date });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var duplicate = await client.PostAsJsonAsync(path, new { date });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var history = await client.GetFromJsonAsync<CheckInResponse[]>(path);
        Assert.NotNull(history);
        Assert.Equal(new CheckInResponse(habit.Id, date), Assert.Single(history));

        SignIn(client, "Demo B");
        Assert.DoesNotContain((await client.GetFromJsonAsync<Habit[]>("/api/habits"))!,
            listed => listed.Id == habit.Id);
        using var hiddenHabit = await client.GetAsync($"/api/habits/{habit.Id}");
        using var hiddenHistory = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, hiddenHabit.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hiddenHistory.StatusCode);
    }

    [Fact]
    public async Task OwnersCannotReadOrChangeEachOthersHabits()
    {
        await using var app = CreateApp();
        using var client = app.CreateClient();
        SignIn(client, "Demo B");
        Assert.Empty((await client.GetFromJsonAsync<Habit[]>("/api/habits"))!);
        const string sample = "/api/habits/1";
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(sample)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(sample + "/check-ins")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(sample + "/check-ins",
            new { date = "2026-12-04" })).StatusCode);

        using var created = await client.PostAsJsonAsync("/api/habits", new { name = "Walk", owner = "Demo A" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var owned = Assert.Single((await client.GetFromJsonAsync<Habit[]>("/api/habits"))!);
        Assert.Equal("Walk", owned.Name);
        SignIn(client, "Demo A");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/habits/{owned.Id}")).StatusCode);
        var history = await client.GetFromJsonAsync<CheckInResponse[]>(sample + "/check-ins");
        Assert.Equal(new DateOnly(2026, 1, 5), Assert.Single(history!).Date);
    }
}
