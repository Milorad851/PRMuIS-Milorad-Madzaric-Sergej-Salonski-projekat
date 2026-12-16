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
        public Igrac? ZadnjiUzeoStih {  get; private set; }

        public Igrac TrenutniIgrac => Igraci[TrenutniIgracIndex];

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
            igrac.KarteURuci.RemoveAt(indeksKarteURuci);

            Sto.Add(new PotezNaStolu(igrac, odigrana));

            //prelaz na sljedeceg
            TrenutniIgracIndex = (TrenutniIgracIndex + 1) % Igraci.Count;
            
            //ako su svi baicli po jednu kartu zavrsavamo krug
            if(Sto.Count == Igraci.Count)
            {
                ZavrsiKrug();
            }
            return true;
        }
        

        private void ZavrsiKrug()
        {
            int trazeniBroj = Sto[0].Karta.Broj;
            Igrac pobjednik = Sto[0].Igrac;

            //provjeravamo sjecenje i sedmicu
            for (int i = 1; i < Sto.Count; i++)
            {
                int baceniBroj = Sto[i].Karta.Broj;
                if(baceniBroj == trazeniBroj || baceniBroj == 7)
                {
                    pobjednik = Sto[i].Igrac;
                }
            }

            //sve karte sa stola idu kod onog koji je ondio
            foreach(var potez in Sto)
            {
                pobjednik.OsvojeneKarte.Add(potez.Karta);
            }


            ZadnjiUzeoStih = pobjednik;
            Sto.Clear();


            //pobjednik kruga igra prvi u narednom krugu
            int pobjednikIndeks = Igraci.IndexOf(pobjednik);
            TrenutniIgracIndex = pobjednikIndeks;

            //svi igraci vuku nove karte redom pocevsi od pobjednika
            for (int i = 0; i < Igraci.Count; i++)
            {
                Igrac igracNaReduZaVucu = Igraci[(pobjednikIndeks + i) % Igraci.Count];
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
}
