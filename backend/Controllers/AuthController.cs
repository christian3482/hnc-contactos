using ContactosHNC.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ContactosHNC.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly SignInManager<IdentityUser> _signIn;
    private readonly UserManager<IdentityUser> _users;

    public AuthController(SignInManager<IdentityUser> signIn, UserManager<IdentityUser> users)
    {
        _signIn = signIn;
        _users = users;
    }

    /// <summary>Entrega el token anti-CSRF. El cliente lo manda en el header X-XSRF-TOKEN en cada POST/PUT/DELETE.</summary>
    [AllowAnonymous, HttpGet("csrf")]
    public IActionResult Csrf([FromServices] IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { token = tokens.RequestToken });
    }

    [HttpGet("me")]
    public IActionResult Me() => Ok(new { email = User.Identity!.Name });

    [AllowAnonymous, HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var user = await _users.FindByEmailAsync(req.Email.Trim());
        if (user == null)
        {
            await Task.Delay(Random.Shared.Next(150, 300)); // no revelar si el correo existe
            return Unauthorized(new ProblemDetails { Title = "Credenciales inválidas", Detail = "Correo o contraseña incorrectos." });
        }

        // isPersistent: true => cookie con expiración (30 días deslizantes). lockoutOnFailure => bloqueo tras 5 fallos.
        var r = await _signIn.PasswordSignInAsync(user, req.Password, isPersistent: true, lockoutOnFailure: true);
        if (r.Succeeded) return Ok(new { email = user.Email });
        if (r.IsLockedOut)
            return StatusCode(StatusCodes.Status429TooManyRequests, new ProblemDetails
            { Title = "Cuenta bloqueada", Detail = "Demasiados intentos fallidos. Intenta de nuevo en 15 minutos." });

        return Unauthorized(new ProblemDetails { Title = "Credenciales inválidas", Detail = "Correo o contraseña incorrectos." });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return NoContent();
    }
}
