using System.Net;
using System.Web;
using System.Text.RegularExpressions;
using System.Linq;
using System.Globalization;
using Mvc;
using Orm;
using Domain;
using Templating;
using Core;

namespace Controllers;

public class BookingController
{
    private readonly Repository<Booking> _bookings;
    private readonly Repository<RoomType> _rooms;
    private readonly Repository<Hotel> _hotels;
    private readonly TemplateEngine _tpl;

    public BookingController(
        Repository<RoomType> rooms,
        Repository<Booking> bookings,
        Repository<Hotel> hotels,
        TemplateEngine tpl)
    {
        _rooms = rooms;
        _bookings = bookings;
        _hotels = hotels;
        _tpl = tpl;
    }



    public async Task<IHttpResult> MyBookings(HttpListenerContext ctx)
    {
        // Giriş kontrolü
        if (!Auth.TryGetUser(ctx.Request, out var userId, out var mail, out _))
            return HttpResult.Redirect($"/auth/login?returnUrl={WebUtility.UrlEncode(ctx.Request.RawUrl)}");

        var all = await _bookings.AllAsync();
        var hotels = (await _hotels.AllAsync()).ToDictionary(h => h.Id);
        var rooms = (await _rooms.AllAsync()).ToDictionary(r => r.Id);


        var mine = all.Where(b => b.UserId == userId).ToList();
        if (!string.IsNullOrWhiteSpace(mail))
        {
            var m = mail.ToLowerInvariant();
            mine.AddRange(all.Where(b => b.UserId == 0 && (b.Email ?? "").ToLowerInvariant() == m));
        }

        // Tekilleştir + sıralama
        mine = mine.GroupBy(b => b.Id).Select(g => g.First())
                   .OrderByDescending(b => b.CreatedAt).ToList();

        var todayLocal = DateTime.Now.Date;


        var items = mine.Select(b =>
        {
            var status = (b.Status ?? "").Trim().ToLowerInvariant();

            DateTime ciLocal = b.CheckIn.Kind == DateTimeKind.Utc
                ? b.CheckIn.ToLocalTime().Date
                : (b.CheckIn.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(b.CheckIn, DateTimeKind.Local).Date
                    : b.CheckIn.Date);

            DateTime coLocal = b.CheckOut.Kind == DateTimeKind.Utc
                ? b.CheckOut.ToLocalTime().Date
                : (b.CheckOut.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(b.CheckOut, DateTimeKind.Local).Date
                    : b.CheckOut.Date);

            var nights = Math.Max(1, (int)Math.Ceiling((b.CheckOut - b.CheckIn).TotalDays));

            hotels.TryGetValue(b.HotelId, out var h);
            rooms.TryGetValue(b.RoomTypeId, out var r);

            var country = CountryFor(h?.City ?? "");
            var location = h == null
                ? $"Hotel #{b.HotelId}"
                : (string.IsNullOrWhiteSpace(country) ? (h.City ?? "") : $"{h.City}, {country}");

            var image = (h == null || string.IsNullOrWhiteSpace(h.ImageUrl))
                ? "/img/stock-hotels/default.jpg"
                : h.ImageUrl!;

            return new
            {
                // Kimlikler
                Id = b.Id,
                HotelId = b.HotelId,

                // Kart başlığı + görsel
                Title = h?.Name ?? $"Hotel #{b.HotelId}",
                Location = location,
                Image = image,

                // Tarihler & sayılar
                CheckIn = ciLocal.ToString("yyyy-MM-dd"),
                CheckOut = coLocal.ToString("yyyy-MM-dd"),
                Nights = nights,
                Rooms = b.Rooms,
                Guests = Math.Max(1, b.Rooms * 2),

                // Fiyat
                Price = b.TotalPrice.ToString("N2"),
                Currency = "₺",

                // Ek etiketler
                Code = $"BK{b.Id:D6}",
                Payment = "Online",

                // Durum/aksiyon
                Status = status,
                StatusTr = status == "confirmed" ? "Aktif"
                          : status == "canceled" ? "İptal Edildi"
                          : "Beklemede",
                CanCancel = status != "canceled" && ciLocal >= todayLocal
            };
        }).ToList();

        // Sekme bayrakları
        var tab = (ctx.Request.QueryString["tab"] ?? "all").ToLowerInvariant();

        var vm = new
        {
            Title = "Rezervasyonlarım",
            Reservations = items,
            HasAny = items.Count > 0,
            NoItems = items.Count == 0,

            TabAll = tab == "all",
            TabActive = tab == "active",
            TabPast = tab == "past",
            TabCanceled = tab == "canceled",

            NavAuth = Nav.Build(ctx)
        };

        return await View(ctx, "booking_list.html", vm);
    }

