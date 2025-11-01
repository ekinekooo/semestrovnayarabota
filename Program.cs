using System.Text;
using Core;
using Mvc;
using Templating;
using Orm;
using Controllers;
using Domain;

class Program
{
    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        var connString = Environment.GetEnvironmentVariable("PG_CS")
            ?? "Host=localhost;Port=5432;Database=travellite;Username=postgres;Password=200311;Pooling=true;Timeout=15;Command Timeout=30";

        using var db = new Db(connString);

        // Altyapı & repos
        var tpl = new TemplateEngine();
        var hotelRepo = new Repository<Hotel>(db);
        var roomRepo = new Repository<RoomType>(db);
        var bookingRepo = new Repository<Booking>(db);
        var userRepo = new Repository<User>(db);

        // Controller'lar
        var home = new HomeController(tpl);
        var hotel = new HotelController(hotelRepo, roomRepo, bookingRepo, tpl);
        var admin = new AdminController(tpl, hotelRepo, roomRepo);
        var auth = new AuthController(userRepo, tpl);
        var account = new AccountController(userRepo, bookingRepo, hotelRepo, roomRepo, tpl);
        var booking = new BookingController(roomRepo, bookingRepo, hotelRepo, tpl);

        // Router 
        var router = new Router()

            .MapGet("/__test", (ctx, m) => Task.FromResult<IHttpResult>(
                HttpResult.Html("<!doctype html><meta charset=utf-8><h1>Server OK</h1>")))

            // Public
            .MapGet("/", (ctx, m) => home.Index(ctx))
    .MapGet("/hotels", (ctx, m) => hotel.List(ctx))
    .MapGet("/hotels/([0-9]+)", (ctx, m) => hotel.Details(ctx, int.Parse(m.Groups[1].Value)))
    .MapGet("/api/availability", (ctx, m) => hotel.AvailabilityApi(ctx))

    // Booking
    .MapGet("/booking/new", (ctx, m) => booking.New(ctx))
    .MapPost("/booking/create", (ctx, m) => booking.Create(ctx))
    .MapGet("/bookings", (ctx, m) => booking.MyBookings(ctx))
    .MapGet("/booking/cancel/([0-9]+)", (ctx, m) => booking.Cancel(ctx, int.Parse(m.Groups[1].Value)))
    .MapPost("/booking/cancel/([0-9]+)", (ctx, m) => booking.Cancel(ctx, int.Parse(m.Groups[1].Value)))

    // Auth
    .MapGet("/auth/login", (ctx, m) => auth.LoginPage(ctx))
    .MapPost("/auth/login", (ctx, m) => auth.Login(ctx))
    .MapGet("/auth/register", (ctx, m) => auth.RegisterPage(ctx))
    .MapPost("/auth/register", (ctx, m) => auth.Register(ctx))
    .MapGet("/auth/logout", (ctx, m) => auth.Logout(ctx))

    // Admin – Dashboard & Hotels
    .MapGet("/admin/login", (ctx, m) => admin.LoginPage(ctx))
    .MapPost("/admin/login", (ctx, m) => admin.Login(ctx))
    .MapGet("/admin/logout", (ctx, m) => admin.Logout(ctx))
    .MapGet("/admin", (ctx, m) => admin.Dashboard(ctx))
    .MapGet("/admin/hotels", (ctx, m) => admin.Hotels(ctx))
    .MapGet("/admin/hotels/new", (ctx, m) => admin.NewHotel(ctx))
    .MapGet("/admin/hotels/edit/([0-9]+)", (ctx, m) => admin.EditHotel(ctx, int.Parse(m.Groups[1].Value)))
    .MapGet("/admin/hotels/delete/([0-9]+)", (ctx, m) => admin.DeleteHotel(ctx, int.Parse(m.Groups[1].Value)))
    .MapPost("/admin/hotels/create", (ctx, m) => admin.CreateHotel(ctx))
    .MapPost("/admin/hotels/update/([0-9]+)", (ctx, m) => admin.UpdateHotel(ctx, int.Parse(m.Groups[1].Value)))

    // Admin – Rooms 
    .MapGet("/admin/hotels/([0-9]+)/rooms", (ctx, m) => admin.Rooms(ctx, int.Parse(m.Groups[1].Value)))
    .MapGet("/admin/hotels/([0-9]+)/rooms/", (ctx, m) => admin.Rooms(ctx, int.Parse(m.Groups[1].Value)))
    .MapGet("/admin/hotels/([0-9]+)/rooms/new", (ctx, m) => admin.NewRoom(ctx, int.Parse(m.Groups[1].Value)))
    .MapGet("/admin/hotels/([0-9]+)/rooms/edit/([0-9]+)", (ctx, m) => admin.EditRoom(ctx, int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)))
    .MapGet("/admin/hotels/([0-9]+)/rooms/delete/([0-9]+)", (ctx, m) => admin.DeleteRoom(ctx, int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value)))


    .MapPost("/admin/rooms/save", (ctx, m) => admin.SaveRoom(ctx))

// Yanlış/boş action ile aynı sayfaya POST gelirse Fallback:
.MapPost("/admin/hotels/([0-9]+)/rooms", (ctx, m) => admin.SaveRoom(ctx))

    // Account
    .MapGet("/account", (ctx, m) => account.Index(ctx))
    .MapPost("/account/profile", (ctx, m) => account.UpdateProfile(ctx));

        // wwwroot klasörleri
        var wwwroot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        Directory.CreateDirectory(Path.Combine(wwwroot, "css"));
        Directory.CreateDirectory(Path.Combine(wwwroot, "js"));
        Directory.CreateDirectory(Path.Combine(wwwroot, "img"));
        Directory.CreateDirectory(Path.Combine(wwwroot, "img", "stock-hotels"));
        Directory.CreateDirectory(Path.Combine(wwwroot, "img", "stock-room"));

        // macOS/Linux: wildcard (*) KULLANMA
        var prefixesEnv = Environment.GetEnvironmentVariable("HTTP_PREFIXES");
        var defaultPrefixes = "http://127.0.0.1:8080/;http://localhost:8080/";
        var prefixes = (prefixesEnv ?? defaultPrefixes)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var server = new WebServer(prefixes: prefixes, router: router, wwwroot: wwwroot);
        Console.WriteLine("Listening on: " + string.Join(", ", prefixes));
        await server.StartAsync();
    }
}
