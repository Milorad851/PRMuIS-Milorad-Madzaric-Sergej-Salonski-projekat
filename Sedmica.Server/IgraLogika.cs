using Sedmica.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Sedmica.Server
{
    public class PotezNaStolu
    {
        public Igrac Igrac { get; set; }
        public Karta Karta { get; set; }

        public PotezNaStolu(Igrac igrac, Karta karta) 
        {
            Igrac = igrac;
            Karta = karta;
        }
    }
    public class IgraLogika
    {
        public Spil Spil { get; private set; }
        public List<Igrac> Igraci { get; private set; }

        public List<PotezNaStolu> Sto {  get; private set; } = new List<PotezNaStolu>();

        public int TrenutniIgracIndex { get; private set; } = 0;
        public Igrac? ZadnjiUzeoNosenje {  get; private set; }

        public Igrac TrenutniIgrac => Igraci[TrenutniIgracIndex];
        public int PrviIgracKrugaIndex { get; private set; } = 0;
        public int TrenutniPobjednikKrugaIndex { get; private set; } = 0;
        public bool CekaSeOdlukaONastavku {  get; private set; } = false;

        public bool IgraJeGotova => Igraci.All(i=>i.KarteURuci.Count == 0) && Spil.PreostaloKarata == 0;

        public IgraLogika(List<Igrac> igraci)
        {
            Igraci = igraci;
            Spil = new Spil();
            Spil.PodeliPocetneKarte(igraci);
        }

        public bool OdigrajKartu(Igrac igrac, int indeksKarteURuci)
        {
            if (igrac != TrenutniIgrac) return false;
            
            if(indeksKarteURuci < 0 || indeksKarteURuci >= igrac.KarteURuci.Count) return false;

            Karta odigrana = igrac.KarteURuci[indeksKarteURuci];

            //ceka se odluka o nastavku smije baciti samo ako je isti broj ili sedmica tj pitamo prvog
            if(CekaSeOdlukaONastavku)
            {
                int trazeniBroj = Sto[0].Karta.Broj;
                if(odigrana.Broj != trazeniBroj && odigrana.Broj != 7)
                    return false;
                
                CekaSeOdlukaONastavku = false;
            }

            igrac.KarteURuci.RemoveAt(indeksKarteURuci);

            Sto.Add(new PotezNaStolu(igrac, odigrana));

            if(Sto.Count == 1)
            {
                PrviIgracKrugaIndex = TrenutniIgracIndex;
                TrenutniPobjednikKrugaIndex = TrenutniIgracIndex;
            }
            else
            {
                //ako je neko umedjuvremenu presjekao opet trenutno "vodi"
                int trazeniBroj = Sto[0].Karta.Broj;
                if(odigrana.Broj == trazeniBroj || odigrana.Broj == 7)
                {
                    TrenutniPobjednikKrugaIndex = TrenutniIgracIndex;
                }

            }

            //prelaz na sljedeceg
            TrenutniIgracIndex = (TrenutniIgracIndex + 1) % Igraci.Count;


            //kad smo obisli krug pita se prvog
            if(Sto.Count % Igraci.Count == 0 )
            {
                Igrac prviIgrac = Igraci[PrviIgracKrugaIndex];
                Igrac trenutniPobjednik = Igraci[TrenutniPobjednikKrugaIndex];
                //da li je sjecen uopste u krugu
                bool presjecen = trenutniPobjednik.Tim != prviIgrac.Tim;

                if (presjecen)
                {
                    //pitamo prvog pusta li ili igra dalje
                    //ovde je bilo u uslovu presjecen && MozeDaNastavi(prviIgrac) ali sam napravio tako da igrac svaki put mora da potvrdi 
                    //predaju poteza da se igra ne nastavlja automatski kako ne bi odao da je prazan
                    //u test slucajevima protiv botova ne pravi razliku ali za igru sa pravim ljudima pravi veliku razliku u pracenju karata
                    TrenutniIgracIndex = PrviIgracKrugaIndex;
                    CekaSeOdlukaONastavku = true;
                }
                else
                {
                    //niko nije sjeko ili prvi igrac nema cime da nastavi kraj kruga
                    ZavrsiKrug();
                }
            }

            return true;
        }
        
        public bool MozeDaNastavi(Igrac igrac)
        {
            if (Sto.Count == 0) return false;
            int trazeniBroj = Sto[0].Karta.Broj;
            return igrac.KarteURuci.Any(k => k.Broj == trazeniBroj || k.Broj == 7);
        }


        public void OdustaniOdNastavka()
        {
            if (!CekaSeOdlukaONastavku) return; 
            CekaSeOdlukaONastavku = false;
            ZavrsiKrug();
        }

        private void ZavrsiKrug()
        {
            Igrac pobjednik = Igraci[TrenutniPobjednikKrugaIndex];

            //sve karte sa stola idu kod pobjednika
            foreach(var potez in Sto)
            {
                pobjednik.OsvojeneKarte.Add(potez.Karta);
            }
            ZadnjiUzeoNosenje = pobjednik;
            Sto.Clear();

            //pobjednik kruga igra prvi u sljedecem
            TrenutniIgracIndex = TrenutniPobjednikKrugaIndex;
            PrviIgracKrugaIndex = TrenutniPobjednikKrugaIndex;

            //gledamo koliko karata fali svakom igracu
            int ukupnoFali = Igraci.Sum(ig => Math.Max(0, 4 - ig.KarteURuci.Count));
            
            //ako igracima fale po dve karte a u spilu je ostalo 2/4 karte onda svakom djelimo po jednu
            if(Spil.PreostaloKarata < ukupnoFali)
            {
                int poIgracu = Spil.PreostaloKarata / Igraci.Count;
                for (int i = 0; i < Igraci.Count; i++)
                {
                    Igrac igracNaReduZaVucu = Igraci[(TrenutniPobjednikKrugaIndex + i) % Igraci.Count];
                    for(int j = 0; j < poIgracu; j++)
                    {
                        Karta? nova = Spil.PovuciKartu();
                        if(nova != null)
                        {
                            igracNaReduZaVucu.KarteURuci.Add(nova);
                        }
                    }
                }
            }
            //u slucaju da je sve normalno ide noramalna vuca
            else
            {
                for (int i = 0; i < Igraci.Count; i++)
                {
                    Igrac igracNaReduZaVucu = Igraci[(TrenutniPobjednikKrugaIndex + i) % Igraci.Count];
                    while (igracNaReduZaVucu.KarteURuci.Count < 4 && Spil.PreostaloKarata > 0)
                    {
                        Karta? nova = Spil.PovuciKartu();
                        if(nova != null)
                        {
                            igracNaReduZaVucu.KarteURuci.Add(nova);
                        }
                    }
                }
            }
        }

        //simulirani bot
        public int IzaberiPotezBota(Igrac bot)
        {
            //ako je sto prazan bot baca prvu kartu koju ima ili neku koja nije 7/10/A da bi ispo malo pametniji
            if (Sto.Count == 0)
                return 0;

            int trazeniBroj = Sto[0].Karta.Broj;

            //probaj naci isti broj kao prva karta na stolu ili ti ga presjeci
            for (int i = 0; i < bot.KarteURuci.Count; i++)
            {
                if (bot.KarteURuci[i].Broj == trazeniBroj)
                    return i;
            }
            //ako na stolu ima poena 10/A baci sedmicu ako je ima ilitiga sjece
            bool imaPoenaNaStolu = Sto.Any(p => p.Karta.Poeni);
            if (imaPoenaNaStolu)
            {
                for (int i = 0; i < bot.KarteURuci.Count; i++)
                {
                    if (bot.KarteURuci[i].Broj == 7)
                        return i;

                }
            }
            // i treci slucaj ako nema da sjece ili sedmicu da ne baca poklonjen stih
            for (int i = 0; i < bot.KarteURuci.Count; i++)
            {
                if (!bot.KarteURuci[i].Poeni && bot.KarteURuci[i].Broj != 7)
                    return i;
            }
            
            
            return 0;
        }
        //racunanje pobjednika 
        public class RezultatPartije
        {
            public List<Karta> OsvojeneKarte1 { get; set; } = new List<Karta>();
            public List<Karta> OsvojeneKarte2 { get; set; } = new List<Karta>();

            public int StihoviTim1 { get; set; }
            public int StihoviTim2 { get;set; }
            public int PoeniTim1 { get; set; }
            public int PoeniTim2 { get; set; }
            public int PobjednickiTim {  get; set; }
            public string Razlog { get; set; } = string.Empty;


        }
        

        public RezultatPartije IzracunajRezultatPartije()
        {
            var rez = new RezultatPartije();

            // kreiranje timskih nizova/listi OsvojeneKarte1 i OsvojeneKarte2
            foreach(var igrac in Igraci)
            {
                if (igrac.Tim == 1)
                    rez.OsvojeneKarte1.AddRange(igrac.OsvojeneKarte);
                else if (igrac.Tim == 2)
                    rez.OsvojeneKarte2.AddRange(igrac.OsvojeneKarte);
            }
        
            
            rez.StihoviTim1 = rez.OsvojeneKarte1.Count(k => k.Poeni);
            rez.StihoviTim2 = rez.OsvojeneKarte2.Count(k => k.Poeni);

            //slucaj prvi sve osvojene karte
            if(rez.OsvojeneKarte1.Count == 32)
            {
                rez.PoeniTim1 = 3;
                rez.PobjednickiTim = 1;
                rez.Razlog = "Tim 1 je pokupio sve karte i osvaja 3 poena";
            }
            else if (rez.OsvojeneKarte2.Count == 32)
            {
                rez.PoeniTim2 = 3;
                rez.PobjednickiTim = 2;
                rez.Razlog = "Tim 2 je pokupio sve karte i osvaja 3 poena";
            }
            //slucaj 2 odneseni svi stihovi
            else if(rez.StihoviTim1 == 8)
            {
                rez.PoeniTim1 = 2;
                rez.PobjednickiTim = 1;
                rez.Razlog = "Tim 1 je pokupio sve stihove i osvaja 2 poena";
            }
            else if (rez.StihoviTim2 == 8)
            {
                rez.PoeniTim2 = 2;
                rez.PobjednickiTim = 2;
                rez.Razlog = "Tim 2 je pokupio sve stihove i osvaja 2 poena";
            }
            //slucaj 3 vise stihova
            else if(rez.StihoviTim1 > rez.StihoviTim2)
            {
                rez.PoeniTim1 = 1;
                rez.PobjednickiTim = 1;
                rez.Razlog = $"Tim 1 ima vise stihova ({rez.StihoviTim1}: {rez.StihoviTim2}) od tima 2 i osvaja 1 poen";
            }
            else if (rez.StihoviTim2 > rez.StihoviTim1)
            {
                rez.PoeniTim2 = 1;
                rez.PobjednickiTim = 2;
                rez.Razlog = $"Tim 2 ima vise stihova ({rez.StihoviTim2}: {rez.StihoviTim1}) od tima 1 i osvaja 1 poen";
            }
            //slucaj 4 egal zadnje nosenje uzima poen
            else
            {
                if(ZadnjiUzeoNosenje != null)
                {
                    rez.PobjednickiTim = ZadnjiUzeoNosenje.Tim;
                    if (rez.PobjednickiTim == 1) rez.PoeniTim1 = 1;
                    else rez.PoeniTim2 = 1;

                    rez.Razlog = $"Egal po stihovima (4 : 4), zadnje nosenje je uzeo tim {rez.PobjednickiTim} ({ZadnjiUzeoNosenje.Ime}) i osvaja 1 poen";
                }
            }
            // azuriranje broja poena na samim igracima pobjednickog tima
            foreach(var igrac in Igraci)
            {
                if (igrac.Tim == 1) igrac.BrojPoena += rez.PoeniTim1;
                if (igrac.Tim == 2) igrac.BrojPoena += rez.PoeniTim2;
            }
            
            return rez;
        }
    }
}
