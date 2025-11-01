namespace Domain;

[Table("hotels")]
public class Hotel
{
    [Key][Column("id")] public int Id { get; set; }
    [Column("name")] public string Name { get; set; } = "";
    [Column("city")] public string City { get; set; } = "";
    [Column("stars")] public int Stars { get; set; }
    [Column("has_spa")] public bool HasSpa { get; set; }
    public string? ImageUrl { get; set; }
}
