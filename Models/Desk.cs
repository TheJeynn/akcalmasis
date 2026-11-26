using System.ComponentModel.DataAnnotations;

namespace AKÇALMASİS.Models;

public class Desk
{
    [Key]
    public string DeskId { get; set; } = string.Empty;

    public string DeskName { get; set; } = string.Empty;

    public string Status { get; set; } = "AVAILABLE"; // AVAILABLE | RESERVED | OCCUPIED | BREAK

    public bool IsOccupied { get; set; }

    public bool IsBreak { get; set; }

    public bool AccessGranted { get; set; }

    public bool? PendingLockCommand { get; set; }

    public string? CardUid { get; set; }

    public string? ReservedBy { get; set; }

    public DateTime? ReservationEnd { get; set; }

    public string? WifiSsid { get; set; }

    public string? WifiPassword { get; set; }

    public double Temperature { get; set; }

    public int DistanceCm { get; set; }

    public bool Motion { get; set; }

    public DateTime? OccupiedSince { get; set; }

    public DateTime LastSeen { get; set; } = DateTime.UtcNow;
}