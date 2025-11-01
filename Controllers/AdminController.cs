using System.Net;
using System.Text.RegularExpressions;
using System.Linq;
using Mvc;
using Templating;
using Orm;
using Domain;
using Core;

namespace Controllers;

public class AdminController
{
    private readonly TemplateEngine _tpl;
    private readonly Repository<Hotel> _hotels;
    private readonly Repository<RoomType> _rooms;

    private readonly string AdminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL") ?? "admin@demo.local";
    private readonly string AdminPass = Environment.GetEnvironmentVariable("ADMIN_PASS") ?? "admin";

    public AdminController(TemplateEngine t, Repository<Hotel> h, Repository<RoomType> r)
    { _tpl = t; _hotels = h; _rooms = r; }

    // ---------- AUTH ----------
    public Task<IHttpResult> LoginPage(HttpListenerContext ctx)
        => View(ctx, "admin_login.html", new { Title = "Admin Giriş", IsLoggedIn = false, IsLoggedOut = true, UserEmail = "" });

    public async Task<IHttpResult> Login(HttpListenerContext ctx)
    {
        var f = await ReadForm(ctx);
        var email = f.GetValueOrDefault("email") ?? "";
        var pass = f.GetValueOrDefault("password") ?? "";
        if (email == AdminEmail && pass == AdminPass)
        { Auth.SetCookie(ctx.Response, 0, email, "admin"); return HttpResult.Redirect("/admin"); }
        return await View(ctx, "admin_login.html",
            new { Title = "Admin Giriş", Error = "Geçersiz bilgiler", IsLoggedIn = false, IsLoggedOut = true, UserEmail = "" });
    }

    public Task<IHttpResult> Logout(HttpListenerContext ctx)
    { Auth.ClearCookie(ctx.Response); return Task.FromResult<IHttpResult>(HttpResult.Redirect("/")); }

