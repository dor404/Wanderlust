using System.ComponentModel.DataAnnotations;

namespace TravelAgency.Web.Models;

public class EmailLog
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string ToAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string Body { get; set; } = string.Empty;

    public bool IsSent { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? SentAt { get; set; }

    public string? ErrorMessage { get; set; }
}
