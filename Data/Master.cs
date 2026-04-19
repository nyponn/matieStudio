using System;
using System.Collections.Generic;

namespace ekz.Data;

public partial class Master
{
    public int Id { get; set; }

    public int? QualificationLevel { get; set; }

    public bool? PromotionRequested { get; set; }

    public DateTime? PromotionRequestedAt { get; set; }

    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public virtual User IdNavigation { get; set; } = null!;

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual ICollection<Service> Services { get; set; } = new List<Service>();
}
