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

// Stanje partije (za lokalno igranje protiv bota)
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

object NapraviStanjeJson()
{
    var rez = igra.IgraJeGotova ? igra.IzracunajRezultatPartije() : null;
    return new
    {
        spil = igra.Spil.PreostaloKarata,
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

// 1. Uzmi trenutno stanje
app.MapGet("/api/stanje", () => Results.Ok(NapraviStanjeJson()));

// 2. Nova partija
app.MapPost("/api/nova", () =>
{
    NovaPartija();
    return Results.Ok(NapraviStanjeJson());
});

// 3. Odigraj potez (indeks >= 0 je karta, indeks == -1 je Preskoči)
app.MapPost("/api/potez/{indeks:int}", (int indeks) =>
{
    if (igra.IgraJeGotova || igra.TrenutniIgrac != ti)
        return Results.BadRequest(new { greska = "Nisi na potezu." });

    if (indeks == -1)
    {
        if (!igra.CekaSeOdlukaONastavku)
            return Results.BadRequest(new { greska = "Ne možeš sad da preskočiš." });

        igra.OdustaniOdNastavka();
        zadnjiDogadjaj = $"Preskočio si. Nosi: {igra.ZadnjiUzeoNosenje?.Ime}.";
    }
    else
    {
        if (indeks < 0 || indeks >= ti.KarteURuci.Count)
            return Results.BadRequest(new { greska = "Nevažeća karta." });

        var odigrana = ti.KarteURuci[indeks];
        if (!igra.OdigrajKartu(ti, indeks))
            return Results.BadRequest(new { greska = "Ta karta ne može da sječe! (Baci isti broj, 7 ili Preskoči)" });

        zadnjiDogadjaj = igra.Sto.Count == 0
            ? $"Odigrao si {odigrana}. Krug završen — nosi: {igra.ZadnjiUzeoNosenje?.Ime}."
            : $"Odigrao si {odigrana}.";
    }

    // Ako je sad bot na redu, pusti ga da odigra odmah
    while (!igra.IgraJeGotova && igra.TrenutniIgrac == bot)
    {
        if (igra.CekaSeOdlukaONastavku)
        {
            igra.OdustaniOdNastavka();
            zadnjiDogadjaj += $" | Bot preskočio — nosi: {igra.ZadnjiUzeoNosenje?.Ime}.";
        }
        else
        {
            int bi = igra.IzaberiPotezBota(bot);
            var bk = bot.KarteURuci[bi];
            igra.OdigrajKartu(bot, bi);
            zadnjiDogadjaj += igra.Sto.Count == 0
                ? $" | Bot bacio {bk} (nosi: {igra.ZadnjiUzeoNosenje?.Ime})."
                : $" | Bot bacio {bk}.";
        }
    }

    return Results.Ok(NapraviStanjeJson());
});

app.Run();
