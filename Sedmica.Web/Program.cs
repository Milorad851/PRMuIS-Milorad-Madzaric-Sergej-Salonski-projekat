using System;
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

List<Igrac> igraci = new List<Igrac>();
List<bool> jeBot = new List<bool>();
List<DateTime> zadnjiHeartbeat = new List<DateTime>();
IgraLogika? igra = null;
int potrebniIgraci = 2;
bool protivBota = false;
string aktivniMod = "";
string? napustioPoruka = null;
string zadnjiDogadjaj = "Čekaju se igrači...";
List<object>? prosliSto = null;
int prosliStoVerzija = 0;
int partijaVerzija = 1;

// Ukupni bodovi meča (do 21)
int ukupnoTim1 = 0;
int ukupnoTim2 = 0;
bool poeniUpisaniZaPartiju = false;
const int CILJ_POENA = 21;

string NazivModa(string mod) => mod switch
{
    "4" => "2v2",
    "bot" => "1v1 protiv bota",
    _ => "1v1"
};

// Slaže igrače strogo naizmjenično: Tim 1 -> Tim 2 -> Tim 1 -> Tim 2
List<Igrac> SloziNaizmjenicno(List<Igrac> lista)
{
    var t1 = lista.Where(x => x.Tim == 1).ToList();
    var t2 = lista.Where(x => x.Tim == 2).ToList();
    var rezultat = new List<Igrac>();
    int max = Math.Max(t1.Count, t2.Count);

    for (int i = 0; i < max; i++)
    {
        if (i < t1.Count) rezultat.Add(t1[i]);
        if (i < t2.Count) rezultat.Add(t2[i]);
    }
    return rezultat;
}

void ZapocniNovuPartijuSaIstimIgracima()
{
    napustioPoruka = null;
    prosliSto = null;
    prosliStoVerzija = 0;
    poeniUpisaniZaPartiju = false;
    partijaVerzija++;

    if (ukupnoTim1 >= CILJ_POENA || ukupnoTim2 >= CILJ_POENA)
    {
        ukupnoTim1 = 0;
        ukupnoTim2 = 0;
    }

    for (int i = 0; i < igraci.Count; i++)
    {
        if (!jeBot[i])
            zadnjiHeartbeat[i] = DateTime.UtcNow;
    }

    if (igraci.Count == potrebniIgraci)
    {
        var redosljed = SloziNaizmjenicno(igraci);
        igra = new IgraLogika(redosljed);
        zadnjiDogadjaj = $"Nova partija! Na potezu: {igra.TrenutniIgrac.Ime}.";
        OdigrajPotezeBotova();
    }
    else
    {
        igra = null;
        zadnjiDogadjaj = $"Čekamo igrače ({igraci.Count}/{potrebniIgraci})...";
    }
}

void ResetujSveZaNoviMod()
{
    igraci.Clear();
    jeBot.Clear();
    zadnjiHeartbeat.Clear();
    igra = null;
    aktivniMod = "";
    napustioPoruka = null;
    zadnjiDogadjaj = "Čekaju se igrači...";
    prosliSto = null;
    prosliStoVerzija = 0;
    ukupnoTim1 = 0;
    ukupnoTim2 = 0;
    poeniUpisaniZaPartiju = false;
    partijaVerzija++;
}

void ProvjeriIzlazak()
{
    if (igra == null || igra.IgraJeGotova || napustioPoruka != null)
        return;

    var sada = DateTime.UtcNow;
    for (int i = 0; i < igraci.Count; i++)
    {
        if (!jeBot[i] && (sada - zadnjiHeartbeat[i]).TotalSeconds > 6)
        {
            napustioPoruka = $"{igraci[i].Ime} je napustio partiju (zatvorio tab).";
            zadnjiDogadjaj = napustioPoruka;
            break;
        }
    }
}

