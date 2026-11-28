using Abstracciones.Etiquetas;
using Abstracciones.Excepciones;
using Flujo.Etiquetas;
using Moq;

namespace Pruebas;

/// <summary>Pruebas de EtiquetaFlujo. El DA es un SIMULACRO (Moq): no hay base de datos.</summary>
public class EtiquetaFlujoTests
{
    private readonly Mock<IEtiquetaDA> _da = new();
    private readonly EtiquetaFlujo _flujo;

    public EtiquetaFlujoTests()
    {
        _flujo = new EtiquetaFlujo(_da.Object);
    }

    /// <summary>Configura el DA para que NO exista ninguna etiqueta con ese nombre y guarde lo que reciba.</summary>
    private void ElNombreEstaLibre()
    {
        _da.Setup(d => d.ObtenerPorNombreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
           .ReturnsAsync((Etiqueta?)null);
        _da.Setup(d => d.AgregarAsync(It.IsAny<Etiqueta>(), It.IsAny<CancellationToken>()))
           .ReturnsAsync((Etiqueta e, CancellationToken _) => e);
    }

    [Fact]
    public async Task Crear_RecortaLosEspaciosDelNombre()
    {
        ElNombreEstaLibre();

        var resultado = await _flujo.CrearAsync(
            new EtiquetaCrearDto { Nombre = "  Urgente  ", Color = "#ff8800" }, CancellationToken.None);

        Assert.Equal("Urgente", resultado.Nombre);
    }

    [Fact]
    public async Task Crear_DejaElColorEnMinuscula()
    {
        ElNombreEstaLibre();

        var resultado = await _flujo.CrearAsync(
            new EtiquetaCrearDto { Nombre = "Urgente", Color = "#FF8800" }, CancellationToken.None);

        Assert.Equal("#ff8800", resultado.Color);
    }

    [Fact]
    public async Task Crear_BuscaElNombreYaRecortadoParaDetectarDuplicados()
    {
        ElNombreEstaLibre();

        await _flujo.CrearAsync(new EtiquetaCrearDto { Nombre = "  Urgente  " }, CancellationToken.None);

        _da.Verify(d => d.ObtenerPorNombreAsync("Urgente", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Crear_ConUnNombreRepetido_LanzaConflictoYNoGuarda()
    {
        _da.Setup(d => d.ObtenerPorNombreAsync("Urgente", It.IsAny<CancellationToken>()))
           .ReturnsAsync(new Etiqueta { Id = 7, Nombre = "Urgente" });

        await Assert.ThrowsAsync<ConflictoException>(() =>
            _flujo.CrearAsync(new EtiquetaCrearDto { Nombre = "Urgente" }, CancellationToken.None));

        // Además se verifica que NO se intentó guardar nada.
        _da.Verify(d => d.AgregarAsync(It.IsAny<Etiqueta>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Obtener_SiLaEtiquetaNoExiste_LanzaNoEncontrado()
    {
        _da.Setup(d => d.ObtenerPorIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Etiqueta?)null);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _flujo.ObtenerAsync(99, CancellationToken.None));
    }

    [Fact]
    public async Task Obtener_SiLaEtiquetaExiste_DevuelveSusDatos()
    {
        _da.Setup(d => d.ObtenerPorIdAsync(3, It.IsAny<CancellationToken>()))
           .ReturnsAsync(new Etiqueta { Id = 3, Nombre = "Acceso", Color = "#dc3545" });

        var resultado = await _flujo.ObtenerAsync(3, CancellationToken.None);

        Assert.Equal(new EtiquetaDto(3, "Acceso", "#dc3545"), resultado);
    }
}
