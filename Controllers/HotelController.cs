using System.Net;
using System.Linq;
using Mvc;
using Templating;
using Orm;
using Domain;
using Core;

namespace Controllers;

public class HotelController
{
    private readonly Repository<Hotel> _hotels;
    private readonly Repository<RoomType> _rooms;
    private readonly Repository<Booking> _bookings;
    private readonly TemplateEngine _tpl;

    public HotelController(
        Repository<Hotel> h,
        Repository<RoomType> r,
        Repository<Booking> b,
        TemplateEngine t)
    {
        _hotels = h;
        _rooms = r;
        _bookings = b;
        _tpl = t;
    }


    public async Task<IHttpResult> List(HttpListenerContext ctx)
    {
        var city = ctx.Request.QueryString["city"] ?? "";


        var checkin = ctx.Request.QueryString["checkIn"] ?? ctx.Request.QueryString["checkin"] ?? "";
        var checkout = ctx.Request.QueryString["checkOut"] ?? ctx.Request.QueryString["checkout"] ?? "";

        int.TryParse(ctx.Request.QueryString["guests"], out var guests);
        if (guests <= 0) guests = 2;

        int.TryParse(ctx.Request.QueryString["minStars"], out var minStars);
        var order = (ctx.Request.QueryString["order"] ?? "rec").Trim().ToLowerInvariant();

        var hotels = await _hotels.AllAsync();

        // Filtre + projeksiyon
        var filtered = hotels
            .Where(h =>
                (string.IsNullOrWhiteSpace(city)
                 || (h.City ?? "").Contains(city, StringComparison.OrdinalIgnoreCase)
                 || (h.Name ?? "").Contains(city, StringComparison.OrdinalIgnoreCase))
                && (minStars == 0 || h.Stars >= minStars))
            .Select(h =>
            {
                var country = CountryFor(h.City ?? "");
                var location = string.IsNullOrWhiteSpace(country) ? (h.City ?? "") : $"{h.City}, {country}";
                return new
                {
                    h.Id,
                    h.Name,
                    h.City,
                    h.Stars,
                    Location = location,
                    Image = string.IsNullOrWhiteSpace(h.ImageUrl)
                        ? "/img/stock-hotels/default.jpg"
                        : h.ImageUrl
                };
            })
            .ToList();

        // Sıralama 
        filtered = order switch
        {
            "price_asc" => filtered.OrderBy(x => x.Name).ToList(),
            "price_desc" => filtered.OrderByDescending(x => x.Name).ToList(),
            "stars_desc" => filtered.OrderByDescending(x => x.Stars).ThenBy(x => x.Name).ToList(),
            _ => filtered.OrderBy(x => x.Name).ToList(),
        };

        // Alt başlık
        var hasSearch = !string.IsNullOrWhiteSpace(city)
                        || !string.IsNullOrWhiteSpace(checkin)
                        || !string.IsNullOrWhiteSpace(checkout);

        string searchLine = "";
        if (hasSearch)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(city))
                parts.Add($"<b>{WebUtility.HtmlEncode(city)}</b>");
            if (!string.IsNullOrWhiteSpace(checkin) && !string.IsNullOrWhiteSpace(checkout))
                parts.Add($"{WebUtility.HtmlEncode(checkin)} → {WebUtility.HtmlEncode(checkout)}");
            parts.Add($"{guests} misafir");
            searchLine = string.Join(" • ", parts);
        }

        var nav = NavFlags(ctx);
        var model = new
        {
            Title = "Oteller",
            City = city,
            MinStars = minStars,
            CheckIn = checkin,
            CheckOut = checkout,
            Guests = guests,
            Hotels = filtered,
            SearchLine = searchLine,
            Order = order,
            nav.IsLoggedIn,
            nav.IsLoggedOut,
            nav.UserEmail
        };

        return await View(ctx, "hotel_list.html", model);
    }

    public async Task<IHttpResult> Details(HttpListenerContext ctx, int id)
    {
        var hotel = await _hotels.FindAsync(id);
        if (hotel == null) return HttpResult.Text(404, "Hotel yok");


        var rooms = (await _rooms.AllAsync())
            .Where(r => r.HotelId == id)
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.Capacity,
                r.PricePerNight,
                r.Quantity,
                ImageUrl = string.IsNullOrWhiteSpace(r.ImageUrl) ? "/img/stock-room/default.jpg" : r.ImageUrl
            })
            .ToList();


        var gallery = GetStockHotelImages()
            .OrderBy(_ => Guid.NewGuid())
            .Take(6)
            .ToList();

        var nav = NavFlags(ctx);

        return await View(ctx, "hotel_details.html", new
        {
            Title = hotel.Name,
            Hotel = hotel,
            Rooms = rooms,
            Gallery = gallery,
            nav.IsLoggedIn,
            nav.IsLoggedOut,
            nav.UserEmail
        });
    }

    public async Task<IHttpResult> AvailabilityApi(HttpListenerContext ctx)
    {
        int hotelId = int.Parse(ctx.Request.QueryString["hotelId"] ?? "0");
        var checkIn = DateTime.Parse(ctx.Request.QueryString["checkIn"] ?? DateTime.UtcNow.ToString("yyyy-MM-dd"));
        var checkOut = DateTime.Parse(ctx.Request.QueryString["checkOut"] ?? DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd"));

        var rtypes = (await _rooms.AllAsync()).Where(r => r.HotelId == hotelId).ToList();
        var bookings = await _bookings.AllAsync();

        var resp = rtypes.Select(rt => new
        {
            roomTypeId = rt.Id,
            available = rt.Quantity -
                        bookings.Where(b => b.RoomTypeId == rt.Id &&
                                            b.CheckIn < checkOut &&
                                            checkIn < b.CheckOut)
                                .Sum(b => b.Rooms)
        });

        return HttpResult.Json(resp);
    }

    // ---- Helpers ----

    // Basit şehir -> ülke eşlemesi 
    private static string CountryFor(string city)
    {
        if (string.IsNullOrWhiteSpace(city)) return "";

        var tr = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Ankara", "Antalya", "Aydın", "Aydin",
        };
        var ru = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Kazan", "Moskova", "Moscow", "Saint Petersburg", "St. Petersburg"
        };

        if (tr.Contains(city)) return "Türkiye";
        if (ru.Contains(city)) return "Rusya";
        return "";
    }

    private static (bool IsLoggedIn, bool IsLoggedOut, string UserEmail) NavFlags(HttpListenerContext ctx)
    {
        var ok = Auth.TryGetUser(ctx.Request, out _, out var mail, out _);
        return (ok, !ok, mail ?? "");
    }

    private Task<IHttpResult> View(HttpListenerContext ctx, string name, object? model = null)
    {
        model ??= new { };

        var body = File.ReadAllText(Path.Combine("Views", name));
        var layout = File.ReadAllText(Path.Combine("Views", "layout.html"));

        var inner = _tpl.Render(body, model);
        var page = layout.Replace("{{Body}}", inner)
                          .Replace("{{NavAuth}}", Nav.Build(ctx));

        var html = _tpl.Render(page, model);
        return Task.FromResult<IHttpResult>(HttpResult.Html(html));
    }

    private static List<string> GetStockHotelImages()
    {
        var root = Directory.GetCurrentDirectory();
        var dir = Path.Combine(root, "wwwroot", "img", "stock-hotels");
        if (!Directory.Exists(dir)) return new();

        var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        return Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories)
            .Where(f => exts.Contains(Path.GetExtension(f)))
            .Select(f => "/" + Path.GetRelativePath(Path.Combine(root, "wwwroot"), f).Replace('\\', '/'))
            .ToList();
    }
}
