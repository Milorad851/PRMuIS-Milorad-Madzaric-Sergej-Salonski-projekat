using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text;

namespace Sedmica.Common
{
    public class Karta
    {
        //brojevi karata od 7 do 10 11zandar 12dama 13kralj 14as
        public int Broj { get; set; }

        //herc piko karo tref
        public string Znak { get; set; } = string.Empty;

        public Karta() { }

        public Karta(int broj, string znak)
        {
            Broj = broj;
            Znak = znak;
        }


        public bool Poeni => Broj == 10 || Broj == 14; // ovo provjerava da li je karta stih ali prvo je dodjeljivala poene za stihove pa se zato zove poeni umjesto jeStih
        
        //redefinisan ToString za ispis A herc 10 karo...
        public override string ToString()
        {
            string naziv = Broj switch
            {
                11 => "J",
                12 => "Q",
                13 => "K",
                14 => "A",
                _=> Broj.ToString()
            };
            return $"{naziv} {Znak}";
        }

        //serijalizacija na mrezu
        public string Serijalizuj() => JsonSerializer.Serialize(this);

        /*pretvaranje karte u niz bajtova za slanje ilitiga serijalizacija al rucno
         *public byte[] Serijalizuj()
         *{
         *  using MemoryStream ms = new MemoryStream();
         *  using BinaryWriter writer = new BinaryWriter(ms);
         *  writer.Write(Broj);
         *  writer.Write(Znak);
         *  return ms.ToArray();
         *}
         */

        public static Karta? Deserijalizuj(string json) => JsonSerializer.Deserialize<Karta>(json);
        
        
        /*vracanje niza bajtova u objekat Karta ilitiga deserijalizacija al rucno
         * public static Karta Deserijalizuj(byte[] podaci)
         * {
         *   using MemoryStream ms = new MemoryStream(podaci);
         *   using BinaryReader reader = new BinaryReader(ms);
         *   int broj = reader.ReadInt32();
         *   string znak = reader.ReadString();
         *   return new Karta (broj, znak);
         * }
         */
    }
}
