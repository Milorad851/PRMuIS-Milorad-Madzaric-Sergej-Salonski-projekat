using System;
using System.Collections.Generic;
using System.Text;

namespace Sedmica.Common
{
    public class Spil
    {
        //inicijalizacija liste karata svih ona je ridonli
        private readonly List<Karta> _karte = new List<Karta>();
        //rng koji svi obozavamo i sigurno nece pravit probleme kad se ova igra bude igrala u kafani
        private static readonly Random _rng = new Random();


        public int PreostaloKarata => _karte.Count;

        public Spil ()
        {
            Inicijalizuj();
            Promjesaj();
        }

        public void Inicijalizuj()
        {
            _karte.Clear();
            string[] znakovi = { "Herc", "Piko", "Karo", "Tref" }; //znakovi u spilu logicno
            int[] brojevi = { 7, 8, 9, 10, 11, 12, 13, 14 }; // brojevi koje koristimo gdje je 11 zandar 12 dama pa nadalje i as kec = 14 logicno

            foreach(var znak in znakovi)
            {
                foreach(var broj in  brojevi)
                {
                    _karte.Add(new Karta(broj, znak));
                }

            }
        }

        //"Fisher-Yates" algoritam za nasumicno mjesanje karata neki random ahh algoritam odabran od strane yours truly geminaja ali ono ko da je bitno alg ko alg
        public void Promjesaj() 
        {
            int n = _karte.Count;
            while (n>1)
            {
                n--;
                int k = _rng.Next(n+1);
                (_karte[k], _karte[n]) = (_karte[n], _karte[k]);
            }
        }

        //vuce se karta sa vrha spila vraca null ako smo ispraznili spil

        public Karta? PovuciKartu()
        {
            if (_karte.Count == 0) return null;
            
            
            Karta prva = _karte[0];
            _karte.RemoveAt(0);
            return prva;

        }

        //deljenje svakom igracu po 4 rendom karte na pocetku

        public void PodeliPocetneKarte(List<Igrac> igraci)
        {
            foreach (var igrac in igraci)
            {
                igrac.KarteURuci.Clear();
                for (int i = 0; i < 4; i++)
                {
                    var karta = PovuciKartu();
                    if (karta != null)
                        igrac.KarteURuci.Add(karta);
                }
            }
        }
    }
}
