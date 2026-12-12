using ContactosHNC.Services;
using Xunit;

namespace ContactosHNC.Tests;

public class ValidadorPeruTests
{
    // ---------- DNI ----------
    [Theory]
    [InlineData("75906239", true)]
    [InlineData("00000001", true)]
    [InlineData("7590623", false)]       // 7 dígitos
    [InlineData("759062390", false)]     // 9 dígitos
    [InlineData("7590623A", false)]      // letra
    [InlineData(" 75906239", false)]     // espacio
    [InlineData("75906239\n", false)]    // salto de línea final (con $ pasaba; con \z no)
    [InlineData("٧٥٩٠٦٢٣٩", false)]      // dígitos árabes (con \d pasaban; con [0-9] no)
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Dni(string? valor, bool esperado) =>
        Assert.Equal(esperado, ValidadorPeru.EsDniValido(valor));

    // ---------- Teléfono: devuelve el número normalizado o null ----------
    [Theory]
    [InlineData("992443295", "992443295")]            // móvil
    [InlineData("987 654 321", "987654321")]          // con espacios
    [InlineData("987-654-321", "987654321")]          // con guiones
    [InlineData("+51 987 654 321", "987654321")]      // con código de país
    [InlineData("0051987654321", "987654321")]        // con 0051
    [InlineData("51987654321", "987654321")]          // 51 sin +
    [InlineData("01 456 7890", "014567890")]          // fijo Lima
    [InlineData("14567890", "014567890")]             // fijo Lima sin el 0
    [InlineData("(044) 123456", "044123456")]         // fijo provincia (Trujillo)
    [InlineData("44123456", "044123456")]             // fijo provincia sin el 0
    [InlineData("+51 01 456 7890", "014567890")]      // fijo con código de país
    public void Telefono_valido_se_normaliza(string entrada, string esperado) =>
        Assert.Equal(esperado, ValidadorPeru.NormalizarTelefono(entrada));

    [Theory]
    [InlineData("812345678")]       // 9 dígitos pero no empieza con 9
    [InlineData("99244329")]        // 8 dígitos
    [InlineData("9924432955")]      // 10 dígitos
    [InlineData("085123456")]       // código provincial fuera de rango (41–84)
    [InlineData("040123456")]       // código provincial fuera de rango
    [InlineData("+52 987654321")]   // otro país
    [InlineData("abc")]
    [InlineData("987 654 32a")]
    [InlineData("   ")]
    [InlineData("")]
    [InlineData(null)]
    public void Telefono_invalido_devuelve_null(string? entrada) =>
        Assert.Null(ValidadorPeru.NormalizarTelefono(entrada));

    [Fact]
    public void Telefono_demasiado_largo_devuelve_null() =>
        Assert.Null(ValidadorPeru.NormalizarTelefono(new string('9', 26)));

    // ---------- Correo ----------
    [Theory]
    [InlineData("cc858112@gmail.com", "cc858112@gmail.com")]
    [InlineData("  ana@empresa.pe  ", "ana@empresa.pe")]               // recorta espacios
    [InlineData("Ana.Perez@Empresa.PE", "ana.perez@empresa.pe")]       // pasa a minúsculas
    public void Correo_valido_se_normaliza(string entrada, string esperado) =>
        Assert.Equal(esperado, ValidadorPeru.NormalizarCorreo(entrada));

    [Theory]
    [InlineData("sin-arroba.com")]
    [InlineData("a@b")]                    // dominio sin punto
    [InlineData("Juan <a@b.com>")]         // nombre + dirección no se acepta
    [InlineData("")]
    [InlineData(null)]
    public void Correo_invalido_devuelve_null(string? entrada) =>
        Assert.Null(ValidadorPeru.NormalizarCorreo(entrada));

    [Fact]
    public void Correo_demasiado_largo_devuelve_null() =>
        Assert.Null(ValidadorPeru.NormalizarCorreo(new string('a', 250) + "@b.com"));
}
