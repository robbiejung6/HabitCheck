using HabitCheck.Api;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddAuthentication("Bearer").AddJwtBearer(options => options.MapInboundClaims = false);
builder.Services.AddAuthorizationBuilder().AddPolicy("HabitOwner", policy => policy
    .RequireAuthenticatedUser()
    .RequireAssertion(context => !string.IsNullOrWhiteSpace(context.User.FindFirst("sub")?.Value)));
switch (builder.Configuration["Storage"] ?? "Memory")
{
    case "Memory":
        builder.Services.AddSingleton<IHabitStore, HabitStore>();
        break;
    case "Postgres":
        var settings = builder.Configuration.GetConnectionString("HabitCheck");
        if (string.IsNullOrWhiteSpace(settings))
            throw new InvalidOperationException("Set ConnectionStrings__HabitCheck before starting in Postgres mode.");
        var connection = new NpgsqlConnectionStringBuilder(settings) { SslMode = SslMode.VerifyFull };
        builder.Services.AddDbContext<PostgresHabitStore>(options => options.UseNpgsql(connection.ConnectionString));
        builder.Services.AddScoped<IHabitStore>(services => services.GetRequiredService<PostgresHabitStore>());
        break;
    default:
        throw new InvalidOperationException("Storage must be Memory or Postgres.");
}

var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers().RequireAuthorization("HabitOwner");

app.Run();
