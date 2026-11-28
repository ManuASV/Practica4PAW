using Abstracciones.Seguridad;

namespace Pruebas;

/// <summary>
/// HasherPassword es una función pura: no usa base de datos, ni HTTP, ni interfaces. Por eso estas pruebas
/// no necesitan simulacros (Moq). Patrón de cada prueba: Arrange (preparar) / Act (ejecutar) / Assert (verificar).
/// </summary>
public class HasherPasswordTests
{
    private const string Clave = "MiClaveSegura#2026";

    [Fact]
    public void Hashear_NoDevuelveLaContrasenaEnTextoPlano()
    {
        var hash = HasherPassword.Hashear(Clave);

        Assert.NotEqual(Clave, hash);
        Assert.DoesNotContain(Clave, hash);
    }

    [Fact]
    public void Hashear_DosVecesLaMismaContrasena_DaHashesDistintos()
    {
        var hash1 = HasherPassword.Hashear(Clave);
        var hash2 = HasherPassword.Hashear(Clave);

        // Cada llamada genera una SAL aleatoria nueva (16 bytes) y la mezcla con la contraseña antes de calcular
        // el hash. Por eso el resultado cambia aunque la contraseña sea la misma: dos usuarios con la misma clave
        // no tienen el mismo hash guardado, y un atacante no puede usar tablas precalculadas (rainbow tables).
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Hashear_GuardaIteracionesSalYHashSeparadosPorPuntos()
    {
        var hash = HasherPassword.Hashear(Clave);

        Assert.Equal(3, hash.Split('.').Length);
    }

    [Fact]
    public void Verificar_ConLaContrasenaCorrecta_DevuelveTrue()
    {
        var hash = HasherPassword.Hashear(Clave);

        Assert.True(HasherPassword.Verificar(Clave, hash));
    }

    [Fact]
    public void Verificar_ConUnaContrasenaIncorrecta_DevuelveFalse()
    {
        var hash = HasherPassword.Hashear(Clave);

        Assert.False(HasherPassword.Verificar("otra-clave", hash));
    }

    [Fact]
    public void Verificar_DistingueMayusculasDeMinusculas()
    {
        var hash = HasherPassword.Hashear("Clave");

        Assert.False(HasherPassword.Verificar("clave", hash));
    }

    [Theory]
    [InlineData("abc")]        // sin los tres componentes
    [InlineData("")]           // vacío
    [InlineData("solo.dos")]   // faltan partes
    public void Verificar_ConUnHashDeFormatoCorrupto_DevuelveFalse(string hashCorrupto)
    {
        Assert.False(HasherPassword.Verificar(Clave, hashCorrupto));
    }
}
