using System;
using System.Collections.Generic;

namespace ekz.Data;

public partial class Collection
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<Service> Services { get; set; } = new List<Service>();
}