void ProvjeriKrajPartijeIUpisiPoene()
{
    if (igra == null || !igra.IgraJeGotova || poeniUpisaniZaPartiju)
        return;

    var rez = igra.IzracunajRezultatPartije();
    ukupnoTim1 += rez.PoeniTim1;
    ukupnoTim2 += rez.PoeniTim2;
    poeniUpisaniZaPartiju = true;
}

void OdigrajPotezeBotova()
{
    if (igra == null) return;

    while (!igra.IgraJeGotova && napustioPoruka == null)
    {
        int idx = igraci.IndexOf(igra.TrenutniIgrac);
        if (idx < 0 || !jeBot[idx]) break;

        var bot = igraci[idx];
        List<object> snimakStola = igra.Sto.Select(p => (object)new
        {
            igrac = p.Igrac.Ime,
            tekst = p.Karta.ToString()
        }).ToList();

        if (igra.CekaSeOdlukaONastavku)
        {
            igra.OdustaniOdNastavka();
            prosliSto = snimakStola;
            prosliStoVerzija++;
            zadnjiDogadjaj += $" | {bot.Ime} preskočio — nosi: {igra.ZadnjiUzeoNosenje?.Ime}.";
        }
        else
        {
            int bi = igra.IzaberiPotezBota(bot);
            var bk = bot.KarteURuci[bi];
            snimakStola.Add(new { igrac = bot.Ime, tekst = bk.ToString() });
            igra.OdigrajKartu(bot, bi);

            if (igra.Sto.Count == 0)
            {
                prosliSto = snimakStola;
                prosliStoVerzija++;
                zadnjiDogadjaj += $" | {bot.Ime} bacio {bk} (nosi: {igra.ZadnjiUzeoNosenje?.Ime}).";
            }
            else
            {
                zadnjiDogadjaj += $" | {bot.Ime} bacio {bk}.";
            }
        }
    }

    ProvjeriKrajPartijeIUpisiPoene();
}

object NapraviStanjeJson(int mojId)
{
    ProvjeriIzlazak();
    ProvjeriKrajPartijeIUpisiPoene();

    var timovi = new
    {
        tim1 = new
        {
            bodovi = ukupnoTim1,
            igraci = igraci.Where(x => x.Tim == 1).Select(x => new { ime = x.Ime, naPotezu = igra != null && !igra.IgraJeGotova && igra.TrenutniIgrac == x }).ToList()
        },
        tim2 = new
        {
            bodovi = ukupnoTim2,
            igraci = igraci.Where(x => x.Tim == 2).Select(x => new { ime = x.Ime, naPotezu = igra != null && !igra.IgraJeGotova && igra.TrenutniIgrac == x }).ToList()
        },
        cilj = CILJ_POENA
    };

    if (napustioPoruka != null)
    {
        return new
        {
            cekamo = false,
            napustio = true,
            vratiNaLogin = false,
            partijaVerzija,
            timovi,
            dogadjaj = napustioPoruka
        };
    }

    if (igra == null || igraci.Count < potrebniIgraci)
    {
        return new
        {
            cekamo = true,
            vratiNaLogin = igraci.Count == 0,
            povezano = igraci.Count,
            potrebno = potrebniIgraci,
            partijaVerzija,
            timovi,
            dogadjaj = zadnjiDogadjaj
        };
    }

    var ja = igraci[mojId];
    var ostali = new List<object>();

    if (potrebniIgraci == 2)
    {
        var protivnik = igraci[mojId == 0 ? 1 : 0];
        ostali.Add(new { ime = protivnik.Ime, tim = protivnik.Tim, karata = protivnik.KarteURuci.Count, pozicija = "gore" });
    }
    else
    {
        var saigrac = igraci.FirstOrDefault(x => x != ja && x.Tim == ja.Tim);
        var protivnici = igraci.Where(x => x.Tim != ja.Tim).ToList();

        if (saigrac != null)
            ostali.Add(new { ime = saigrac.Ime, tim = saigrac.Tim, karata = saigrac.KarteURuci.Count, pozicija = "gore" });
        if (protivnici.Count > 0)
            ostali.Add(new { ime = protivnici[0].Ime, tim = protivnici[0].Tim, karata = protivnici[0].KarteURuci.Count, pozicija = "lijevo" });
        if (protivnici.Count > 1)
            ostali.Add(new { ime = protivnici[1].Ime, tim = protivnici[1].Tim, karata = protivnici[1].KarteURuci.Count, pozicija = "desno" });
    }

