namespace SiWarga.Data;

public sealed class AccountRole
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public sealed class Resident
{
    public int Id { get; set; }
    public string Nik { get; set; } = "";
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateOnly BirthDate { get; set; }
    public string Status { get; set; } = "";
}

public sealed class UserAccount
{
    public int Id { get; set; }
    public int RoleId { get; set; }
    public AccountRole Role { get; set; } = null!;
    public int? ResidentId { get; set; }
    public Resident? Resident { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Status { get; set; } = "";
}

public static class AccountRoles
{
    public const string Resident = "Warga";
    public const string Admin = "Admin RT";
    public const string Treasurer = "Bendahara RT";
    public const string Superadmin = "Superadmin";
    public const string Inventory = "Pengurus Inventaris";
    public const string Secretary = "Sekretaris";
    public const string Staff = Admin + "," + Treasurer + "," + Superadmin + "," + Inventory + "," + Secretary;
}

public static class AccountStatus
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
}

public static class ResidentStatus
{
    public const string Pending = "pending";
    public const string Active = "active";
    public const string Inactive = "inactive";
}
