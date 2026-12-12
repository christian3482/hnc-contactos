using System.Security.Claims;
using ContactosHNC.Data;
using ContactosHNC.Models;
using ContactosHNC.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContactosHNC.Controllers;

// Autenticación exigida por la FallbackPolicy de Program.cs. CSRF validado por el filtro global.
[ApiController]
[Route("api/contactos")]
public class ContactosApiController : ControllerBase
{
    private const int MaxMedios = 5;
    private readonly AppDbContext _db;
    private readonly IFotoService _fotos;

    public ContactosApiController(AppDbContext db, IFotoService fotos)
    {
        _db = db;
        _fotos = fotos;
    }

    private string Uid => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Toda consulta pasa por aquí: un usuario solo ve sus propios contactos.
    private IQueryable<Contacto> Mios() => _db.Contactos.Where(c => c.OwnerId == Uid);

    private static ContactoDto ToDto(Contacto c) => new(
        c.Id, c.Nombres, c.Apellidos, c.Dni,
        c.Telefonos.Select(t => t.Numero).ToList(),
        c.Correos.Select(m => m.Direccion).ToList(),
        c.FotoArchivo == null ? null : $"/api/contactos/{c.Id}/foto?v={c.ActualizadoUtc.Ticks}",
        c.CreadoUtc);

    [HttpGet]
    public async Task<ActionResult<List<ContactoDto>>> Listar([FromQuery] string? q, CancellationToken ct)
    {
        var query = Mios().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            if (q.Length > 80) q = q[..80];
            // Cada palabra debe coincidir con algún campo: "juan perez" encuentra a Juan Pérez.
            foreach (var palabra in q.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = palabra;
                var pNum = p.Replace("-", "");
                var pMail = p.ToLowerInvariant();
                query = query.Where(c =>
                    c.Nombres.Contains(p) || c.Apellidos.Contains(p) || c.Dni.Contains(pNum) ||
                    c.Telefonos.Any(t => t.Numero.Contains(pNum)) ||
                    c.Correos.Any(m => m.Direccion.Contains(pMail)));
            }
        }
        var lista = await query.Include(c => c.Telefonos).Include(c => c.Correos)
            .OrderBy(c => c.Apellidos).ThenBy(c => c.Nombres).Take(200).ToListAsync(ct);
        return lista.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ContactoDto>> Obtener(int id, CancellationToken ct)
    {
        var c = await Mios().AsNoTracking().Include(x => x.Telefonos).Include(x => x.Correos)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return c == null ? NotFound() : ToDto(c);
    }

    [HttpPost]
    public async Task<ActionResult<ContactoDto>> Crear([FromForm] ContactoRequest req, CancellationToken ct)
    {
        var (tel, mail) = await ValidarAsync(req, null, fotoObligatoria: true, ct);

        string? archivo = null;
        if (ModelState.IsValid && req.Foto != null)
        {
            var r = await _fotos.GuardarAsync(req.Foto, ct);
            if (r.Error != null) ModelState.AddModelError(nameof(req.Foto), r.Error);
            else archivo = r.Archivo;
        }
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var c = new Contacto
        {
            OwnerId = Uid,
            Nombres = req.Nombres.Trim(),
            Apellidos = req.Apellidos.Trim(),
            Dni = req.Dni.Trim(),
            FotoArchivo = archivo,
            Telefonos = tel.Select(n => new Telefono { Numero = n }).ToList(),
            Correos = mail.Select(d => new Correo { Direccion = d }).ToList()
        };

        try
        {
            _db.Contactos.Add(c);
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            _fotos.Eliminar(archivo);
            ModelState.AddModelError(nameof(req.Dni), "No se pudo guardar. Verifica que el DNI no esté repetido.");
            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(nameof(Obtener), new { id = c.Id }, ToDto(c));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ContactoDto>> Actualizar(int id, [FromForm] ContactoRequest req, CancellationToken ct)
    {
        var c = await Mios().Include(x => x.Telefonos).Include(x => x.Correos)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c == null) return NotFound();

        var (tel, mail) = await ValidarAsync(req, id, fotoObligatoria: false, ct);

        string? nueva = null;
        if (ModelState.IsValid && req.Foto != null)
        {
            var r = await _fotos.GuardarAsync(req.Foto, ct);
            if (r.Error != null) ModelState.AddModelError(nameof(req.Foto), r.Error);
            else nueva = r.Archivo;
        }
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        c.Nombres = req.Nombres.Trim();
        c.Apellidos = req.Apellidos.Trim();
        c.Dni = req.Dni.Trim();
        c.ActualizadoUtc = DateTime.UtcNow;

        // Actualización por diferencias (evita violar índices únicos al borrar y reinsertar).
        _db.Telefonos.RemoveRange(c.Telefonos.Where(t => !tel.Contains(t.Numero)));
        foreach (var n in tel.Where(n => c.Telefonos.All(t => t.Numero != n)))
            c.Telefonos.Add(new Telefono { Numero = n });
        _db.Correos.RemoveRange(c.Correos.Where(m => !mail.Contains(m.Direccion)));
        foreach (var d in mail.Where(d => c.Correos.All(m => m.Direccion != d)))
            c.Correos.Add(new Correo { Direccion = d });

        var anterior = c.FotoArchivo;
        if (nueva != null) c.FotoArchivo = nueva;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            _fotos.Eliminar(nueva);
            ModelState.AddModelError(nameof(req.Dni), "No se pudo guardar. Verifica que el DNI no esté repetido.");
            return ValidationProblem(ModelState);
        }

        if (nueva != null) _fotos.Eliminar(anterior);
        return ToDto(c);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var c = await Mios().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c == null) return NotFound();

