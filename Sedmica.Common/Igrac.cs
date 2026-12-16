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
        //public string Serijalizuj() => JsonSerializer.Serialize(this);


        /*rucna serijalizacija
        public byte[] Serijalizuj()
        {
            using MemoryStream ms = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(ms);

            writer.Write(Id);
            writer.Write(Ime ?? "");
            writer.Write(Prezime ?? "");
            writer.Write(Tim);
            writer.Write(BrojPoena);

            writer.Write(KarteURuci.Count);
            foreach(var k in KarteURuci)
            {
                writer.Write(k.Broj);
                writer.Write(k.Znak ?? "");
            }

            writer.Write(OsvojeneKarte.Count);
            foreach(var k in OsvojeneKarte)
            {
                writer.Write(k.Broj);
                writer.Write(k.Znak ?? "");
            }
            return ms.ToArray();
        }*/


        //isto deserijalizacija ko u klasi karta isto radi
        public static Igrac? Deserijalizuj(string json) => JsonSerializer.Deserialize<Igrac>(json);
        
        
        /* rucna deserijalizacija 
          public static Igrac Deserijalizuj(byte[] podaci)
          {
            using MemoryStream ms = new MemoryStream();
            using BinaryReader reader = new BinaryReader(ms);

            Igrac igrac = new Igrac
            {
                Id = reader.ReadInt32(),
                Ime = reader.ReadString(),
                Prezime = reader.ReadString(),
                Tim = reader.ReadInt32(),
                BrojPoena = reader.ReadInt32()
            };

            int brojURuci = reader.ReadInt32();
            for(int i = 0; i < brojURuci; i++)
            {
                igrac.KarteURuci.Add(new Karta(reader.ReadInt32(), reader.ReadString()));
            }

            int brojOsvojenih = reader.ReadInt32();
            for (int i = 0; i <= brojOsvojenih; i++)
            {
                igrac.OsvojeneKarte.Add(new Karta(reader.ReadInt32(), reader.ReadString()));
            }
            return igrac;
          }*/
         
    }
}
