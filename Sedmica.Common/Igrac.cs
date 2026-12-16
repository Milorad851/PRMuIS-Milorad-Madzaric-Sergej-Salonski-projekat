using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text;

namespace Sedmica.Common
{
    public class Igrac
    {
        public int Id { get; set; }
        public string Ime { get; set; } = string.Empty;
        public string Prezime { get; set; } = string.Empty;
        public int Tim { get; set; }// 1,2
        public int BrojPoena { get; set; }

        //karte koje igrac trenutno ima u ruci maks 4
        public List<Karta> KarteURuci { get; set; } = new List<Karta>();

        //osvojene karte igraca
        public List<Karta> OsvojeneKarte { get; set; } = new List<Karta>();

        public Igrac() { }

        public Igrac(string ime, string prezime, int tim)
        {
            Ime = ime;
            Prezime = prezime;
            Tim = tim;
            BrojPoena = 0;
        }


        //isto ko u klasi karta isto radi
        public string Serijalizuj() => JsonSerializer.Serialize(this);


        /*rucna serijalizacija
        public byte[] Serijalizuj()
        {
            using MemoryStream ms = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(ms);

            writer.Write(Ime ?? "");
            writer.Write(Prezime ?? "");
            writer.Write(BrojPoena);
            writer.Write(Tim);

            writer.Write()

        }*/


        //isto deserijalizacija ko u klasi karta isto radi
        public static Igrac? Deserijalizuj(string json) => JsonSerializer.Deserialize<Igrac>(json);
        
        
        /* rucna deserijalizacija 
         * public string Igrac Deserijalizuj(byte[] podaci)
         * {
         *      using (MemoryStream ms = new MemoryStream(podaci))
         *      {
         *          BinaryFormatter bf = new BinaryFormatter();
         *          return (Igrac)bf.Deserialize(ms);
         *      }
         * }
         */
    }
}
