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

public record TelemetryResponseDto(
    bool Ok,
    bool LockCommand
);

public record DeskResponseDto(
    string DeskId,
    string DeskName,
    string Status,
    bool IsOnline,
    string? CardUid,
    double Temperature,
    int DistanceCm,
    bool Motion,
    DateTime? OccupiedSince,
    DateTime LastSeen
);