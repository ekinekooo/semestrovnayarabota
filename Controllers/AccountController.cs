using System.Net;
using System.Text.RegularExpressions;
using System.Web;
using Mvc;
using Orm;
using Domain;
using Templating;
using Core;

namespace Controllers;

public class AccountController
{
    private readonly Repository<User> _users;
    private readonly Repository<Booking> _bookings;
    private readonly Repository<Hotel> _hotels;
    private readonly Repository<RoomType> _rooms;
    private readonly TemplateEngine _tpl;

    public AccountController(
        Repository<User> users,
        Repository<Booking> bookings,
        Repository<Hotel> hotels,
        Repository<RoomType> rooms,
        TemplateEngine tpl)
    {
        _users = users;
        _bookings = bookings;
        _hotels = hotels;
        _rooms = rooms;
        _tpl = tpl;
    }

    public async Task<IHttpResult> Index(HttpListenerContext ctx)
    {
        if (!Auth.TryGetUser(ctx.Request, out var userId, out var email, out _))
            return HttpResult.Redirect($"/auth/login?returnUrl={WebUtility.UrlEncode(ctx.Request.RawUrl)}");

        var me = await _users.FindAsync(userId);
        if (me == null) return HttpResult.Text(404, "Kullanıcı bulunamadı");

        var hotels = (await _hotels.AllAsync()).ToDictionary(h => h.Id);
        var rooms = (await _rooms.AllAsync()).ToDictionary(r => r.Id);

        var myBookings = (await _bookings.AllAsync())
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Take(5)
            .Select(b => new
            {
                Id = b.Id,
                HotelName = hotels.TryGetValue(b.HotelId, out var h) ? h.Name : $"Hotel #{b.HotelId}",
                RoomName = rooms.TryGetValue(b.RoomTypeId, out var r) ? r.Name : $"Oda #{b.RoomTypeId}",
                CheckInStr = b.CheckIn.ToString("yyyy-MM-dd"),
                CheckOutStr = b.CheckOut.ToString("yyyy-MM-dd"),
                Nights = Math.Max(1, (int)Math.Ceiling((b.CheckOut - b.CheckIn).TotalDays)),
                Rooms = b.Rooms,
                TotalStr = b.TotalPrice.ToString("N2"),
                StatusCss = (b.Status ?? "").ToLowerInvariant() switch
                {
                    "confirmed" => "st-confirmed",
                    "canceled" => "st-cancelled",
                    _ => "st-pending"
                },
                StatusText = (b.Status ?? "").ToLowerInvariant() switch
                {
                    "confirmed" => "Onaylandı",
                    "canceled" => "İptal",
                    _ => "Beklemede"
                }
            })
            .ToList();

        var vm = new
        {
            Title = "Hesabım",
            User = new { Email = email, FullName = me.FullName ?? "" },
            Recent = myBookings,
            HasRecent = myBookings.Count > 0,
            NavAuth = Nav.Build(ctx)
        };

        return await View(ctx, "account.html", vm);
    }

    public async Task<IHttpResult> UpdateProfile(HttpListenerContext ctx)
    {
        if (!Auth.TryGetUser(ctx.Request, out var userId, out _, out _))
            return HttpResult.Redirect("/auth/login");

        using var sr = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding);
        var raw = await sr.ReadToEndAsync();
        var form = HttpUtility.ParseQueryString(raw);

        var fullName = (form["fullName"] ?? form["fullname"] ?? "").Trim();
        var email = (form["email"] ?? "").Trim();

        var u = await _users.FindAsync(userId);
        if (u == null) return HttpResult.Text(404, "Kullanıcı bulunamadı");

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            var nameOk = Regex.IsMatch(fullName, @"^[A-Za-zÇĞİÖŞÜçğıöşüА-Яа-яЁё\s'-]{2,}$");
            if (!nameOk) return HttpResult.Redirect("/account?err=invalid_name");
            u.FullName = fullName;
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            var emailOk = Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$");
            if (!emailOk) return HttpResult.Redirect("/account?err=invalid_email");
            u.Email = email;
        }

        await _users.UpdateAsync(u);
        return HttpResult.Redirect("/account?ok=1");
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
}
