using EnterpriseCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Configure ConnectionStrings__Postgres");
builder.WebHost.UseUrls("http://127.0.0.1:5080");
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connection));
builder.Services.AddSingleton<PostgresStore>();

var app = builder.Build();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/purchases", async (PostgresStore store, CancellationToken token) =>
    Results.Ok(await store.List(token)));
app.MapPost("/api/purchases", async (CreateRequest input, PostgresStore store, CancellationToken token) =>
{
    if (!Workflow.Valid(input)) return Results.BadRequest(new { error = "Title and positive amount (maximum 1,000,000; two decimals) required." });
    var purchase = await store.Create(input, token);
    return Results.Created($"/api/purchases/{purchase.Id}/history", purchase);
});
app.MapPatch("/api/purchases/{id:guid}/status", async (Guid id, MoveRequest input, PostgresStore store, CancellationToken token) =>
{
    if (input.Version < 1 || string.IsNullOrWhiteSpace(input.Target)) return Results.BadRequest(new { error = "Target and version required." });
    var (purchase, error) = await store.Move(id, input, token);
    if (purchase is not null) return Results.Ok(purchase);
    if (error == "missing") return Results.NotFound();
    return Results.Conflict(new { error });
});
app.MapGet("/api/purchases/{id:guid}/history", async (Guid id, PostgresStore store, CancellationToken token) =>
    Results.Ok(await store.History(id, token)));
app.Run();