    // Basit şehir->ülke eşlemesi 
    private static string CountryFor(string city)
    {
        if (string.IsNullOrWhiteSpace(city)) return "";
        var tr = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { "Ankara","Antalya","Aydın","Aydin","İstanbul","Istanbul","İzmir","Izmir" };
        var ru = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { "Kazan","Moskova","Moscow","Saint Petersburg","St Petersburg","Sankt-Peterburg" };

        if (tr.Contains(city)) return "Türkiye";
        if (ru.Contains(city)) return "Rusya";
        return "";
    }

    public async Task<IHttpResult> New(HttpListenerContext ctx)
    {
        // Giriş zorunlu
        var returnUrl = ctx.Request.RawUrl;
        if (!Auth.TryGetUser(ctx.Request, out _, out _, out _))
            return HttpResult.Redirect($"/auth/login?returnUrl={WebUtility.UrlEncode(returnUrl)}");

        // QueryString'den id'leri al
        var q = ctx.Request.QueryString;
        int hotelId = 0, roomTypeId = 0;
        int.TryParse(q["hotelId"], out hotelId);
        int.TryParse(q["roomTypeId"], out roomTypeId);

        // Oda tipini ve oteli getir
        RoomType? room = null;
        if (roomTypeId > 0)
            room = await _rooms.FindAsync(roomTypeId);


        if (hotelId == 0 && room != null)
            hotelId = room.HotelId;

        var hotel = hotelId > 0 ? await _hotels.FindAsync(hotelId) : null;

        if (hotel == null || room == null)
            return HttpResult.Text(404, "Kayıt bulunamadı");

        var model = new
        {
            Title = "Rezervasyon",
            Hotel = hotel,
            Room = room,
            Today = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            Tomorrow = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd"),
            NavAuth = Nav.Build(ctx)
        };

        return await View(ctx, "booking_new.html", model);
    }

    public async Task<IHttpResult> Create(HttpListenerContext ctx)
    {
        if (!Auth.TryGetUser(ctx.Request, out var userId, out var mail, out _))
            return HttpResult.Redirect("/auth/login");

        using var sr = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding);
        var raw = await sr.ReadToEndAsync();
        var form = HttpUtility.ParseQueryString(raw);

        int hotelId = int.TryParse(form["hotelId"], out var hId) ? hId : 0;
        int roomTypeId = int.TryParse(form["roomTypeId"], out var rtId) ? rtId : 0;

        if (!DateTime.TryParse(form["checkIn"] ?? form["checkin"], out var checkIn) ||
            !DateTime.TryParse(form["checkOut"] ?? form["checkout"], out var checkOut))
            return HttpResult.Text(400, "Tarih formatı geçersiz");

        int roomsCount = int.TryParse(form["rooms"], out var rc) ? rc : 1;
        var fullName = (form.Get("fullName") ?? form.Get("fullname") ?? "").Trim();
        var cardNo = (form.Get("cardNo") ?? "").Trim();

        if (hotelId <= 0 || roomTypeId <= 0) return HttpResult.Text(400, "Geçersiz istek (otel/oda tipi bulunamadı)");
        if (checkIn >= checkOut) return HttpResult.Text(400, "Tarih aralığı geçersiz");
        if (roomsCount < 1 || roomsCount > 50) return HttpResult.Text(400, "Oda sayısı 1 ile 50 arasında olmalı");

        var rxName = new Regex(@"^[A-Za-zÇĞİÖŞÜçğıöşü\s'-]{2,}$");
        var rxCard = new Regex(@"^(?:\d{4}[ ]?){3}\d{4}$");

        var room = await _rooms.FindAsync(roomTypeId);
        var hotel = await _hotels.FindAsync(hotelId);
        if (room == null || hotel == null) return HttpResult.Text(404, "Oda/hotel bulunamadı");

