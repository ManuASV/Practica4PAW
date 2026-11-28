using Abstracciones.Seguridad;
using Flujo.Seguridad;
using Moq;

namespace Pruebas;

/// <summary>
/// Pruebas de AutenticacionFlujo. El DA y el generador de tokens son SIMULACROS (Moq): no hay base de datos
/// ni librería JWT. La contraseña sí se verifica de verdad con HasherPassword, porque es una función pura.
/// </summary>
public class AutenticacionFlujoTests
{
    private const string Correo = "admin@soporte.local";
    private const string ClaveCorrecta = "laclave";

    // Hashear es lento a propósito (PBKDF2): se calcula una sola vez para todas las pruebas de la clase.
    private static readonly string HashDeLaClave = HasherPassword.Hashear(ClaveCorrecta);
    private static readonly DateTime Expira = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IUsuarioDA> _usuarios = new();
    private readonly Mock<IGeneradorToken> _generador = new();
    private readonly AutenticacionFlujo _flujo;

    public AutenticacionFlujoTests()
    {
        _generador.Setup(g => g.Generar(It.IsAny<Usuario>())).Returns(("token-falso", Expira));
        _flujo = new AutenticacionFlujo(_usuarios.Object, _generador.Object);
    }

    private static Usuario UsuarioValido(bool activo = true) => new()
    {
        Id = 1,
        Correo = Correo,
        Nombre = "Administrador",
        ClaveHash = HashDeLaClave,
        Rol = RolUsuario.Admin,
        Activo = activo
    };

    /// <summary>El DA devuelve este usuario (o null) cuando se le pide el correo YA normalizado.</summary>
    private void ElDaDevuelve(Usuario? usuario) =>
        _usuarios.Setup(d => d.ObtenerPorCorreoAsync(Correo, It.IsAny<CancellationToken>())).ReturnsAsync(usuario);

    private static LoginDto Login(string correo = Correo, string password = ClaveCorrecta) =>
        new() { Correo = correo, Password = password };

    [Fact]
    public async Task IniciarSesion_ConCredencialesCorrectas_DevuelveLaSesionConTokenYRol()
    {
        ElDaDevuelve(UsuarioValido());

        var sesion = await _flujo.IniciarSesionAsync(Login());

        Assert.Equal("token-falso", sesion.Token);
        Assert.Equal("Admin", sesion.Rol);
        Assert.Equal(Expira, sesion.ExpiraEnUtc);
    }

    [Fact]
    public async Task IniciarSesion_ConCredencialesCorrectas_GeneraElTokenUnaSolaVez()
    {
        ElDaDevuelve(UsuarioValido());

        await _flujo.IniciarSesionAsync(Login());

        _generador.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Once);
    }

    [Fact]
    public async Task IniciarSesion_ConCorreoInexistente_LanzaCredencialesInvalidasYNoGeneraToken()
    {
        ElDaDevuelve(null);

        await Assert.ThrowsAsync<CredencialesInvalidasException>(() => _flujo.IniciarSesionAsync(Login()));

        _generador.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task IniciarSesion_ConContrasenaIncorrecta_LanzaCredencialesInvalidas()
    {
        ElDaDevuelve(UsuarioValido());

        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _flujo.IniciarSesionAsync(Login(password: "no-es-la-clave")));

        _generador.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task IniciarSesion_ConUsuarioInactivoYContrasenaCorrecta_LanzaCredencialesInvalidas()
    {
        ElDaDevuelve(UsuarioValido(activo: false));

        await Assert.ThrowsAsync<CredencialesInvalidasException>(() => _flujo.IniciarSesionAsync(Login()));

        _generador.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task IniciarSesion_NormalizaElCorreoAntesDeConsultarAlDA()
    {
        ElDaDevuelve(UsuarioValido());

        await _flujo.IniciarSesionAsync(Login(correo: "  ADMIN@Soporte.Local  "));

        // El DA debe recibir el correo sin espacios y en minúsculas.
        _usuarios.Verify(d => d.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task IniciarSesion_CorreoInexistenteYContrasenaIncorrecta_DanElMismoMensaje()
    {
        // No se debe revelar cuál de los dos datos falló: así nadie puede descubrir qué correos están registrados.
        ElDaDevuelve(null);
        var errorPorCorreo = await Assert.ThrowsAsync<CredencialesInvalidasException>(() => _flujo.IniciarSesionAsync(Login()));

        ElDaDevuelve(UsuarioValido());
        var errorPorClave = await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _flujo.IniciarSesionAsync(Login(password: "no-es-la-clave")));

        Assert.Equal(errorPorCorreo.Message, errorPorClave.Message);
    }
}
