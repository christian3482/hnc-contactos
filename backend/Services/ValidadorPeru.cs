using System.Net.Mail;
using System.Text.RegularExpressions;

namespace ContactosHNC.Services;

/// <summary>Reglas de negocio puras (sin dependencias) para poder probarlas con xUnit.</summary>
public static class ValidadorPeru
{
    // Ojo: en .NET \d acepta dígitos de otros alfabetos y $ acepta un salto de línea final.
    // Por eso se usa [0-9] y \z (fin real del texto).
    private static readonly Regex Dni = new(@"^[0-9]{8}\z", RegexOptions.Compiled);
    private static readonly Regex Movil = new(@"^9[0-9]{8}\z", RegexOptions.Compiled);
    // Lima: 01 + 7 dígitos
    private static readonly Regex FijoLima = new(@"^01[0-9]{7}\z", RegexOptions.Compiled);
    // Provincias: 0 + código de 2 dígitos (41–84) + 6 dígitos
    private static readonly Regex FijoProv = new(@"^0(4[1-9]|5[0-9]|6[0-9]|7[0-9]|8[0-4])[0-9]{6}\z", RegexOptions.Compiled);

    public static bool EsDniValido(string? dni) => dni != null && Dni.IsMatch(dni);

    /// <summary>Devuelve el teléfono normalizado (móvil: 9XXXXXXXX; fijo: 0AAXXXXXX) o null si no es válido.</summary>
    public static string? NormalizarTelefono(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > 25) return null;

        var s = raw.Trim();
        bool tienePais = s.StartsWith("+51") || s.StartsWith("0051");
        s = Regex.Replace(s, @"[\s\-\.\(\)]", "");
        if (s.StartsWith("+51")) s = s[3..];
        else if (s.StartsWith("0051")) s = s[4..];
        if (!s.All(char.IsAsciiDigit)) return null;

        // 51 sin "+" solo se acepta si queda un número válido (11 dígitos móvil)
        if (!tienePais && s.Length == 11 && s.StartsWith("51")) s = s[2..];

        // Fijos escritos sin el 0 inicial (1 + 7 dígitos, o código provincial sin 0)
        if (s.Length == 8 && s[0] == '1') s = "0" + s;
        else if (s.Length == 8 && !s.StartsWith('0') && FijoProv.IsMatch("0" + s)) s = "0" + s;

        return Movil.IsMatch(s) || FijoLima.IsMatch(s) || FijoProv.IsMatch(s) ? s : null;
    }

    /// <summary>Devuelve el correo en minúsculas o null si no es válido.</summary>
    public static string? NormalizarCorreo(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var s = raw.Trim();
        if (s.Length > 254) return null;
        try
        {
            var m = new MailAddress(s);
            if (m.Address != s || !m.Host.Contains('.') || m.Host.EndsWith('.')) return null;
            return s.ToLowerInvariant();
        }
        catch (FormatException) { return null; }
    }
}