    var rez = igra.IgraJeGotova ? igra.IzracunajRezultatPartije() : null;

    return new
    {
        cekamo = false,
        napustio = false,
        vratiNaLogin = false,
        partijaVerzija,
        spil = igra.Spil.PreostaloKarata,
        timovi,
        ostali,
        mojTim = ja.Tim,
        naPotezuIme = igra.TrenutniIgrac.Ime,
        mojRed = igra.TrenutniIgrac == ja && !igra.IgraJeGotova,
        cekaNastavak = igra.CekaSeOdlukaONastavku && igra.TrenutniIgrac == ja,
        mozeDaNastavi = igra.TrenutniIgrac == ja && igra.MozeDaNastavi(ja),
        igraGotova = igra.IgraJeGotova,
        mecGotov = ukupnoTim1 >= CILJ_POENA || ukupnoTim2 >= CILJ_POENA,
        dogadjaj = zadnjiDogadjaj,
        sto = igra.Sto.Select(p => new
        {
            igrac = p.Igrac.Ime,
            tekst = p.Karta.ToString()
        }),
        prosliSto,
        prosliStoVerzija,
        ruka = ja.KarteURuci.Select((k, i) => new
        {
            indeks = i,
            tekst = k.ToString()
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

app.MapPost("/api/pridruzi", (string ime, string? mod, int? tim) =>
{
    if (napustioPoruka != null)
        ResetujSveZaNoviMod();

    string traziMod = string.IsNullOrWhiteSpace(mod) ? "2" : mod.Trim().ToLower();

    if (igraci.Count == 0)
    {
        aktivniMod = traziMod;
        if (aktivniMod == "bot")
        {
            protivBota = true;
            potrebniIgraci = 2;
        }
        else if (aktivniMod == "4")
        {
            protivBota = false;
            potrebniIgraci = 4;
        }
        else
        {
            aktivniMod = "2";
            protivBota = false;
            potrebniIgraci = 2;
        }
    }
    else if (traziMod != aktivniMod)
    {
        return Results.BadRequest(new { greska = $"Aktivna je partija za {NazivModa(aktivniMod)} — izaberi isti mod." });
    }

    if (igraci.Count >= potrebniIgraci)
        return Results.BadRequest(new { greska = $"Partija je već puna ({igraci.Count}/{potrebniIgraci})." });

    int maxPoTimu = potrebniIgraci / 2;
    int izabraniTim = (tim == 1 || tim == 2) ? tim.Value : 1;
    int uTimu = igraci.Count(x => x.Tim == izabraniTim);
    if (uTimu >= maxPoTimu)
        izabraniTim = izabraniTim == 1 ? 2 : 1;

    string cistoIme = string.IsNullOrWhiteSpace(ime) ? $"Igrac {igraci.Count + 1}" : ime.Trim();
    var novi = new Igrac(cistoIme, "", izabraniTim);
    igraci.Add(novi);
    jeBot.Add(false);
    zadnjiHeartbeat.Add(DateTime.UtcNow);
    int id = igraci.Count - 1;

    if (protivBota && igraci.Count == 1)
    {
        int botTim = izabraniTim == 1 ? 2 : 1;
        igraci.Add(new Igrac("Bot", "", botTim));
        jeBot.Add(true);
        zadnjiHeartbeat.Add(DateTime.UtcNow);
    }

    if (igraci.Count == potrebniIgraci)
    {
        var redosljed = SloziNaizmjenicno(igraci);
        igra = new IgraLogika(redosljed);
        zadnjiDogadjaj = $"Partija je počela! Na potezu: {igra.TrenutniIgrac.Ime}.";
        OdigrajPotezeBotova();
    }
    else
    {
        zadnjiDogadjaj = $"Čekamo igrače ({igraci.Count}/{potrebniIgraci})...";
    }

    return Results.Ok(new { id, ime = cistoIme, tim = izabraniTim });
});

app.MapGet("/api/stanje/{id:int}", (int id) =>
{
    if (id < 0 || id >= igraci.Count)
        return Results.Ok(new { vratiNaLogin = true });

    if (!jeBot[id])
        zadnjiHeartbeat[id] = DateTime.UtcNow;

    return Results.Ok(NapraviStanjeJson(id));
});

app.MapPost("/api/izadji/{id:int}", (int id) =>
{
    if (id >= 0 && id < igraci.Count && !jeBot[id] && igra != null && !igra.IgraJeGotova)
    {
        napustioPoruka = $"{igraci[id].Ime} je napustio partiju (zatvorio tab).";
        zadnjiDogadjaj = napustioPoruka;
    }
    return Results.Ok();
});

app.MapPost("/api/reset", () =>
{
    if (napustioPoruka != null)
        ResetujSveZaNoviMod();
    else
        ZapocniNovuPartijuSaIstimIgracima();

    return Results.Ok(new { ok = true, partijaVerzija });
});

app.MapPost("/api/nova-igra", () =>
{
    ResetujSveZaNoviMod();
    return Results.Ok(new { ok = true });
});

app.MapPost("/api/potez/{id:int}/{indeks:int}", (int id, int indeks) =>
{
    if (igra == null || id < 0 || id >= igraci.Count)
        return Results.BadRequest(new { greska = "Igra nije počela." });

    if (napustioPoruka != null)
        return Results.BadRequest(new { greska = napustioPoruka });

    var ja = igraci[id];
    if (igra.IgraJeGotova || igra.TrenutniIgrac != ja)
        return Results.BadRequest(new { greska = "Nisi na potezu." });

    zadnjiHeartbeat[id] = DateTime.UtcNow;

    List<object> snimakStola = igra.Sto.Select(p => (object)new
    {
        igrac = p.Igrac.Ime,
        tekst = p.Karta.ToString()
    }).ToList();

    if (indeks == -1)
    {
        if (!igra.CekaSeOdlukaONastavku)
            return Results.BadRequest(new { greska = "Ne možeš sad da preskočiš." });

        igra.OdustaniOdNastavka();
        prosliSto = snimakStola;
        prosliStoVerzija++;
        zadnjiDogadjaj = $"{ja.Ime} je preskočio. Nosi: {igra.ZadnjiUzeoNosenje?.Ime}.";
    }
    else
    {
        if (indeks < 0 || indeks >= ja.KarteURuci.Count)
            return Results.BadRequest(new { greska = "Nevažeća karta." });

        var odigrana = ja.KarteURuci[indeks];
        if (!igra.OdigrajKartu(ja, indeks))
            return Results.BadRequest(new { greska = "Ta karta ne može da sječe! (Baci isti broj, 7 ili Preskoči)" });

        snimakStola.Add(new { igrac = ja.Ime, tekst = odigrana.ToString() });

        if (igra.Sto.Count == 0)
        {
            prosliSto = snimakStola;
            prosliStoVerzija++;
            zadnjiDogadjaj = $"{ja.Ime} je odigrao {odigrana}. Krug završen — nosi: {igra.ZadnjiUzeoNosenje?.Ime}.";
        }
        else
        {
            zadnjiDogadjaj = $"{ja.Ime} je odigrao {odigrana}.";
        }
    }

    OdigrajPotezeBotova();

    return Results.Ok(NapraviStanjeJson(id));
});

app.Run();
