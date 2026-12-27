using System;
using System.Security.Cryptography;
using System.Text;
using CredencialVirtualWeb.Services;
using CredencialVirtualWeb.Shared;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CredencialVirtualWeb.Tests;

public class SocioAuthAndApprovalTests
{
    [Fact]
    public void PasswordHasher_HashesAndVerifiesCorrectly_WithUniqueSalts()
    {
        var hash1 = PasswordHasher.HashPassword("ClaveSegura2026!");
        var hash2 = PasswordHasher.HashPassword("ClaveSegura2026!");

        Assert.StartsWith("pbkdf2$", hash1);
        Assert.NotEqual(hash1, hash2); // unique salt per hash
        Assert.True(PasswordHasher.VerifyPassword("ClaveSegura2026!", hash1));
        Assert.True(PasswordHasher.VerifyPassword("ClaveSegura2026!", hash2));
        Assert.False(PasswordHasher.VerifyPassword("OtraClave", hash1));
        Assert.False(PasswordHasher.VerifyPassword("ClaveSegura2026!", "corrupted$hash"));
    }

    [Fact]
    public void PasswordHasher_ManagedPbkdf2_MatchesDotNetRfc2898ByteForByte()
    {
        // Genera un hash con Rfc2898DeriveBytes nativo de .NET 9 y verifica que PasswordHasher (100% administrado para WASM) lo valide exacto
        byte[] salt = Encoding.UTF8.GetBytes("0123456789abcdef");
        byte[] nativeHash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes("Vicentinos2026!"),
            salt,
            10_000,
            HashAlgorithmName.SHA256,
            32);

