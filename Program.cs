using AKÇALMASİS.Data;
using AKÇALMASİS.Dtos;
using AKÇALMASİS.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=smartdesk.db"));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost("/api/desks/telemetry", async (TelemetryRequestDto req, AppDbContext db) =>
{
    var now = DateTime.UtcNow;
    var desk = await db.Desks.FindAsync(req.DeskId);

    if (desk is null)
    {
        desk = new Desk
        {
            DeskId = req.DeskId,
            DeskName = req.DeskName,
            IsOccupied = req.IsOccupied,
            IsBreak = req.IsBreak,
            PendingLockCommand = req.IsBreak,
            CardUid = req.CardUid,
            Temperature = req.Temperature,
            DistanceCm = req.DistanceCm,
            Motion = req.Motion,
            OccupiedSince = req.IsOccupied ? now : null,
            LastSeen = now
        };
        db.Desks.Add(desk);
    }
    else
    {
        if (!desk.IsOccupied && req.IsOccupied)
            desk.OccupiedSince = now;
        else if (!req.IsOccupied)
            desk.OccupiedSince = null;

        // Fiziksel butonla mola durumu değiştiyse bekleyen komutu senkronize et
        if (desk.IsBreak != req.IsBreak)
            desk.PendingLockCommand = req.IsBreak;

        desk.DeskName = req.DeskName;
        desk.IsOccupied = req.IsOccupied;
        desk.IsBreak = req.IsBreak;
        desk.CardUid = req.CardUid;
        desk.Temperature = req.Temperature;
        desk.DistanceCm = req.DistanceCm;
        desk.Motion = req.Motion;
        desk.LastSeen = now;
    }

    await db.SaveChangesAsync();

    return Results.Ok(new TelemetryResponseDto(true, desk.PendingLockCommand));
});

app.MapGet("/api/desks", async (AppDbContext db) =>
{
    var now = DateTime.UtcNow;
    var desks = await db.Desks.OrderBy(d => d.DeskId).ToListAsync();

    var result = desks.Select(d =>
    {
        var isOnline = (now - d.LastSeen).TotalSeconds <= 10;
        var status = d.IsBreak ? "BREAK" : (d.IsOccupied ? "OCCUPIED" : "AVAILABLE");

        return new DeskResponseDto(
            d.DeskId,
            d.DeskName,
            status,
            isOnline,
            d.CardUid,
            d.Temperature,
            d.DistanceCm,
            d.Motion,
            d.OccupiedSince,
            d.LastSeen
        );
    });

    return Results.Ok(result);
});

app.Run();