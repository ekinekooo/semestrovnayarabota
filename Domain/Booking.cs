using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain;

[Table("bookings")]
public class Booking
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("hotel_id")]
    public int HotelId { get; set; }


    [Column("roomtype_id")]
    public int RoomTypeId { get; set; }


    [Column("checkin")]
    public DateTime CheckIn { get; set; }

    [Column("checkout")]
    public DateTime CheckOut { get; set; }

    [Column("rooms")]
    public int Rooms { get; set; }

    [Column("fullname")]
    public string FullName { get; set; } = "";

    [Column("email")]
    public string Email { get; set; } = "";


    [Column("user_id")]
    public int UserId { get; set; }

    [Column("total_price")]
    public decimal TotalPrice { get; set; } = 0;


    [Column("status")]
    public string Status { get; set; } = "pending";

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