        var foto = c.FotoArchivo;
        _db.Contactos.Remove(c); // teléfonos y correos caen en cascada
        await _db.SaveChangesAsync(ct);
        _fotos.Eliminar(foto);
        return NoContent();
    }

    // La foto solo se sirve a su dueño autenticado.
    [HttpGet("{id:int}/foto")]
    public async Task<IActionResult> Foto(int id, CancellationToken ct)
    {
        var archivo = await Mios().Where(c => c.Id == id).Select(c => c.FotoArchivo).FirstOrDefaultAsync(ct);
        var f = _fotos.Abrir(archivo);
        if (f == null) return NotFound();
        Response.Headers.CacheControl = "private, max-age=3600";
        return File(f.Value.Stream, f.Value.ContentType);
    }

    // ---------- Reglas de negocio en el servidor ----------
    private async Task<(List<string> Tel, List<string> Mail)> ValidarAsync(
        ContactoRequest req, int? id, bool fotoObligatoria, CancellationToken ct)
    {
        var tel = new List<string>();
        var mail = new List<string>();

        if (!ValidadorPeru.EsDniValido(req.Dni?.Trim()))
            ModelState.AddModelError(nameof(req.Dni), "El DNI debe tener exactamente 8 dígitos.");
        else
        {
            var dni = req.Dni!.Trim();
            if (await Mios().AnyAsync(c => c.Dni == dni && c.Id != id, ct))
                ModelState.AddModelError(nameof(req.Dni), "Ya existe un contacto con este DNI.");
        }

        foreach (var raw in (req.Telefonos ?? new()).Where(t => !string.IsNullOrWhiteSpace(t)).Take(MaxMedios + 1))
        {
            var n = ValidadorPeru.NormalizarTelefono(raw);
            if (n == null) ModelState.AddModelError(nameof(req.Telefonos), $"Teléfono inválido: {raw.Trim()}. Usa móvil (9 dígitos que empieza con 9) o fijo con código de ciudad.");
            else if (!tel.Contains(n)) tel.Add(n);
        }

        foreach (var raw in (req.Correos ?? new()).Where(t => !string.IsNullOrWhiteSpace(t)).Take(MaxMedios + 1))
        {
            var m = ValidadorPeru.NormalizarCorreo(raw);
            if (m == null) ModelState.AddModelError(nameof(req.Correos), $"Correo inválido: {raw.Trim()}");
            else if (!mail.Contains(m)) mail.Add(m);
        }

        if (tel.Count > MaxMedios) ModelState.AddModelError(nameof(req.Telefonos), $"Máximo {MaxMedios} teléfonos.");
        if (mail.Count > MaxMedios) ModelState.AddModelError(nameof(req.Correos), $"Máximo {MaxMedios} correos.");
        if (tel.Count == 0 && mail.Count == 0 && ModelState.IsValid)
            ModelState.AddModelError("", "El contacto debe tener al menos un teléfono o un correo.");

        if (fotoObligatoria && req.Foto == null)
            ModelState.AddModelError(nameof(req.Foto), "La foto es obligatoria.");

        return (tel, mail);
    }
}