    // ---------- DASHBOARD / HOTELS ----------
    public async Task<IHttpResult> Dashboard(HttpListenerContext ctx)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");
        var hotels = await _hotels.AllAsync();
        var nav = NavFlags(ctx);
        return await View(ctx, "admin_dashboard.html", new { Title = "Admin", Hotels = hotels, nav.IsLoggedIn, nav.IsLoggedOut, nav.UserEmail });
    }

    public async Task<IHttpResult> Hotels(HttpListenerContext ctx)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");
        var hotels = (await _hotels.AllAsync()).Select(h => new { h.Id, h.Name, h.City, h.Stars, SpaText = h.HasSpa ? "Var" : "Yok" }).ToList();
        var nav = NavFlags(ctx);
        return await View(ctx, "admin_hotels_list.html", new { Title = "Oteller", Hotels = hotels, nav.IsLoggedIn, nav.IsLoggedOut, nav.UserEmail });
    }

    public Task<IHttpResult> NewHotel(HttpListenerContext ctx)
    {
        if (!Auth.IsAdmin(ctx.Request)) return Task.FromResult<IHttpResult>(HttpResult.Redirect("/admin/login"));
        var nav = NavFlags(ctx);
        return View(ctx, "admin_hotel_form.html", new
        {
            Title = "Yeni Otel",
            Hotel = new Hotel(),
            Action = "/admin/hotels/create",
            StockImages = GetStockImages(),
            nav.IsLoggedIn,
            nav.IsLoggedOut,
            nav.UserEmail
        });
    }

    public async Task<IHttpResult> EditHotel(HttpListenerContext ctx, int id)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");
        var h = await _hotels.FindAsync(id);
        if (h == null) return HttpResult.Text(404, "Hotel yok");
        var nav = NavFlags(ctx);
        return await View(ctx, "admin_hotel_form.html", new
        {
            Title = "Otel Düzenle",
            Hotel = h,
            Action = $"/admin/hotels/update/{id}",
            StockImages = GetStockImages(),
            nav.IsLoggedIn,
            nav.IsLoggedOut,
            nav.UserEmail
        });
    }

    public async Task<IHttpResult> CreateHotel(HttpListenerContext ctx)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");
        var f = await ReadForm(ctx);
        var stars = int.TryParse(f.GetValueOrDefault("stars"), out var s) ? Math.Clamp(s, 0, 5) : 3;
        var h = new Hotel
        {
            Name = f.GetValueOrDefault("name") ?? "",
            City = f.GetValueOrDefault("city") ?? "",
            Stars = stars,
            HasSpa = (f.GetValueOrDefault("has_spa") ?? "") == "on",
            ImageUrl = f.GetValueOrDefault("imageUrl") ?? ""
        };
        await _hotels.InsertAsync(h);
        return HttpResult.Redirect("/admin/hotels");
    }

    public async Task<IHttpResult> UpdateHotel(HttpListenerContext ctx, int id)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");
        var h = await _hotels.FindAsync(id);
        if (h == null) return HttpResult.Text(404, "Hotel yok");

        var f = await ReadForm(ctx);
        h.Name = f.GetValueOrDefault("name") ?? h.Name;
        h.City = f.GetValueOrDefault("city") ?? h.City;
        h.HasSpa = (f.GetValueOrDefault("has_spa") ?? "") == "on";
        if (int.TryParse(f.GetValueOrDefault("stars"), out var s)) h.Stars = Math.Clamp(s, 0, 5);
        var img = f.GetValueOrDefault("imageUrl");
        if (!string.IsNullOrWhiteSpace(img)) h.ImageUrl = img;

        await _hotels.UpdateAsync(h);
        return HttpResult.Redirect("/admin/hotels");
    }

    public async Task<IHttpResult> DeleteHotel(HttpListenerContext ctx, int id)
    { if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login"); await _hotels.DeleteAsync(id); return HttpResult.Redirect("/admin/hotels"); }

    // ---------- ROOMS ----------
    public async Task<IHttpResult> Rooms(HttpListenerContext ctx, int hotelId)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");

        var hotel = await _hotels.FindAsync(hotelId);
        if (hotel == null) return HttpResult.Text(404, "Hotel yok");

        var rooms = (await _rooms.AllAsync()).Where(r => r.HotelId == hotelId).ToList();
        var nav = NavFlags(ctx);

        return await View(ctx, "admin_rooms_list.html", new
        {
            Title = "Oda Tipleri",
            Hotel = hotel,
            Rooms = rooms,
            nav.IsLoggedIn,
            nav.IsLoggedOut,
            nav.UserEmail
        });
    }

    public async Task<IHttpResult> NewRoom(HttpListenerContext ctx, int hotelId)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");
        var hotel = await _hotels.FindAsync(hotelId);
        if (hotel == null) return HttpResult.Text(404, "Hotel yok");

        var nav = NavFlags(ctx);
        var stock = GetStockRoomImages();

        return await View(ctx, "admin_room_form.html", new
        {
            Title = "Yeni Oda",
            Hotel = hotel,
            Room = new RoomType { HotelId = hotelId },
            Action = "/admin/rooms/save",
            StockRoomImages = stock,
            NoRoomImages = stock.Count == 0,
            nav.IsLoggedIn,
            nav.IsLoggedOut,
            nav.UserEmail
        });
    }

    public async Task<IHttpResult> EditRoom(HttpListenerContext ctx, int hotelId, int id)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");
        var hotel = await _hotels.FindAsync(hotelId);
        var room = await _rooms.FindAsync(id);
        if (hotel == null || room == null) return HttpResult.Text(404, "Kayıt yok");

        var nav = NavFlags(ctx);
        var stock = GetStockRoomImages();

        return await View(ctx, "admin_room_form.html", new
        {
            Title = "Oda Düzenle",
            Hotel = hotel,
            Room = room,
            Action = "/admin/rooms/save",
            StockRoomImages = stock,
            NoRoomImages = stock.Count == 0,
            nav.IsLoggedIn,
            nav.IsLoggedOut,
            nav.UserEmail
        });
    }



    public async Task<IHttpResult> SaveRoom(HttpListenerContext ctx)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");

        var f = await ReadForm(ctx);

        // 1) hotelId formdan
        int hotelId = int.TryParse(f.GetValueOrDefault("hotelId"), out var hid) ? hid : 0;
        int id = int.TryParse(f.GetValueOrDefault("id"), out var rid) ? rid : 0;

        // 2) Form boşsa URL'den 
        if (hotelId == 0)
        {
            var url = ctx.Request.RawUrl ?? "";
            var m = System.Text.RegularExpressions.Regex.Match(url, @"/admin/hotels/(\d+)/rooms");
            if (m.Success) int.TryParse(m.Groups[1].Value, out hotelId);
        }

        // 3) Otel var mı?
        var hotel = await _hotels.FindAsync(hotelId);
        if (hotel == null) return HttpResult.Text(400, "Geçersiz hotelId");

        // 4) Alanları al
        var nameStr = f.GetValueOrDefault("name") ?? "";
        var priceStr = f.GetValueOrDefault("price") ?? "";
        var capStr = f.GetValueOrDefault("capacity") ?? "";
        var qtyStr = f.GetValueOrDefault("quantity") ?? "";
        var img = f.GetValueOrDefault("image_url");
        if (string.IsNullOrWhiteSpace(img)) img = GetDefaultRoomImage();

        // 5) VALIDASYON 
        var nameRe = new Regex(@"^[A-Za-zÇĞİÖŞÜçğıöşü\s'-]{3,}$", RegexOptions.Compiled);
        var numRe = new Regex(@"^\d+$", RegexOptions.Compiled);

        if (!nameRe.IsMatch(nameStr) || !numRe.IsMatch(priceStr) || !numRe.IsMatch(capStr) || !numRe.IsMatch(qtyStr))
        {

            var erroneous = new RoomType
            {
                Id = id,
                HotelId = hotelId,
                Name = nameStr,
                Capacity = int.TryParse(capStr, out var _cap) ? _cap : 2,
                PricePerNight = decimal.TryParse(priceStr, out var _p) ? _p : 0,
                Quantity = int.TryParse(qtyStr, out var _q) ? _q : 1,
                ImageUrl = img
            };

            return await View(ctx, "admin_room_form.html", new
            {
                Title = (id > 0 ? "Oda Düzenle" : "Yeni Oda"),
                Hotel = hotel,
                Room = erroneous,
                Action = "/admin/rooms/save",
                StockRoomImages = GetStockRoomImages(),
                NoRoomImages = GetStockRoomImages().Count == 0,
                Error = "Lütfen alanları doğru doldurun (Ad ≥ 3 harf; fiyat/kapasite/stok sayısal)."
            });
        }

        // 6) Kaydet
        var price = decimal.Parse(priceStr);
        var cap = int.Parse(capStr);
        var qty = int.Parse(qtyStr);

        if (id > 0)
        {
            // UPDATE
            var r = await _rooms.FindAsync(id);
            if (r == null || r.HotelId != hotelId) return HttpResult.Text(404, "Oda yok");

            r.Name = nameStr;
            r.Capacity = cap;
            r.PricePerNight = price;
            r.Quantity = qty;
            r.ImageUrl = img;

            await _rooms.UpdateAsync(r);
        }
        else
        {
            // CREATE
            var r = new RoomType
            {
                HotelId = hotelId,
                Name = nameStr,
                Capacity = cap,
                PricePerNight = price,
                Quantity = qty,
                ImageUrl = img
            };
            await _rooms.InsertAsync(r);
        }

        // 7) Listeye dönüş
        return HttpResult.Redirect($"/admin/hotels/{hotelId}/rooms");
    }



    public async Task<IHttpResult> DeleteRoom(HttpListenerContext ctx, int hotelId, int id)
    {
        if (!Auth.IsAdmin(ctx.Request)) return HttpResult.Redirect("/admin/login");

        var room = await _rooms.FindAsync(id);
        if (room == null || room.HotelId != hotelId) return HttpResult.Text(404, "Oda yok");

        await _rooms.DeleteAsync(id);
        return HttpResult.Redirect($"/admin/hotels/{hotelId}/rooms");
    }

    // ---------- HELPERS ----------
    private static async Task<Dictionary<string, string>> ReadForm(HttpListenerContext ctx)
    {
        using var sr = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding);
        var raw = await sr.ReadToEndAsync();
        var dict = new Dictionary<string, string>();
        foreach (var pair in raw.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=', 2);
            var k = Uri.UnescapeDataString(kv[0].Replace('+', ' '));
            var v = kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Replace('+', ' ')) : "";
            dict[k] = v;
        }
        return dict;
    }

    private Task<IHttpResult> View(HttpListenerContext ctx, string name, object? model = null)
    {
        model ??= new { };
        var body = File.ReadAllText(Path.Combine("Views", name));
        var layout = File.ReadAllText(Path.Combine("Views", "layout.html"));
        var inner = _tpl.Render(body, model);
        var page = layout.Replace("{{Body}}", inner).Replace("{{NavAuth}}", Nav.Build(ctx));
        var html = _tpl.Render(page, model);
        return Task.FromResult<IHttpResult>(HttpResult.Html(html));
    }

    private static (bool IsLoggedIn, bool IsLoggedOut, string UserEmail) NavFlags(HttpListenerContext ctx)
    { var ok = Auth.TryGetUser(ctx.Request, out _, out var mail, out _); return (ok, !ok, mail ?? ""); }

    private static List<string> GetStockImages()
    {
        var root = Directory.GetCurrentDirectory();
        var dir = Path.Combine(root, "wwwroot", "img", "stock-hotels");
        if (!Directory.Exists(dir)) return new();
        var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        return Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories)
            .Where(f => exts.Contains(Path.GetExtension(f)))
            .Select(f => "/" + Path.GetRelativePath(Path.Combine(root, "wwwroot"), f).Replace('\\', '/'))
            .OrderBy(p => p).ToList();
    }

    private static List<string> GetStockRoomImages()
    {
        var root = Directory.GetCurrentDirectory();
        var dir = Path.Combine(root, "wwwroot", "img", "stock-room");
        if (!Directory.Exists(dir)) return new();
        var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        return Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories)
            .Where(f => exts.Contains(Path.GetExtension(f)))
            .Select(f => "/" + Path.GetRelativePath(Path.Combine(root, "wwwroot"), f).Replace('\\', '/'))
            .OrderBy(p => p).ToList();
    }

    private static string GetDefaultRoomImage()
    { var list = GetStockRoomImages(); return list.FirstOrDefault() ?? "/img/stock-room/default.jpg"; }
}
