using AKÇALMASİS.Admin;
using AKÇALMASİS.Data;
using AKÇALMASİS.Dtos;
using AKÇALMASİS.Models;
using AKÇALMASİS.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=smartdesk.db"));

builder.Services.AddHostedService<DeskBackgroundService>();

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
    var normalizedUid = string.IsNullOrWhiteSpace(req.CardUid) ? null : req.CardUid.Trim().ToUpperInvariant();

    var desk = await db.Desks.FindAsync(req.DeskId);
    if (desk is null)
    {
        desk = new Desk
        {
            DeskId = req.DeskId,
            DeskName = req.DeskName
        };
        db.Desks.Add(desk);
    }

    if (!desk.IsOccupied && req.IsOccupied)
        desk.OccupiedSince = now;
    else if (!req.IsOccupied)
        desk.OccupiedSince = null;

    // Cihaz bekleyen kilit komutunu uyguladıysa komutu temizle
    // (fiziksel buton ile web kilidi birbirini ezmesin)
    if (desk.PendingLockCommand.HasValue && desk.PendingLockCommand == req.IsBreak)
        desk.PendingLockCommand = null;

    desk.DeskName = req.DeskName;
    desk.IsOccupied = req.IsOccupied;
    desk.IsBreak = req.IsBreak;
    desk.CardUid = normalizedUid;
    desk.Temperature = req.Temperature;
    desk.DistanceCm = req.DistanceCm;
    desk.Motion = req.Motion;
    desk.LastSeen = now;

    // Aktif/mevcut randevu kontrolü
    var reservation = await db.Reservations
        .Include(r => r.User)
        .Where(r => r.DeskId == req.DeskId
                    && (r.Status == "PENDING" || r.Status == "ACTIVE")
                    && r.StartTime <= now.AddMinutes(15)
                    && r.EndTime > now)
        .OrderBy(r => r.StartTime)
        .FirstOrDefaultAsync();

    var matchedUser = normalizedUid is not null
        ? await db.Users.FirstOrDefaultAsync(u => u.CardUid.ToUpper() == normalizedUid)
        : null;

    bool accessGranted = false;
    string? reservedBy = reservation?.User?.FullName;
    DateTime? reservationEnd = reservation?.EndTime;
    var wifiConfig = new WifiConfigDto(false, "", "");

    if (normalizedUid is not null)
    {
        if (reservation is not null)
        {
            if (reservation.User is not null &&
                string.Equals(reservation.User.CardUid, normalizedUid, StringComparison.OrdinalIgnoreCase))
            {
                reservation.Status = "ACTIVE";
                accessGranted = true;
                reservedBy = reservation.User.FullName;
                reservationEnd = reservation.EndTime;

                var firstToken = reservation.User.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "OGRENCI";
                var ssid = $"{req.DeskId}-{firstToken.ToUpperInvariant()}";
                wifiConfig = new WifiConfigDto(true, ssid, reservation.User.PersonalWifiPassword);
            }
            else
            {
                // Yanlış kart: erişim yok, servo kilitlenmez
                accessGranted = false;
                desk.PendingLockCommand = false;
            }
        }
        else if (matchedUser is not null)
        {
            // Randevusuz (walk-in) kayıtlı kullanıcı kartı
            accessGranted = true;
            reservedBy = matchedUser.FullName;
            var firstToken = matchedUser.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "OGRENCI";
            var ssid = $"{req.DeskId}-{firstToken.ToUpperInvariant()}";
            wifiConfig = new WifiConfigDto(true, ssid, matchedUser.PersonalWifiPassword);
        }
    }
    else if (reservation is not null && reservation.Status == "ACTIVE")
    {
        // Kart çekildiyse oturumu ve Wi-Fi yayınını sonlandır
        reservation.Status = "COMPLETED";
    }

    desk.AccessGranted = accessGranted;
    desk.ReservedBy = accessGranted ? reservedBy : reservation?.User?.FullName;
    desk.ReservationEnd = reservationEnd;
    desk.WifiSsid = wifiConfig.Enabled ? wifiConfig.Ssid : null;
    desk.WifiPassword = wifiConfig.Enabled ? wifiConfig.Password : null;

    if (req.IsBreak && accessGranted)
        desk.Status = "BREAK";
    else if (req.IsOccupied)
        desk.Status = "OCCUPIED";
    else if (reservation is not null && reservation.Status == "PENDING")
        desk.Status = "RESERVED";
    else
        desk.Status = "AVAILABLE";

    // Zaman serisi logu (her 30 saniyede bir veya doluluk değiştiğinde kaydet)
    var lastLog = await db.TelemetryLogs
        .Where(l => l.DeskId == req.DeskId)
        .OrderByDescending(l => l.Id)
        .FirstOrDefaultAsync();

    if (lastLog is null || (now - lastLog.Timestamp).TotalSeconds >= 30 || lastLog.IsOccupied != req.IsOccupied)
    {
        db.TelemetryLogs.Add(new TelemetryLog
        {
            DeskId = req.DeskId,
            Temperature = req.Temperature,
            IsOccupied = req.IsOccupied,
            Timestamp = now
        });
    }

    await db.SaveChangesAsync();

    // Yetkisiz kartta asla lockCommand = true dönme
    bool? responseLockCommand = desk.PendingLockCommand;
    if (responseLockCommand == true && !accessGranted)
        responseLockCommand = false;

    return Results.Ok(new TelemetryResponseDto(
        true,
        accessGranted,
        responseLockCommand,
        reservedBy,
        wifiConfig
    ));
});

