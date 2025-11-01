namespace Domain;

[Table("users")]
public class User
{
    [Key][Column("id")] public int Id { get; set; }
    [Column("email")] public string Email { get; set; } = "";
    [Column("password_hash")] public string PasswordHash { get; set; } = "";
    [Column("role")] public string Role { get; set; } = "customer";
    public string? FullName { get; set; }

}
