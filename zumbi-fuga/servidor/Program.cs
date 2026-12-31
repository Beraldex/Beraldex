using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FugaLotada.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;

namespace FugaLotada.Server
{
    /// <summary>Configuração. Nada aqui é segredo: o servidor de teste não tem credenciais de terceiros.</summary>
    public sealed class Settings
    {
        public string Database = "honk-teste.db", Url = "http://localhost:5080", PublicUrl, Game, AndroidFingerprint, AppleAppId, PlayStore, AppStore;
        /// <summary>Pedidos por minuto: por perfil, e criações de perfil e recuperações por endereço.</summary>
        public int PerPlayer = 120, PerAddress = 20, Lookups = 40;
        public Func<DateTime> Now = () => DateTime.UtcNow;

        public static Settings Read(string[] args)
        {
            string Get(string name) { int i = Array.IndexOf(args, "--" + name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : Environment.GetEnvironmentVariable("HONK_" + name.ToUpperInvariant()); }
            var s = new Settings();
            s.Database = Get("banco") ?? s.Database;
            s.Url = Get("url") ?? s.Url;
            s.PublicUrl = Get("endereco") ?? s.Url;
            s.Game = Get("jogo");
            s.AndroidFingerprint = Get("android");
            s.AppleAppId = Get("apple");
            s.PlayStore = Get("playstore");
            s.AppStore = Get("appstore");
            // Para testar a troca de semana sem esperar: --avancar 7 (dias).
            if (double.TryParse(Get("avancar"), out double days)) s.Now = () => DateTime.UtcNow.AddDays(days);
            return s;
        }
    }

    public static class Program
    {
        const string AppId = "com.beraldex.honkofthedead";

        public static void Main(string[] args)
        {
            var settings = Settings.Read(args);
            Console.WriteLine("Honk of the Dead, servidor de TESTE em " + settings.Url + " (banco " + Path.GetFullPath(settings.Database) + ")");
            Build(settings).Run();
        }

        sealed class Limiter
        {
            readonly ConcurrentDictionary<string, (long minute, int count)> seen = new ConcurrentDictionary<string, (long, int)>();
            public bool Allow(string key, int max)
            {
                long minute = Environment.TickCount64 / 60000;
                if (seen.Count > 50000) seen.Clear();
                return seen.AddOrUpdate(key, (minute, 1), (_, v) => v.minute == minute ? (minute, v.count + 1) : (minute, 1)).count <= max;
            }
        }

        public static WebApplication Build(Settings settings)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = Array.Empty<string>() });
            builder.WebHost.UseUrls(settings.Url);
            builder.WebHost.ConfigureKestrel(k => { k.Limits.MaxRequestBodySize = 512 * 1024; k.AddServerHeader = false; });
            builder.Logging.SetMinimumLevel(LogLevel.Warning);
            var app = builder.Build();
            var service = new Service(settings.Database) { Now = settings.Now };
            app.Lifetime.ApplicationStopped.Register(service.Dispose);
            var limiter = new Limiter();
            string site = (settings.PublicUrl ?? settings.Url).TrimEnd('/');

            object Card(Player p) => p == null ? null : new { nick = p.Nick, avatar = p.Avatar, frame = p.Frame, handle = p.Handle };
            object Mine(Player p) => new { nick = p.Nick, avatar = p.Avatar, frame = p.Frame, visibility = p.Visibility, invites = p.Invites };
            string Link(string code) => site + "/c/" + code;
            object Part(Service.Entry e) => new { board = e.Board, score = e.Total, stars = e.Stars, combo = e.Combo, quiet = e.Quiet };
            object Row(Service.Place r) => r.Hidden ? new { pos = r.Position, score = r.Score, me = false, hidden = true }
                : (object)new { pos = r.Position, score = r.Score, me = r.Me, nick = r.Who.Nick, avatar = r.Who.Avatar, frame = r.Who.Frame, handle = r.Me ? null : r.Who.Handle };
            object Duel(Player me, Service.Duel d) => new
            {
                code = d.Code, url = Link(d.Code), number = d.Number, seed = d.Seed, rules = d.Rules, print = d.Print, expires = d.Expires,
                status = d.Revoked ? "revoked" : d.Expires <= service.UnixNow ? "expired" : "open",
                mine = d.Player == me.Id, rematch = d.Parent != "", from = Card(d.From), to = Card(d.To),
                results = d.Results.Select(r => new { me = r.Who.Id == me.Id, owner = r.Who.Id == d.Player, who = Card(r.Who), part = Part(r.Entry), tries = r.Tries })
            };

