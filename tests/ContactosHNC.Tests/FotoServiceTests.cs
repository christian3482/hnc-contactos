using ContactosHNC.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace ContactosHNC.Tests;

/// <summary>Verifica las reglas de las fotos: tamaño, tipo real por contenido y nombre generado por el servidor.</summary>
public sealed class FotoServiceTests : IDisposable
{
    private static readonly byte[] CabeceraJpg = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46 };
    private static readonly byte[] CabeceraPng = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    private readonly string _raiz = Path.Combine(Path.GetTempPath(), "hnc-test-" + Guid.NewGuid().ToString("N"));
    private readonly FotoService _servicio;

    public FotoServiceTests()
    {
        Directory.CreateDirectory(_raiz);
        _servicio = new FotoService(new EntornoFalso(_raiz));
    }

    public void Dispose()
    {
        if (Directory.Exists(_raiz)) Directory.Delete(_raiz, recursive: true);
    }

    private static IFormFile Archivo(byte[] contenido, string nombre)
    {
        var ms = new MemoryStream(contenido);
        return new FormFile(ms, 0, contenido.Length, "Foto", nombre);
    }

    private static byte[] Relleno(byte[] cabecera, int total)
    {
        var datos = new byte[total];
        Array.Copy(cabecera, datos, cabecera.Length);
        return datos;
    }

    [Fact]
    public async Task Jpg_real_se_guarda_con_nombre_generado_por_el_servidor()
    {
        var (archivo, error) = await _servicio.GuardarAsync(Archivo(Relleno(CabeceraJpg, 100), "mi foto personal.jpg"), default);

        Assert.Null(error);
        Assert.NotNull(archivo);
        Assert.Matches(@"^[0-9a-f]{32}\.jpg$", archivo!);   // GUID: el nombre original se descarta

        var abierto = _servicio.Abrir(archivo);
        Assert.NotNull(abierto);
        abierto!.Value.Stream.Dispose();                    // cerrar el archivo antes de borrarlo

        _servicio.Eliminar(archivo);
        Assert.Null(_servicio.Abrir(archivo));              // borrado correctamente
    }

    [Fact]
    public async Task Png_real_se_guarda_como_png()
    {
        var (archivo, error) = await _servicio.GuardarAsync(Archivo(Relleno(CabeceraPng, 100), "x.png"), default);

        Assert.Null(error);
        Assert.EndsWith(".png", archivo);
    }

    [Fact]
    public async Task Txt_renombrado_a_jpg_se_rechaza()
    {
        var texto = System.Text.Encoding.UTF8.GetBytes("esto es solo texto, no una imagen");
        var (archivo, error) = await _servicio.GuardarAsync(Archivo(texto, "falsa.jpg"), default);

        Assert.Null(archivo);
        Assert.Equal("Solo se aceptan imágenes JPG o PNG.", error);
    }

    [Fact]
    public async Task Foto_de_mas_de_2MB_se_rechaza()
    {
        var grande = Relleno(CabeceraJpg, (int)FotoService.MaxBytes + 1);
        var (archivo, error) = await _servicio.GuardarAsync(Archivo(grande, "grande.jpg"), default);

        Assert.Null(archivo);
        Assert.Equal("La foto supera los 2 MB.", error);
    }

    [Fact]
    public async Task Foto_vacia_se_rechaza()
    {
        var (archivo, error) = await _servicio.GuardarAsync(Archivo(Array.Empty<byte>(), "vacia.jpg"), default);

        Assert.Null(archivo);
        Assert.Equal("La foto está vacía.", error);
    }

    [Theory]
    [InlineData("../../Program.cs")]
    [InlineData("..\\secreto.jpg")]
    [InlineData("foto.jpg")]
    [InlineData(null)]
    public void Abrir_y_Eliminar_ignoran_nombres_que_no_son_del_servidor(string? nombre)
    {
        Assert.Null(_servicio.Abrir(nombre));   // evita path traversal
        _servicio.Eliminar(nombre);             // no debe lanzar ni borrar nada
    }

    private sealed class EntornoFalso : IWebHostEnvironment
    {
        public EntornoFalso(string raiz) { ContentRootPath = raiz; }
        public string ApplicationName { get; set; } = "Pruebas";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Development";
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
