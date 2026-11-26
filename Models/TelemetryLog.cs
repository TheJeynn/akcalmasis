namespace AKÇALMASİS.Models;

public class TelemetryLog
{
    public int Id { get; set; }

    public string DeskId { get; set; } = string.Empty;

    public double Temperature { get; set; }

    public bool IsOccupied { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}