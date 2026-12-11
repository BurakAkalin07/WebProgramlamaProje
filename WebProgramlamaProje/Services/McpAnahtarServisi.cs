using Microsoft.AspNetCore.DataProtection;

namespace WebProgramlamaProje.Services;

public class McpAnahtarServisi
{
    public static readonly TimeSpan Omur = TimeSpan.FromDays(30);

    private readonly ITimeLimitedDataProtector _koruyucu;

    public McpAnahtarServisi(IDataProtectionProvider saglayici)
    {
        _koruyucu = saglayici.CreateProtector("McpErisimAnahtari").ToTimeLimitedDataProtector();
    }

    public string Olustur(string kullaniciId) => _koruyucu.Protect(kullaniciId, Omur);

    // Anahtar geçerliyse kullanıcı numarasını, geçersiz veya süresi dolmuşsa null döndürür
    public string? Dogrula(string anahtar)
    {
        try
        {
            return _koruyucu.Unprotect(anahtar);
        }
        catch
        {
            return null;
        }
    }
}