        var used = (await _bookings.AllAsync())
                   .Where(b => b.RoomTypeId == roomTypeId && b.CheckIn < checkOut && checkIn < b.CheckOut)
                   .Sum(b => b.Rooms);
        var available = room.Quantity - used;

        if (!rxName.IsMatch(fullName) || !rxCard.IsMatch(cardNo) || roomsCount > available)
        {
            var err = roomsCount > available ? $"Yeterli stok yok. Kalan: {available}"
                    : !rxName.IsMatch(fullName) ? "Ad Soyad yalnızca harf/boşluk/- içerebilir (en az 2 karakter)."
                    : "Kart numarası 16 haneli olmalı (ör. 1111 2222 3333 4444).";

            return await View(ctx, "booking_new.html", new
            {
                Title = "Rezervasyon",
                Hotel = hotel,
                Room = room,
                Error = err,
                checkIn = checkIn.ToString("yyyy-MM-dd"),
                checkOut = checkOut.ToString("yyyy-MM-dd"),
                rooms = roomsCount,
                NavAuth = Nav.Build(ctx)
            });
        }

        var nights = Math.Max(1, (int)Math.Ceiling((checkOut - checkIn).TotalDays));
        var total = nights * roomsCount * room.PricePerNight;

        await _bookings.InsertAsync(new Booking
        {
            UserId = userId,
            HotelId = hotelId,
            RoomTypeId = roomTypeId,
            CheckIn = checkIn,
            CheckOut = checkOut,
            Rooms = roomsCount,
            FullName = string.IsNullOrWhiteSpace(fullName) ? (mail ?? "") : fullName,
            Email = mail ?? "",
            TotalPrice = total,
            Status = "confirmed",
            CreatedAt = DateTime.UtcNow
        });

        return await View(ctx, "booking_success.html", new
        {
            Title = "Rezervasyon Onaylandı",
            Hotel = hotel,
            Room = room,
            Booking = new
            {
                CheckIn = checkIn.ToString("yyyy-MM-dd"),
                CheckOut = checkOut.ToString("yyyy-MM-dd"),
                Rooms = roomsCount,
                TotalPrice = total
            },
            NavAuth = Nav.Build(ctx)
        });
    }


    public async Task<IHttpResult> Cancel(HttpListenerContext ctx, int id)
    {
        if (!Auth.TryGetUser(ctx.Request, out var userId, out _, out var role))
            return HttpResult.Redirect($"/auth/login?returnUrl={WebUtility.UrlEncode(ctx.Request.RawUrl)}");

        var b = await _bookings.FindAsync(id);
        if (b == null) return HttpResult.Text(404, "Rezervasyon bulunamadı");
        if (role != "admin" && b.UserId != userId) return HttpResult.Text(403, "Bu rezervasyonu iptal etme yetkiniz yok");
        if (string.Equals(b.Status, "canceled", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(b.Status, "cancelled", StringComparison.OrdinalIgnoreCase))
            return HttpResult.Redirect("/bookings");

        var ciLocal = b.CheckIn.Kind == DateTimeKind.Utc
            ? b.CheckIn.ToLocalTime().Date
            : (b.CheckIn.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(b.CheckIn, DateTimeKind.Local).Date
                : b.CheckIn.Date);

        if (ciLocal <= DateTime.Now.Date)
            return HttpResult.Text(400, "Başlamış/geçmiş rezervasyon iptal edilemez");

        b.Status = "canceled";
        await _bookings.UpdateAsync(b);

        return HttpResult.Redirect("/bookings?canceled=1");
    }

    private Task<IHttpResult> View(HttpListenerContext ctx, string name, object? model = null)
    {
        model ??= new { };

        var body = File.ReadAllText(Path.Combine("Views", name));
        var layout = File.ReadAllText(Path.Combine("Views", "layout.html"));

        var inner = _tpl.Render(body, model);

        var page = layout
            .Replace("{{Body}}", inner)
            .Replace("{{NavAuth}}", Nav.Build(ctx));

        var html = _tpl.Render(page, model);

        return Task.FromResult<IHttpResult>(HttpResult.Html(html));
    }
}
