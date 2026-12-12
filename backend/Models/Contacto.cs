using Microsoft.AspNetCore.Identity;

namespace ContactosHNC.Models;

public class Contacto
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = default!;
    public IdentityUser? Owner { get; set; }
    public string Nombres { get; set; } = default!;
    public string Apellidos { get; set; } = default!;
    public string Dni { get; set; } = default!;
    /// <summary>Nombre del archivo en App_Data/fotos (GUID + extension). Nunca la ruta completa.</summary>
    public string? FotoArchivo { get; set; }
    public DateTime CreadoUtc { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoUtc { get; set; } = DateTime.UtcNow;
    public List<Telefono> Telefonos { get; set; } = new();
    public List<Correo> Correos { get; set; } = new();
}

public class Telefono
{
    public int Id { get; set; }
    public int ContactoId { get; set; }
    public Contacto? Contacto { get; set; }
    public string Numero { get; set; } = default!;
}

public class Correo
{
    public int Id { get; set; }
    public int ContactoId { get; set; }
    public Contacto? Contacto { get; set; }
    public string Direccion { get; set; } = default!;
}
