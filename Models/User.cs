using System.ComponentModel.DataAnnotations;

namespace AKÇALMASİS.Models;

public class User
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string StudentNumber { get; set; } = string.Empty;

    [Required]
    public string CardUid { get; set; } = string.Empty;

    public string PersonalWifiPassword { get; set; } = "masa2026";
}