            // Uma rota: confere o limite, identifica o jogador, executa e transforma recusas em respostas claras.
            void Map(string method, string path, bool auth, Func<HttpContext, Player, JsonElement, object> work) =>
                app.MapMethods("/v1/" + path, new[] { method }, async http =>
                {
                    int status = 200;
                    object answer;
                    try
                    {
                        string address = http.Connection.RemoteIpAddress?.ToString() ?? "?";
                        string header = http.Request.Headers.Authorization.ToString();
                        string token = header.StartsWith("Bearer ") ? header.Substring(7) : "";
                        Player me = null;
                        if (auth || token.Length > 0)
                        {
                            try { me = service.Who(token); }
                            catch (Refused) when (!auth) { }
                            catch (Refused) { if (!limiter.Allow("a" + address, settings.Lookups)) throw new Refused(429, "slow"); throw; }
                        }
                        if (me != null && !limiter.Allow("p" + me.Id, settings.PerPlayer)) throw new Refused(429, "slow");
                        if (me == null && !limiter.Allow("a" + address, path == "guest" || path == "recover" ? settings.PerAddress : settings.Lookups)) throw new Refused(429, "slow");
                        JsonElement body = default;
                        if (method == "POST" || method == "PUT")
                        {
                            try { body = (await JsonDocument.ParseAsync(http.Request.Body)).RootElement.Clone(); }
                            catch (JsonException) { throw new Refused(400, "json"); }
                            if (body.ValueKind != JsonValueKind.Object) throw new Refused(400, "json");
                        }
                        answer = work(http, me, body);
                    }
                    catch (Refused r)
                    {
                        status = r.Status;
                        if (status == 429) http.Response.Headers["Retry-After"] = "60";
                        answer = new { error = r.Message };
                    }
                    http.Response.StatusCode = status;
                    http.Response.Headers.CacheControl = "no-store";
                    if (answer is IResult result) { await result.ExecuteAsync(http); return; }
                    http.Response.ContentType = "application/json; charset=utf-8";
                    await http.Response.WriteAsync(answer as string ?? JsonSerializer.Serialize(answer));
                });

