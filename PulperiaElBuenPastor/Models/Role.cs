using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PulperiaElBuenPastor.Models;

public partial class Role
{
    [Key]
    public int RoleId { get; set; }

    public string Nombre { get; set; } = null!;

    public virtual ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}