namespace Domain;

[Table("room_types")]
public class RoomType
{
    [Key][Column("id")] public int Id { get; set; }
    [Column("hotel_id")] public int HotelId { get; set; }
    [Column("name")] public string Name { get; set; } = "";
    [Column("capacity")] public int Capacity { get; set; }
    [Column("price_per_night")] public decimal PricePerNight { get; set; }
    [Column("quantity")] public int Quantity { get; set; }

    public string? ImageUrl { get; set; }
}
