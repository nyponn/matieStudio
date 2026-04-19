using System;
using System.Collections.Generic;

namespace ekz.Data;

public partial class Review
{
    public int Id { get; set; }

    public int? ClientId { get; set; }

    public int? MasterId { get; set; }

    public int? ServiceId { get; set; }

    public int? Rating { get; set; }

    public string? Comment { get; set; }

    public string? ReviewType { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User? Client { get; set; }

    public virtual Master? Master { get; set; }

    public virtual Service? Service { get; set; }
}
