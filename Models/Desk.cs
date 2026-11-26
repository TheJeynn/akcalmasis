using System.ComponentModel.DataAnnotations;

namespace AKÇALMASİS.Models;

public class Desk
{
    [Key]
    public string DeskId { get; set; } = string.Empty; // Örn: "MASA-01"

    public string DeskName { get; set; } = string.Empty; // Örn: "Çalışma Masası 1"

    public bool IsOccupied { get; set; }

    public bool IsBreak { get; set; }

    public bool PendingLockCommand { get; set; }

    public string? CardUid { get; set; }

    public double Temperature { get; set; }

    public int DistanceCm { get; set; }

    public bool Motion { get; set; }

    public DateTime? OccupiedSince { get; set; }

    public DateTime LastSeen { get; set; } = DateTime.UtcNow;
}