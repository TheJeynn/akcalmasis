using System.ComponentModel.DataAnnotations;

namespace AKÇALMASİS.Models;

public class Reservation
{
    public int Id { get; set; }

    [Required]
    public string DeskId { get; set; } = string.Empty;

    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public string Status { get; set; } = "PENDING"; // PENDING | ACTIVE | COMPLETED | CANCELLED
}