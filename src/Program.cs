using EduHub.Api.Endpoints;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured. " +
        "Set it via environment variable ConnectionStrings__DefaultConnection or appsettings.Development.json.");
}

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapGet("/health", async (NpgsqlDataSource dataSource, CancellationToken ct) =>
{
    try
    {
        await using var cmd = dataSource.CreateCommand("SELECT 1;");
        await cmd.ExecuteScalarAsync(ct);
        return Results.Ok(new { status = "healthy" });
    }
    catch
    {
        return Results.Problem(
            type: "https://eduhub.example.com/problems/database-unavailable",
            title: "Database Unavailable",
            statusCode: StatusCodes.Status503ServiceUnavailable,
            detail: "Unable to connect to the PostgreSQL database.");
    }
});

app.MapRegistrationEndpoints();

app.Run();
