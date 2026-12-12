using System.ComponentModel.DataAnnotations;

namespace ContactosHNC.Models;

public class LoginRequest
{
    [Required(ErrorMessage = "Ingresa tu correo."), EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Ingresa tu contraseña."), StringLength(128)]
    public string Password { get; set; } = "";
}

/// <summary>Datos que llegan del formulario (multipart, por la foto). Nunca se enlaza la entidad directamente.</summary>
public class ContactoRequest
{
    [Required(ErrorMessage = "Los nombres son obligatorios.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Los nombres deben tener entre 2 y 80 caracteres.")]
    [RegularExpression(@"^[\p{L}][\p{L}\s'’.\-]*$", ErrorMessage = "Los nombres solo admiten letras, espacios, apóstrofes y guiones.")]
    public string Nombres { get; set; } = "";

    [Required(ErrorMessage = "Los apellidos son obligatorios.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Los apellidos deben tener entre 2 y 80 caracteres.")]
    [RegularExpression(@"^[\p{L}][\p{L}\s'’.\-]*$", ErrorMessage = "Los apellidos solo admiten letras, espacios, apóstrofes y guiones.")]
    public string Apellidos { get; set; } = "";

    [Required(ErrorMessage = "El DNI es obligatorio.")]
    public string Dni { get; set; } = "";

    public List<string> Telefonos { get; set; } = new();
    public List<string> Correos { get; set; } = new();
    public IFormFile? Foto { get; set; }
}

/// <summary>Lo que devuelve la API. No expone OwnerId ni nombres de archivo internos.</summary>
public record ContactoDto(int Id, string Nombres, string Apellidos, string Dni,
    List<string> Telefonos, List<string> Correos, string? FotoUrl, DateTime CreadoUtc);
