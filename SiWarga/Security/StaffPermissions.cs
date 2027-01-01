using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SiWarga.Data;

namespace SiWarga.Security;

public static class StaffPermissions
{
    public static readonly string[] Modules = ["accounts", "residents", "letters", "appointments", "chat", "aid", "announcements", "gallery", "map", "inventory", "cash", "technical"];
    public static bool IsStaff(string role) => role is AccountRoles.Admin or AccountRoles.Secretary or AccountRoles.Inventory or AccountRoles.Treasurer or AccountRoles.Superadmin;
    public static bool Allows(string role, string module) => Modules.Contains(module) && (role == AccountRoles.Admin || role switch
    {
        AccountRoles.Secretary => module is "accounts" or "residents" or "letters" or "appointments" or "aid" or "announcements" or "gallery" or "map",
        AccountRoles.Inventory => module == "inventory",
        AccountRoles.Treasurer => module == "cash",
        AccountRoles.Superadmin => module == "technical",
        _ => false
    });
    public static string? ModuleForAction(string action) => action switch
    {
        "VerifikasiAkun" or "PutuskanAkun" => "accounts",
        "DataPenduduk" or "UbahPenduduk" => "residents",
        "PelayananSurat" or "TinjauSurat" or "DokumenSurat" or "SuratPdf" or "TerbitkanPdf" => "letters",
        "JanjiTemu" or "UbahJanjiTemu" => "appointments",
        "SapaPakRt" => "chat",
        "DataBansos" or "UbahBansos" or "UbahPenerimaBansos" => "aid",
        "Pengumuman" or "UbahPengumuman" or "HapusPengumuman" => "announcements",
        "Dokumentasi" or "UbahDokumentasi" or "HapusDokumentasi" => "gallery",
        "DenahRt" or "GantiDenah" or "UbahLokasi" or "HapusLokasi" => "map",
        "Inventaris" or "UbahInventaris" or "HapusInventaris" or "TindakPeminjaman" => "inventory",
        "BukuKas" or "TambahTransaksiKas" or "BuktiKas" => "cash",
        _ => null
    };
}

public sealed class StaffAccessAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true) { context.Result = new ChallengeResult(); return; }
        var role = user.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";
        var action = context.RouteData.Values["action"]?.ToString() ?? "";
        if (!StaffPermissions.IsStaff(role) || (action is not ("Dashboard" or "Pengaturan") &&
            (StaffPermissions.ModuleForAction(action) is not { } module || !StaffPermissions.Allows(role, module))))
            context.Result = new ForbidResult();
    }
}
