using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.Services;

public class McpAnahtarKimlikDogrulama : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpAnahtar";

    private readonly McpAnahtarServisi _anahtarServisi;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public McpAnahtarKimlikDogrulama(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        McpAnahtarServisi anahtarServisi,
        UserManager<Kullanici> kullaniciYoneticisi)
        : base(options, logger, encoder)
    {
        _anahtarServisi = anahtarServisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var baslik))
            return AuthenticateResult.NoResult();

        const string onEk = "Bearer ";
        var deger = baslik.ToString();
        if (!deger.StartsWith(onEk, StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var kullaniciId = _anahtarServisi.Dogrula(deger.Substring(onEk.Length).Trim());
        if (kullaniciId == null)
            return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş anahtar.");

        var kullanici = await _kullaniciYoneticisi.FindByIdAsync(kullaniciId);
        if (kullanici == null)
            return AuthenticateResult.Fail("Kullanıcı bulunamadı.");

        var claimler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.UserName ?? kullanici.Id)
        };
        foreach (var rol in await _kullaniciYoneticisi.GetRolesAsync(kullanici))
            claimler.Add(new Claim(ClaimTypes.Role, rol));

        var kimlik = new ClaimsIdentity(claimler, Scheme.Name);
        var bilet = new AuthenticationTicket(new ClaimsPrincipal(kimlik), Scheme.Name);
        return AuthenticateResult.Success(bilet);
    }
}