            string Text(JsonElement b, string name) => b.ValueKind == JsonValueKind.Object && b.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            int? Int(JsonElement b, string name) => b.ValueKind == JsonValueKind.Object && b.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int n) ? n : (int?)null;
            Run RunOf(JsonElement b) => new Run { Number = Int(b, "number") ?? -1, Seed = Int(b, "seed") ?? -1, Rules = Int(b, "rules") ?? 0, Print = Text(b, "print"), Moves = Text(b, "moves") };
            string Code(HttpContext h) => ((string)h.Request.RouteValues["code"] ?? "").ToUpperInvariant();
            string Pack(object o) => JsonSerializer.Serialize(o);

            Map("POST", "guest", false, (h, _, b) => { var (token, p) = service.Guest(Text(b, "key")); return new { token, me = Mine(p), now = service.UnixNow }; });
            Map("POST", "recover", false, (h, _, b) => { var (token, p) = service.Recover(Text(b, "code")); return new { token, me = Mine(p), now = service.UnixNow }; });
            Map("GET", "me", true, (h, me, b) => new { me = Mine(me), now = service.UnixNow });
            Map("POST", "me", true, (h, me, b) => new { me = Mine(service.Change(me, Int(b, "avatar"), Text(b, "visibility"), Text(b, "invites"), Int(b, "nick") == 1)) });
            Map("DELETE", "me", true, (h, me, b) => { service.Delete(me); return new { ok = true }; });
            Map("POST", "me/recovery", true, (h, me, b) => new { code = service.RecoveryCode(me) });

            Map("PUT", "save", true, (h, me, b) =>
            {
                var (ok, rev, data) = service.PutSave(me, Int(b, "base") ?? 0, Text(b, "data"));
                if (ok) return new { rev };
                h.Response.StatusCode = 409;
                return Results.Json(new { error = "conflict", rev, data }, statusCode: 409);
            });

            Map("GET", "week", true, (h, me, b) => new
            {
                week = service.Week, now = service.UnixNow, ends = Service.WeekEnds(service.Week), rules = Boards.Rules,
                boards = Enumerable.Range(0, Boards.WeeklyLevels.Length).Select(i => Boards.Weekly(service.Week, i)).Select(x => new { number = x.Number, seed = x.Seed, print = Service.PrintOf(x) }),
                mine = service.MyWeek(me, service.Week).Select(Part), last = service.MyWeek(me, service.Week - 1).Select(Part)
            });
            Map("POST", "week/{week:int}/{board:int}", true, (h, me, b) => service.Once(me, Text(b, "key"), () =>
            {
                var (score, best, total, improved) = service.Weekly(me, int.Parse((string)h.Request.RouteValues["week"]), int.Parse((string)h.Request.RouteValues["board"]), RunOf(b));
                return Pack(new { score = score.Total, stars = score.Stars, combo = score.Combo, quiet = score.Quiet, best, total, improved });
            }));
            Map("POST", "campaign", true, (h, me, b) => service.Once(me, Text(b, "key"), () =>
            {
                if (!b.TryGetProperty("runs", out var runs) || runs.ValueKind != JsonValueKind.Array || runs.GetArrayLength() > 20) throw new Refused(400, "runs");
                int rules = Int(b, "rules") ?? 0;
                if (rules != Boards.Rules) throw new Refused(409, "version");
                return Pack(new { results = runs.EnumerateArray().Select(r => { var run = RunOf(r); run.Rules = rules; int level = Int(r, "level") ?? 0; return new { level, stars = service.Campaign(me, level, run) }; }).ToList() });
            }));

            Map("GET", "ranking", true, (h, me, b) =>
            {
                string scope = h.Request.Query["scope"], period = h.Request.Query["period"];
                if ((scope != "global" && scope != "friends") || (period != "week" && period != "last" && period != "all")) throw new Refused(400, "query");
                int.TryParse(h.Request.Query["page"], out int page);
                var r = service.Ranking(me, scope, period, page);
                return new { rows = r.Rows.Select(Row), near = r.Near.Select(Row), me = r.Me == null ? null : Row(r.Me), players = r.Players, pages = r.Pages, next = r.Next, now = service.UnixNow, ends = Service.WeekEnds(service.Week) };
            });

            Map("GET", "friends", true, (h, me, b) =>
            {
                var (friends, blocked, invites) = service.Friends(me);
                return new { friends = friends.Select(Card), blocked = blocked.Select(Card), invites = invites.Select(i => new { code = i.Code, url = Link(i.Code), expires = i.Expires, accepted = i.Accepted }), now = service.UnixNow };
            });
            Map("POST", "friends/{handle}/{action}", true, (h, me, b) => { service.Act(me, (string)h.Request.RouteValues["handle"], (string)h.Request.RouteValues["action"]); return new { ok = true }; });
            Map("POST", "invites", true, (h, me, b) => service.Once(me, Text(b, "key"), () => { var i = service.NewInvite(me); return Pack(new { code = i.Code, url = Link(i.Code), expires = i.Expires }); }));
            Map("DELETE", "invites/{code}", true, (h, me, b) => { service.Revoke(me, Code(h)); return new { ok = true }; });
            Map("GET", "invites/{code}", false, (h, me, b) => { var (kind, from, status, expires) = service.Preview(me, Code(h)); return new { kind, from = new { nick = from.Nick, avatar = from.Avatar, frame = from.Frame }, status, expires, now = service.UnixNow }; });
            Map("POST", "invites/{code}/accept", true, (h, me, b) => { service.Answer(me, Code(h), true); return new { ok = true }; });
            Map("POST", "invites/{code}/decline", true, (h, me, b) => { service.Answer(me, Code(h), false); return new { ok = true }; });

            Map("GET", "challenges", true, (h, me, b) => new { list = service.Challenges(me).Select(d => Duel(me, d)), now = service.UnixNow });
            Map("POST", "challenges", true, (h, me, b) => service.Once(me, Text(b, "key"), () => Pack(Duel(me, service.NewChallenge(me, RunOf(b), Text(b, "to"))))));
            Map("GET", "challenges/{code}", true, (h, me, b) => Duel(me, service.Challenge(me, Code(h))));
            Map("POST", "challenges/{code}/result", true, (h, me, b) => service.Once(me, Text(b, "key"), () => Pack(Duel(me, service.Play(me, Code(h), RunOf(b))))));
            Map("POST", "challenges/{code}/rematch", true, (h, me, b) => service.Once(me, Text(b, "key"), () => Pack(Duel(me, service.Rematch(me, Code(h))))));

            // ------------------------------------------------------------ refúgio com amigos

            object Rescue(Service.Rescue r) => r == null ? new { ok = true } : new
            {
                code = r.Code, status = r.Status, mine = r.Mine, with = Card(r.With), goal = r.Goal, saved = r.Saved, expires = r.Expires, rules = Boards.Rules,
                sides = r.Sides.Select(s => new { number = s.Board.Number, seed = s.Board.Seed, print = Service.PrintOf(s.Board), people = s.People, saved = s.Saved, done = s.Done, mine = s.Mine, who = Card(s.Who) })
            };
            object Cups(List<Service.Trophy> list) => list.Select(t => new { week = t.Week, place = t.Place });
            Map("GET", "social", true, (h, me, b) =>
            {
                var s = service.Social(me);
                return new { open = s.Open, gifts = s.Gifts, left = s.Left, gifted = s.Gifted, visitable = s.Visitable, prizes = s.Prizes, trophies = Cups(s.Trophies), rescues = s.Rescues.Select(Rescue), duels = s.Duels, now = service.UnixNow };
            });
            Map("POST", "city", true, (h, me, b) => { service.City(me, Int(b, "open") == 1, Text(b, "look")); return new { ok = true }; });
            Map("GET", "friends/{handle}/city", true, (h, me, b) => { var (who, look, cups) = service.Visit(me, (string)h.Request.RouteValues["handle"]); return new { who = Card(who), look, trophies = Cups(cups) }; });
            Map("POST", "gifts/{handle}", true, (h, me, b) => service.Once(me, Text(b, "key"), () => Pack(new { left = service.Gift(me, (string)h.Request.RouteValues["handle"]) })));
            Map("POST", "gifts", true, (h, me, b) => service.Once(me, Text(b, "key"), () => { var (food, from) = service.Collect(me); return Pack(new { food, from }); }));
            Map("POST", "rescues", true, (h, me, b) => service.Once(me, Text(b, "key"), () => Pack(Rescue(service.StartRescue(me, Text(b, "friend"))))));
            Map("POST", "rescues/{code}/{action}", true, (h, me, b) => Rescue(service.ActRescue(me, Code(h), (string)h.Request.RouteValues["action"])));
            Map("POST", "rescues/{code}/part/{side:int}", true, (h, me, b) => service.Once(me, Text(b, "key"), () => Pack(Rescue(service.PlayRescue(me, Code(h), int.Parse((string)h.Request.RouteValues["side"]), RunOf(b))))));

            // ------------------------------------------------------------ página do convite e associação com os aplicativos

            string page = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "convite.html"));
            app.MapGet("/c/{code}", (string code, HttpContext http) =>
            {
                http.Response.Headers["Referrer-Policy"] = "no-referrer";
                http.Response.Headers["X-Content-Type-Options"] = "nosniff";
                http.Response.Headers["Content-Security-Policy"] = "default-src 'self'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; frame-ancestors 'none'";
                return Results.Content(page.Replace("{{WEB}}", settings.Game != null ? "/jogo/" : "").Replace("{{PLAY}}", settings.PlayStore ?? "").Replace("{{APPLE}}", settings.AppStore ?? ""), "text/html; charset=utf-8");
            });
            app.MapGet("/.well-known/assetlinks.json", () => settings.AndroidFingerprint == null ? Results.NotFound()
                : Results.Json(new[] { new { relation = new[] { "delegate_permission/common.handle_all_urls" }, target = new { @namespace = "android_app", package_name = AppId, sha256_cert_fingerprints = new[] { settings.AndroidFingerprint } } } }));
            app.MapGet("/.well-known/apple-app-site-association", () => settings.AppleAppId == null ? Results.NotFound()
                : Results.Json(new { applinks = new { details = new[] { new { appIDs = new[] { settings.AppleAppId + "." + AppId }, components = new[] { new Dictionary<string, string> { ["/"] = "/c/*" } } } } } }));
            app.MapGet("/", () => Results.Redirect(settings.Game != null ? "/jogo/" : "/saude"));
            app.MapGet("/saude", () => "ok");

            // Serve a versão de navegador no mesmo endereço, para o teste com dois jogadores.
            if (settings.Game != null)
            {
                app.Use((http, next) =>
                {
                    // Sem a barra no fim, os arquivos do jogo seriam procurados no lugar errado.
                    if (http.Request.Path.Value != "/jogo") return next(http);
                    http.Response.Redirect("/jogo/" + http.Request.QueryString);
                    return Task.CompletedTask;
                });
                app.MapGet("/jogo/StreamingAssets/online.txt", () => Results.Text("."));
                var files = new PhysicalFileProvider(Path.GetFullPath(settings.Game));
                app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files, RequestPath = "/jogo" });
                app.UseStaticFiles(new StaticFileOptions { FileProvider = files, RequestPath = "/jogo", ServeUnknownFileTypes = true });
            }
            return app;
        }
    }
}
