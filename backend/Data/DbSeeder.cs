using Microsoft.AspNetCore.Identity;

namespace ContactosHNC.Data;

public static class DbSeeder
{
    /// <summary>Crea el usuario de prueba solo si SeedUser:Email y SeedUser:Password existen en user-secrets/entorno.</summary>
    public static async Task SeedAsync(IServiceProvider sp, IConfiguration config, ILogger logger)
    {
        var email = config["SeedUser:Email"];
        var password = config["SeedUser:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No se creó usuario de prueba: define SeedUser:Email y SeedUser:Password con user-secrets.");
            return;
        }

        var users = sp.GetRequiredService<UserManager<IdentityUser>>();
        if (await users.FindByEmailAsync(email) != null) return;

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            logger.LogError("No se pudo crear el usuario de prueba: {Errores}",
                string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
