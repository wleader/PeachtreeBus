using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PeachtreeBus.DatabaseTesting.EfCore;

public class AuditLog
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; init; }
    public DateTime Occurred { get; init; }
    [MaxLength(4000)]
    public string Message { get; init; } = string.Empty;
}
