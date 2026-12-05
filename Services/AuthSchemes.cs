namespace PatiTakip.Services;

// kimlik dogrulama sema adlarini tek yerde tutuyoruz
public static class AuthSchemes
{
    // uygulamanin kendi cerez (cookie) semasi - MVC sayfalari kullanir
    // (ASP.NET Core Identity bu adi kullanir)
    public const string Cookie = "Identity.Application";

    // API ve MCP istemcileri icin token semasi
    public const string Bearer = "BearerToken";

    // REST API hem cerezi hem token'i kabul eder
    public const string Api = Cookie + "," + Bearer;
}