app.MapGet("/api/desks", async (AppDbContext db) =>
{
    var now = DateTime.UtcNow;
    var desks = await db.Desks.OrderBy(d => d.DeskId).ToListAsync();

    var result = desks.Select(d =>
    {
        var isOnline = (now - d.LastSeen).TotalSeconds <= 10;
        return new DeskResponseDto(
            d.DeskId,
            d.DeskName,
            d.Status,
            isOnline,
            d.AccessGranted,
            d.CardUid,
            d.ReservedBy,
            d.ReservationEnd,
            d.WifiSsid,
            d.WifiPassword,
            d.Temperature,
            d.DistanceCm,
            d.Motion,
            d.OccupiedSince,
            d.LastSeen
        );
    });

    return Results.Ok(result);
});

app.MapPost("/api/desks/{deskId}/lock", async (string deskId, LockRequestDto req, AppDbContext db) =>
{
    var desk = await db.Desks.FindAsync(deskId);
    if (desk is null)
        return Results.NotFound(new { message = "Masa bulunamadı." });

    if (req.Lock && !desk.AccessGranted)
        return Results.BadRequest(new { message = "Onaylı aktif kart olmadan mola kilidi aktif edilemez." });

    desk.PendingLockCommand = req.Lock;
    if (!req.Lock)
        desk.IsBreak = false;

    await db.SaveChangesAsync();
    return Results.Ok(new { ok = true, deskId = desk.DeskId, pendingLockCommand = desk.PendingLockCommand });
});

app.MapGet("/api/desks/{deskId}/logs", async (string deskId, AppDbContext db) =>
{
    var logs = await db.TelemetryLogs
        .Where(l => l.DeskId == deskId)
        .OrderByDescending(l => l.Id)
        .Take(50)
        .OrderBy(l => l.Id)
        .Select(l => new TelemetryLogDto(l.Timestamp, l.Temperature, l.IsOccupied))
        .ToListAsync();

    return Results.Ok(logs);
});

app.MapGet("/api/reservations", async (AppDbContext db) =>
{
    var items = await db.Reservations
        .Include(r => r.User)
        .OrderByDescending(r => r.StartTime)
        .Take(30)
        .Select(r => new
        {
            r.Id,
            r.DeskId,
            StudentName = r.User != null ? r.User.FullName : "",
            StudentNumber = r.User != null ? r.User.StudentNumber : "",
            // SQLite tarihleri Kind=Unspecified döndürür; UTC işaretle ki tarayıcı doğru saati göstersin
            StartTime = DateTime.SpecifyKind(r.StartTime, DateTimeKind.Utc),
            EndTime = DateTime.SpecifyKind(r.EndTime, DateTimeKind.Utc),
            r.Status
        })
        .ToListAsync();

    return Results.Ok(items);
});

app.MapPost("/api/reservations", async (CreateReservationRequestDto req, AppDbContext db) =>
{
    if (req.EndTime <= req.StartTime)
        return Results.BadRequest(new { message = "Bitiş saati başlangıç saatinden büyük olmalıdır." });

    var user = await db.Users.FirstOrDefaultAsync(u => u.StudentNumber == req.StudentNumber);
    if (user is null)
        return Results.NotFound(new { message = "Öğrenci numarası bulunamadı." });

    var conflict = await db.Reservations.AnyAsync(r =>
        r.DeskId == req.DeskId
        && (r.Status == "PENDING" || r.Status == "ACTIVE")
        && r.StartTime < req.EndTime
        && r.EndTime > req.StartTime);

    if (conflict)
        return Results.Conflict(new { message = "Seçilen saat aralığında bu masa için çakışan bir randevu var." });

    var reservation = new Reservation
    {
        DeskId = req.DeskId,
        UserId = user.Id,
        StartTime = req.StartTime.ToUniversalTime(),
        EndTime = req.EndTime.ToUniversalTime(),
        Status = "PENDING"
    };

    db.Reservations.Add(reservation);
    await db.SaveChangesAsync();

    return Results.Ok(new { ok = true, reservation.Id, reservation.Status });
});

app.MapAdminEndpoints();

// ESP32'nin aynı ağdan (telefon hotspot) erişebilmesi için tüm arayüzleri dinle
app.Urls.Add("http://0.0.0.0:5000");

app.Run();