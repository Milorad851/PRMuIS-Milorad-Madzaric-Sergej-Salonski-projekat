using System;
using System.Collections.Generic;
using Sedmica.Common;
using Sedmica.Server;

namespace Sedmica.Test
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            // Kreiranje igraca i bota
            Igrac ti = new Igrac("Milorad", "Madzaric", 1);
            Igrac bot = new Igrac("Bot", "Protivnik", 2);

            List<Igrac> igraci = new List<Igrac> { ti, bot };
            IgraLogika igra = new IgraLogika(igraci);

            Console.WriteLine("=== SEDMICA - KONZOLNI TEST (1 vs Bot) ===\n");

            int brojRunde = 1;

            while (!igra.IgraJeGotova)
            {
                Console.WriteLine($"\n--- POTEZ (Preostalo u spilu: {igra.Spil.PreostaloKarata}) ---");

                // Prikaz stanja na stolu
                Console.Write("STO: ");
                if (igra.Sto.Count == 0)
                {
                    Console.WriteLine("[prazno]");
                }
                else
                {
                    foreach (var p in igra.Sto)
                    {
                        Console.Write($"[{p.Igrac.Ime}: {p.Karta}] ");
                    }
                    Console.WriteLine();
                }

                Igrac naPotezu = igra.TrenutniIgrac;

                if (naPotezu == ti)
                {
                    Console.WriteLine("\nTvoje karte u ruci:");
                    for (int i = 0; i < ti.KarteURuci.Count; i++)
                    {
                        string stihOznaka = ti.KarteURuci[i].Poeni ? " (STIH)" : "";
                        Console.WriteLine($"  {i + 1}. {ti.KarteURuci[i]}{stihOznaka}");
                    }

                    if (igra.CekaSeOdlukaONastavku)
                    {
                        Console.WriteLine("\n>>> Presjecen si! Mozes da nastavis (isti broj ili 7) ili da preskocis.");
                        Console.WriteLine("  0. Preskoci (zavrsi krug, protivnik nosi)");

                        if (!igra.MozeDaNastavi(ti))
                        {
                            Console.WriteLine("  (Nemas kartu za nastavak - pritisni 0 da preskocis, ovde samo 'blefiras')");
                        }


                        int izbor = -1;
                        bool uspjesno = false;
                        while (!uspjesno)
                        {
                            Console.Write($"Izaberi (0 za preskakanje, ili 1-{ti.KarteURuci.Count}): ");
                            string? unos = Console.ReadLine();

                            if (!int.TryParse(unos, out izbor))
                                continue;

                            if (izbor == 0)
                            {
                                igra.OdustaniOdNastavka();
                                Console.WriteLine(">>> Preskocio si. Krug se zavrsava.");
                                uspjesno = true;
                            }
                            else if (izbor >= 1 && izbor <= ti.KarteURuci.Count)
                            {
                                Karta odigrana = ti.KarteURuci[izbor - 1];
                                if (igra.OdigrajKartu(ti, izbor - 1))
                                {
                                    Console.WriteLine($">>> Nastavio si sa: {odigrana}");
                                    uspjesno = true;
                                }
                                else
                                {
                                    Console.WriteLine("Ta karta ne moze da sjece! Izaberi isti broj kao prva karta, sedmicu (7) ili 0.");
                                }
                            }
                        }
                    }
                    else
                    {
                        int izbor = -1;
                        while (izbor < 1 || izbor > ti.KarteURuci.Count)
                        {
                            Console.Write($"Izaberi kartu (1-{ti.KarteURuci.Count}): ");
                            string? unos = Console.ReadLine();
                            if (!int.TryParse(unos, out izbor))
                                izbor = -1;
                        }

                        Karta odigrana = ti.KarteURuci[izbor - 1];
                        igra.OdigrajKartu(ti, izbor - 1);
                        Console.WriteLine($">>> Odigrao si: {odigrana}");
                    }
                }
                else
                {
                    if (igra.CekaSeOdlukaONastavku)
                    {
                        igra.OdustaniOdNastavka();
                        Console.WriteLine(">>> Bot je preskocio nastavak.");
                    }
                    else
                    {
                        int botIndeks = igra.IzaberiPotezBota(bot);
                        Karta botKarta = bot.KarteURuci[botIndeks];
                        igra.OdigrajKartu(bot, botIndeks);
                        Console.WriteLine($">>> Bot je odigrao: {botKarta}");
                    }
                }

                // Kad se sto ocisti (krug je zavrsen), ispisemo kratak info
                if (igra.Sto.Count == 0)
                {
                    Console.WriteLine($"--- Kraj kruga #{brojRunde}. Nosenje uzeo: {igra.ZadnjiUzeoNosenje?.Ime} ---");
                    brojRunde++;
                }
            }

            // Kraj partije - obracun rezultata po novim pravilima
            Console.WriteLine("\n=========================================");
            Console.WriteLine("             KRAJ PARTIJE!               ");
            Console.WriteLine("=========================================");

            var rezultat = igra.IzracunajRezultatPartije();

            Console.WriteLine($"Razlog: {rezultat.Razlog}\n");

            Console.WriteLine("+---------+---------------+----------+-------+");
            Console.WriteLine("| Tim     | Osv. karata   | Stihovi  | Poeni |");
            Console.WriteLine("+---------+---------------+----------+-------+");
            Console.WriteLine($"| Tim 1   | {rezultat.OsvojeneKarte1.Count,-13} | {rezultat.StihoviTim1,-8} | {rezultat.PoeniTim1,-5} |");
            Console.WriteLine($"| Tim 2   | {rezultat.OsvojeneKarte2.Count,-13} | {rezultat.StihoviTim2,-8} | {rezultat.PoeniTim2,-5} |");
            Console.WriteLine("+---------+---------------+----------+-------+");

            Console.WriteLine($"\nZadnje nosenje u partiji uzeo: {igra.ZadnjiUzeoNosenje?.Ime} (Tim {igra.ZadnjiUzeoNosenje?.Tim})");
            Console.WriteLine("\nPritisni bilo koji taster za izlaz...");
            Console.ReadKey();
        }
    }
}
