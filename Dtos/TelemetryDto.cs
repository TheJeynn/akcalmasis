namespace AKÇALMASİS.Dtos;

public record TelemetryRequestDto(
    string DeskId,
    string DeskName,
    bool IsOccupied,
    bool IsBreak,
    string? CardUid,
    double Temperature,
    int DistanceCm,
    bool Motion
);

public record WifiConfigDto(
    bool Enabled,
    string Ssid,
    string Password
);

public record TelemetryResponseDto(
    bool Ok,
    bool AccessGranted,
    bool? LockCommand,
    string? ReservedBy,
    WifiConfigDto WifiConfig
);

public record DeskResponseDto(
    string DeskId,
    string DeskName,
    string Status,
    bool IsOnline,
    bool AccessGranted,
    string? CardUid,
    string? ReservedBy,
    DateTime? ReservationEnd,
    string? WifiSsid,
    string? WifiPassword,
    double Temperature,
    int DistanceCm,
    bool Motion,
    DateTime? OccupiedSince,
    DateTime LastSeen
);

public record CreateReservationRequestDto(
    string DeskId,
    string StudentNumber,
    DateTime StartTime,
    DateTime EndTime
);

public record LockRequestDto(bool Lock);

public record TelemetryLogDto(
    DateTime Timestamp,
    double Temperature,
    bool IsOccupied
);