using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Sedmica.Common;
using Sedmica.Server;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

Igrac ti = new Igrac("Ti", "", 1);
Igrac bot = new Igrac("Bot", "", 2);
IgraLogika igra = new IgraLogika(new List<Igrac> { ti, bot });
string zadnjiDogadjaj = "Partija je počela! Tvoj potez.";

void NovaPartija()
{
    ti = new Igrac("Ti", "", 1);
    bot = new Igrac("Bot", "", 2);
    igra = new IgraLogika(new List<Igrac> { ti, bot });
    zadnjiDogadjaj = "Nova partija je počela! Tvoj potez.";
}

object NapraviStanjeJson(List<object>? prikazProslogStola = null)
{
    var rez = igra.IgraJeGotova ? igra.IzracunajRezultatPartije() : null;
    return new
    {
        spil = igra.Spil.PreostaloKarata,
        botKarata = bot.KarteURuci.Count,
        mojRed = igra.TrenutniIgrac == ti && !igra.IgraJeGotova,
        cekaNastavak = igra.CekaSeOdlukaONastavku && igra.TrenutniIgrac == ti,
        mozeDaNastavi = igra.TrenutniIgrac == ti && igra.MozeDaNastavi(ti),
        igraGotova = igra.IgraJeGotova,
        dogadjaj = zadnjiDogadjaj,
        sto = igra.Sto.Select(p => new
        {
            igrac = p.Igrac.Ime,
            tekst = p.Karta.ToString(),
            stih = p.Karta.Poeni
        }),
        prosliSto = prikazProslogStola,
        ruka = ti.KarteURuci.Select((k, i) => new
        {
            indeks = i,
            tekst = k.ToString(),
            stih = k.Poeni
        }),
        rezultat = rez == null ? null : new
        {
            pobjednik = rez.PobjednickiTim,
            razlog = rez.Razlog,
            poeni1 = rez.PoeniTim1,
            poeni2 = rez.PoeniTim2,
            stihovi1 = rez.StihoviTim1,
            stihovi2 = rez.StihoviTim2
        }
    };
}

app.MapGet("/api/stanje", () => Results.Ok(NapraviStanjeJson()));

app.MapPost("/api/nova", () =>
{
    NovaPartija();
    return Results.Ok(NapraviStanjeJson());
});

app.MapPost("/api/potez/{indeks:int}", (int indeks) =>
{
    if (igra.IgraJeGotova || igra.TrenutniIgrac != ti)
        return Results.BadRequest(new { greska = "Nisi na potezu." });

    List<object> snimakStola = igra.Sto.Select(p => (object)new
    {
        igrac = p.Igrac.Ime,
        tekst = p.Karta.ToString(),
        stih = p.Karta.Poeni
    }).ToList();

    List<object>? prosliSto = null;

    if (indeks == -1)
    {
        if (!igra.CekaSeOdlukaONastavku)
            return Results.BadRequest(new { greska = "Ne možeš sad da preskočiš." });

        igra.OdustaniOdNastavka();
        prosliSto = new List<object>(snimakStola);
        snimakStola.Clear();
        zadnjiDogadjaj = $"Preskočio si. Nosi: {igra.ZadnjiUzeoNosenje?.Ime}.";
    }
    else
    {
        if (indeks < 0 || indeks >= ti.KarteURuci.Count)
            return Results.BadRequest(new { greska = "Nevažeća karta." });

        var odigrana = ti.KarteURuci[indeks];
        if (!igra.OdigrajKartu(ti, indeks))
            return Results.BadRequest(new { greska = "Ta karta ne može da sječe! (Baci isti broj, 7 ili Preskoči)" });

        snimakStola.Add(new { igrac = ti.Ime, tekst = odigrana.ToString(), stih = odigrana.Poeni });

        if (igra.Sto.Count == 0)
        {
            prosliSto = new List<object>(snimakStola);
            snimakStola.Clear();
            zadnjiDogadjaj = $"Odigrao si {odigrana}. Krug završen — nosi: {igra.ZadnjiUzeoNosenje?.Ime}.";
        }
        else
        {
            zadnjiDogadjaj = $"Odigrao si {odigrana}.";
        }
    }

    while (!igra.IgraJeGotova && igra.TrenutniIgrac == bot)
    {
        if (igra.CekaSeOdlukaONastavku)
        {
            igra.OdustaniOdNastavka();
            prosliSto ??= new List<object>(snimakStola);
            snimakStola.Clear();
            zadnjiDogadjaj += $" | Bot preskočio — nosi: {igra.ZadnjiUzeoNosenje?.Ime}.";
        }
        else
        {
            int bi = igra.IzaberiPotezBota(bot);
            var bk = bot.KarteURuci[bi];
            var novaKarta = new { igrac = bot.Ime, tekst = bk.ToString(), stih = bk.Poeni };
            igra.OdigrajKartu(bot, bi);

            if (igra.Sto.Count == 0)
            {
                snimakStola.Add(novaKarta);
                prosliSto ??= new List<object>(snimakStola);
                snimakStola.Clear();
                zadnjiDogadjaj += $" | Bot bacio {bk} (nosi: {igra.ZadnjiUzeoNosenje?.Ime}).";
            }
            else
            {
                snimakStola.Add(novaKarta);
                zadnjiDogadjaj += $" | Bot bacio {bk}.";
            }
        }
    }

    return Results.Ok(NapraviStanjeJson(prosliSto));
});

app.Run();
