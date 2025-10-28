using System.ComponentModel.DataAnnotations;

namespace Domain.Entities;

public class Account
{
    public long Id { get; set; }
    [Required, MaxLength(32)] public string Number { get; set; } = default!;
    [MaxLength(128)] public string? Name { get; set; }
    public decimal Balance { get; set; }
    [MaxLength(16)] public string Status { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}