        string formatted = $"pbkdf2$10000${Convert.ToBase64String(salt)}${Convert.ToBase64String(nativeHash)}";
        Assert.True(PasswordHasher.VerifyPassword("Vicentinos2026!", formatted));
        Assert.False(PasswordHasher.VerifyPassword("Vicentinos2025!", formatted));
    }

    [Theory]
    [InlineData("30.123.456", "30123456")]
    [InlineData(" 30-123-456 ", "30123456")]
    [InlineData("", "")]
    public void NormalizeDni_StripsNonDigits(string input, string expected)
    {
        Assert.Equal(expected, PasswordHasher.NormalizeDni(input));
    }

    [Theory]
    [InlineData("socio.demo@club.example", "so***@club.example")]
    [InlineData("a@club.org", "a***@club.org")]
    [InlineData("invalid", "***")]
    public void MaskEmail_ProtectsLocalPart(string email, string expected)
    {
        Assert.Equal(expected, PasswordHasher.MaskEmail(email));
    }

    [Fact]
    public void ActivationToken_ValidatesMatchAndExpiry()
    {
        var token = PasswordHasher.GenerateActivationToken();
        var now = new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
        var exp = PasswordHasher.FormatUtcExpiry(now.AddHours(24));

        Assert.Equal(48, token.Length);
        Assert.True(PasswordHasher.IsTokenValid(token, token, exp, now.AddHours(1)));
        Assert.False(PasswordHasher.IsTokenValid(token, "wrongtoken", exp, now.AddHours(1)));
        Assert.False(PasswordHasher.IsTokenValid(token, token, exp, now.AddHours(25)));
    }

    [Fact]
    public void AplicarAprobacionAlta_AssignsCodigo_AndPromotesPhotoWhenChecked()
    {
        var socio = new Socio
        {
            Nombre = "JUAN PEREZ",
            Dni = "30123456",
            Foto = "",
            FotoPendiente = "https://storage/pendiente_1.jpg"
        };

        Assert.True(socio.EstaPendiente);
        Assert.True(socio.TieneFotoPendiente);
        Assert.Equal("No", socio.TieneFoto);

        var (ok, err) = SocioAprobacionRules.AplicarAprobacionAlta(
            socio, "1050", "ACTIVO", "PSRUGBY", codigoYaExiste: false, aprobarFotoPendiente: true, adminUsuario: "admin@club.example");

        Assert.True(ok);
        Assert.Equal(string.Empty, err);
        Assert.Equal("1050", socio.Codigo);
        Assert.Equal("ACTIVO", socio.Categoria);
        Assert.Equal("PSRUGBY", socio.Actividad);
        Assert.False(socio.EstaPendiente);
        Assert.Equal("https://storage/pendiente_1.jpg", socio.Foto);
        Assert.Equal(string.Empty, socio.FotoPendiente);
        Assert.Equal("Si", socio.TieneFoto);
    }

    [Fact]
    public void AplicarAprobacionAlta_RejectsEmptyOrDuplicateCodigo_AndMissingCategoriaOrActividad()
    {
        var socio = new Socio { Nombre = "MARIA GOMEZ" };

        var (okEmpty, _) = SocioAprobacionRules.AplicarAprobacionAlta(socio, "  ", "ACTIVO", "HOCKEY", false, false, "admin");
        Assert.False(okEmpty);
        Assert.True(socio.EstaPendiente);

        var (okNoCat, _) = SocioAprobacionRules.AplicarAprobacionAlta(socio, "90", "", "HOCKEY", false, false, "admin");
        Assert.False(okNoCat);
        Assert.True(socio.EstaPendiente);

        var (okNoAct, _) = SocioAprobacionRules.AplicarAprobacionAlta(socio, "90", "ACTIVO", "", false, false, "admin");
        Assert.False(okNoAct);
        Assert.True(socio.EstaPendiente);

        var (okDup, errDup) = SocioAprobacionRules.AplicarAprobacionAlta(socio, "58", "ACTIVO", "HOCKEY", true, false, "admin");
        Assert.False(okDup);
        Assert.Contains("58", errDup);
        Assert.True(socio.EstaPendiente);
    }

    [Fact]
    public void RechazarFotoPendiente_PreservesPreviouslyApprovedPhoto()
    {
        var socio = new Socio
        {
            Codigo = "58",
            Foto = "https://storage/aprobada.jpg",
            FotoPendiente = "https://storage/nueva_no_aprobada.jpg"
        };

        bool changed = SocioAprobacionRules.RechazarFotoPendiente(socio, "admin@club.example");

        Assert.True(changed);
        Assert.Equal("https://storage/aprobada.jpg", socio.Foto);
        Assert.Equal(string.Empty, socio.FotoPendiente);
        Assert.False(socio.TieneFotoPendiente);
    }

    [Fact]
    public void BackupSerializer_ExcludesConfigCorreoSecretosNode()
    {
        var root = JObject.Parse(@"{
            ""Socios"": { ""-k1"": { ""Codigo"": ""58"" } },
            ""ConfigCorreoSecretos"": { ""gmailUser"": ""club@gmail.com"", ""gmailAppPassword"": ""super-secret"" }
        }");

        var (json, metadata, summaries) = BackupSerializer.BuildBackupPayload(root, "admin", "https://db");

        Assert.DoesNotContain("ConfigCorreoSecretos", json);
        Assert.DoesNotContain("super-secret", json);
        Assert.Single(summaries);
        Assert.Equal("Socios", summaries[0].Name);
        Assert.Equal(1, metadata.TotalRegistros);
    }

    [Fact]
    public void MailServicio_ResolveEndpointUrl_UsesDirectCloudFunctionOnLocalhost_AndRewriteInProduction()
    {
        const string direct = "https://us-central1-mi-club.cloudfunctions.net/mailApi";

        Assert.Equal(
            direct + "/config",
            MailServicio.ResolveEndpointUrl(new Uri("https://localhost:7234/"), "/config", direct));

        Assert.Equal(
            direct + "/enviar-activacion",
            MailServicio.ResolveEndpointUrl(new Uri("http://127.0.0.1:5000/"), "enviar-activacion", direct));

        Assert.Equal(
            "/api/mail/config",
            MailServicio.ResolveEndpointUrl(new Uri("https://mi-club.web.app/"), "/config", direct));
    }

    [Theory]
    [InlineData("1155551234", "5491155551234")]
    [InlineData("011-5555-1234", "5491155551234")]
    [InlineData("+54 9 11 5555-1234", "5491155551234")]
    [InlineData("541155551234", "5491155551234")]
    [InlineData("", "")]
    public void NormalizeWhatsAppPhone_FormatsArgentineNumbers(string raw, string expected)
    {
        Assert.Equal(expected, SocioAprobacionRules.NormalizeWhatsAppPhone(raw));
    }

    [Fact]
    public void BuildWhatsAppApprovalUrl_IncludesPhoneCodeAndInstallLink()
    {
        var url = SocioAprobacionRules.BuildWhatsAppApprovalUrl(
            "011-5555-1234", "JUAN PEREZ", "1050", "https://mi-club.web.app/-abc");

        Assert.StartsWith("https://wa.me/5491155551234?text=", url);
        var decoded = Uri.UnescapeDataString(url);
        Assert.Contains("JUAN PEREZ", decoded);
        Assert.Contains("1050", decoded);
        Assert.Contains("https://mi-club.web.app/-abc", decoded);

        var urlNoPhone = SocioAprobacionRules.BuildWhatsAppApprovalUrl(
            "", "JUAN PEREZ", "1050", "https://mi-club.web.app/-abc");
        Assert.StartsWith("https://wa.me/?text=", urlNoPhone);
    }
}
