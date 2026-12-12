using System.Text.RegularExpressions;

namespace ContactosHNC.Services;

public interface IFotoService
{
    Task<(string? Archivo, string? Error)> GuardarAsync(IFormFile file, CancellationToken ct);
    void Eliminar(string? archivo);
    (Stream Stream, string ContentType)? Abrir(string? archivo);
}

public class FotoService : IFotoService
{
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly Regex NombreSeguro = new(@"^[0-9a-f]{32}\.(jpg|png)$", RegexOptions.Compiled);
    private static readonly byte[] Jpg = { 0xFF, 0xD8, 0xFF };
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    private readonly string _dir;

    public FotoService(IWebHostEnvironment env)
    {
        // Fuera de wwwroot: nadie accede por URL directa, solo por la acción autorizada.
        _dir = Path.Combine(env.ContentRootPath, "App_Data", "fotos");
        Directory.CreateDirectory(_dir);
    }

    public async Task<(string? Archivo, string? Error)> GuardarAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0) return (null, "La foto está vacía.");
        if (file.Length > MaxBytes) return (null, "La foto supera los 2 MB.");

        // El tipo se decide por el CONTENIDO (magic bytes), no por nombre ni Content-Type del cliente.
        var header = new byte[8];
        await using (var s = file.OpenReadStream())
        {
            var read = await s.ReadAsync(header.AsMemory(0, 8), ct);
            if (read < 8) return (null, "Archivo de imagen inválido.");
        }

        string ext;
        if (header.Take(3).SequenceEqual(Jpg)) ext = "jpg";
        else if (header.SequenceEqual(Png)) ext = "png";
        else return (null, "Solo se aceptan imágenes JPG o PNG.");

        var nombre = $"{Guid.NewGuid():N}.{ext}";
        await using var fs = new FileStream(Path.Combine(_dir, nombre), FileMode.CreateNew, FileAccess.Write);
        await file.CopyToAsync(fs, ct);
        return (nombre, null);
    }

    public void Eliminar(string? archivo)
    {
        if (archivo == null || !NombreSeguro.IsMatch(archivo)) return;
        var ruta = Path.Combine(_dir, archivo);
        try
        {
            if (File.Exists(ruta)) File.Delete(ruta);
        }
        catch (IOException) { /* archivo en uso: queda huérfano, pero no se falla la petición */ }
        catch (UnauthorizedAccessException) { /* sin permiso: igual, no se rompe la operación */ }
    }

    public (Stream Stream, string ContentType)? Abrir(string? archivo)
    {
        if (archivo == null || !NombreSeguro.IsMatch(archivo)) return null;
        var ruta = Path.Combine(_dir, archivo);
        if (!File.Exists(ruta)) return null;
        // FileShare.Delete: permite borrar la foto aunque alguien la esté descargando en ese momento.
        return (new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete),
                archivo.EndsWith(".png") ? "image/png" : "image/jpeg");
    }
}