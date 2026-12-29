using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Sedmica.Common;

namespace Sedmica.Server
{
    public class Server
    {
        private const int UdpPort = 9000;
        private const int TcpPort = 9001;

        private class KlijentVeza
        {
            public Igrac Igrac { get; set; }
            public Socket TcpSocket { get; set; }
            public StringBuilder PrijemniBafer { get; set; } = new StringBuilder();

            public KlijentVeza(Igrac igrac, Socket tcpSocket)
            {
                Igrac = igrac;
                TcpSocket = tcpSocket;
            }
        }

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Console.Write("Unesi broj igraca za partiju (2 ili 4): ");
            if (!int.TryParse(Console.ReadLine(), out int potrebanBrojIgraca) || (potrebanBrojIgraca != 2 && potrebanBrojIgraca != 4))
            {
                potrebanBrojIgraca = 2;
                Console.WriteLine("Nevazeci unos. Postavljeno na 2 igraca.");
            }

            // =========================================================================
            // ZADATAK 2: UDP INICIJALIZACIJA I PRIJEM IGRACA (NEBLOKIRAJUCI + SELECT)
            // =========================================================================
            Socket udpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            udpSocket.Bind(new IPEndPoint(IPAddress.Any, UdpPort));
            udpSocket.Blocking = false;

            Console.WriteLine($"[UDP] Server slusa na portu {UdpPort}. Cekam {potrebanBrojIgraca} igraca...");

            List<(Igrac Igrac, EndPoint Adresa)> prijave = new List<(Igrac, EndPoint)>();
            byte[] udpBuffer = new byte[1024];
            int maxPoTimu = potrebanBrojIgraca / 2;

            while (prijave.Count < potrebanBrojIgraca)
            {
                List<Socket> readSockets = new List<Socket> { udpSocket };
                Socket.Select(readSockets, null, null, 1_000_000);

                if (readSockets.Contains(udpSocket))
                {
                    EndPoint klijentEp = new IPEndPoint(IPAddress.Any, 0);
                    try
                    {
                        int primljeno = udpSocket.ReceiveFrom(udpBuffer, ref klijentEp);
                        string poruka = Encoding.UTF8.GetString(udpBuffer, 0, primljeno).Trim();

                        string[] delovi = poruka.Split('|');
                        if (delovi.Length == 4 && delovi[0] == "PRIJAVA")
                        {
                            if (!prijave.Any(p => p.Adresa.Equals(klijentEp)))
                            {
                                string ime = delovi[1];
                                string prezime = delovi[2];
                                if (!int.TryParse(delovi[3], out int tim) || (tim != 1 && tim != 2))
                                {
                                    tim = (prijave.Count % 2) + 1;
                                }

                                int vecUTimu = prijave.Count(p => p.Igrac.Tim == tim);
                                if (vecUTimu >= maxPoTimu)
                                {
                                    int slobodniTim = (tim == 1) ? 2 : 1;
                                    Console.WriteLine($"[UDP] Tim {tim} je pun! Prebacujem igraca {ime} u Tim {slobodniTim}.");
                                    tim = slobodniTim;
                                }

                                Igrac novi = new Igrac(ime, prezime, tim);
                                prijave.Add((novi, klijentEp));

                                Console.WriteLine($"[UDP] Prijavljen ({prijave.Count}/{potrebanBrojIgraca}): {ime} {prezime} (Tim {tim})");

                                byte[] ack = Encoding.UTF8.GetBytes($"CEKANJE|Prijavljeni ste u Tim {tim} ({prijave.Count}/{potrebanBrojIgraca}). Cekaju se ostali...");
                                udpSocket.SendTo(ack, klijentEp);
                            }
                        }
                    }
                    catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock) { }
                }
            }

            Socket tcpListenSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            tcpListenSocket.Bind(new IPEndPoint(IPAddress.Any, TcpPort));
            tcpListenSocket.Listen(potrebanBrojIgraca);
            tcpListenSocket.Blocking = false;

            Console.WriteLine($"[TCP] Svi igraci su tu. TCP port {TcpPort} je otvoren, cekam povezivanje...");

            byte[] startPoruka = Encoding.UTF8.GetBytes($"START_TCP|{TcpPort}");
            foreach (var p in prijave)
            {
                udpSocket.SendTo(startPoruka, p.Adresa);
            }

            List<KlijentVeza> veze = new List<KlijentVeza>();
            byte[] tcpTempBuf = new byte[1024];

            while (veze.Count < potrebanBrojIgraca)
            {
                List<Socket> checkRead = new List<Socket> { udpSocket, tcpListenSocket };
                Socket.Select(checkRead, null, null, 100_000);

                if (checkRead.Contains(udpSocket))
                {
                    EndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                    try
                    {
                        udpSocket.ReceiveFrom(udpBuffer, ref ep);
                        udpSocket.SendTo(startPoruka, ep);
                    }
                    catch (SocketException) { }
                }

                if (checkRead.Contains(tcpListenSocket))
                {
                    Socket klijentTcp = tcpListenSocket.Accept();
                    klijentTcp.Blocking = true;

                    int n = klijentTcp.Receive(tcpTempBuf);
                    string primljenoSve = Encoding.UTF8.GetString(tcpTempBuf, 0, n);

                    // Razdvajamo HELLO liniju od prvog POLL-a ako su stigli zajedno u istom paketu
                    int idx = primljenoSve.IndexOf('\n');
                    string hello = (idx != -1 ? primljenoSve.Substring(0, idx) : primljenoSve).Trim();
                    string ostatak = (idx != -1 ? primljenoSve.Substring(idx + 1) : "");

                    string[] delovi = hello.Split('|');
                    Igrac? pronadjen = null;
                    if (delovi.Length >= 3 && delovi[0] == "HELLO")
                    {
                        pronadjen = prijave
                            .Select(p => p.Igrac)
                            .FirstOrDefault(i => i.Ime == delovi[1] && i.Prezime == delovi[2] && !veze.Any(v => v.Igrac == i));
                    }

                    if (pronadjen == null)
                    {
                        pronadjen = prijave.Select(p => p.Igrac).First(i => !veze.Any(v => v.Igrac == i));
                    }

                    klijentTcp.Blocking = false;
                    var novaVeza = new KlijentVeza(pronadjen, klijentTcp);
                    if (!string.IsNullOrEmpty(ostatak))
                    {
                        novaVeza.PrijemniBafer.Append(ostatak);
                    }

                    veze.Add(novaVeza);
                    Console.WriteLine($"[TCP] Povezan igrac: {pronadjen.Ime} {pronadjen.Prezime} (Tim {pronadjen.Tim})");
                }
            }

            udpSocket.Close();
            tcpListenSocket.Blocking = true;

            var tim1Igraci = veze.Where(v => v.Igrac.Tim == 1).Select(v => v.Igrac).ToList();
            var tim2Igraci = veze.Where(v => v.Igrac.Tim == 2).Select(v => v.Igrac).ToList();
            List<Igrac> igraciZaPartiju = new List<Igrac>();
            for (int i = 0; i < maxPoTimu; i++)
            {
                igraciZaPartiju.Add(tim1Igraci[i]);
                igraciZaPartiju.Add(tim2Igraci[i]);
            }

            // =========================================================================
            // ZADATAK 5: KOORDINACIJA IGRE PREKO TCP-A (POLLING + REAL-TIME STANJE)
            // =========================================================================
            IgraLogika igra = new IgraLogika(igraciZaPartiju);
            string poslednjiDogadjaj = "Partija je pocela!";

            Console.WriteLine("\n[IGRA] Partija je zapocela!");

            bool sviObavesteniOKraju = false;
            bool klijentIzasao = false;
            HashSet<KlijentVeza> obavesteniOKraju = new HashSet<KlijentVeza>();
            IgraLogika.RezultatPartije? rezultatPartije = null;

            while (!sviObavesteniOKraju && !klijentIzasao)
            {
                // Prvo obradjujemo komande koje su vec u baferu (npr. POLL zalepljen uz HELLO)
                foreach (var veza in veze)
                {
                    if (veza.PrijemniBafer.Length > 0)
                    {
                        ObradiBaferVeze(veza, igra, ref poslednjiDogadjaj, obavesteniOKraju, ref rezultatPartije);
                    }
                }

                List<Socket> checkRead = veze.Select(v => v.TcpSocket).ToList();
                Socket.Select(checkRead, null, null, 200_000);

                foreach (var veza in veze)
                {
                    if (!checkRead.Contains(veza.TcpSocket)) continue;

                    try
                    {
                        int primljeno = veza.TcpSocket.Receive(tcpTempBuf);
                        if (primljeno == 0)
                        {
                            if(!igra.IgraJeGotova)
                            {
                                Console.WriteLine($"\n[PREKID] Igrac {veza.Igrac.Ime} {veza.Igrac.Prezime} je napustio partiju!");
                                klijentIzasao = true;
                            }
                            break;
                        }

                        veza.PrijemniBafer.Append(Encoding.UTF8.GetString(tcpTempBuf, 0, primljeno));
                        ObradiBaferVeze(veza, igra, ref poslednjiDogadjaj, obavesteniOKraju, ref rezultatPartije);
                    }
                    catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock) { }
                    catch (SocketException)
                    {
                        if(!igra.IgraJeGotova)
                        {
                            Console.WriteLine($"\n[PREKID] Igrac {veza.Igrac.Ime} {veza.Igrac.Prezime} je prekinuo vezu!");
                            klijentIzasao = true;
                        }
                        break;
                    }
                }

                if (klijentIzasao)
                {
                    foreach (var ostali in veze)
                    {
                        try
                        {
                            PosaljiLiniju(ostali.TcpSocket, "KRAJ|0|0|0|0|0|Jedan od igraca je napustio igru. Partija je prekinuta.");
                        }
                        catch { }
                    }
                    break;
                }

                if (igra.IgraJeGotova && obavesteniOKraju.Count == veze.Count)
                {
                    sviObavesteniOKraju = true;
                }
            }

            Console.WriteLine("[IGRA] Partija zavrsena. Zatvaram konekcije.");
            Thread.Sleep(500);
            foreach (var v in veze)
            {
                try { v.TcpSocket.Close(); } catch { }
            }
            tcpListenSocket.Close();
            Console.WriteLine("Pritisni Enter za izlaz...");
            Console.ReadLine();
        }

        private static void ObradiBaferVeze(KlijentVeza veza, IgraLogika igra, ref string poslednjiDogadjaj,HashSet<KlijentVeza> obavesteniOKraju, ref IgraLogika.RezultatPartije? rezultatPartije)
        {
            string sadrzaj = veza.PrijemniBafer.ToString();
            int indeksNovogReda;
            while ((indeksNovogReda = sadrzaj.IndexOf('\n')) != -1)
            {
                string komanda = sadrzaj.Substring(0, indeksNovogReda).Trim();
                sadrzaj = sadrzaj.Substring(indeksNovogReda + 1);

                string odgovor = ObradiKomandu(komanda, veza.Igrac, igra, ref poslednjiDogadjaj, ref rezultatPartije);
                PosaljiLiniju(veza.TcpSocket, odgovor);

                if (igra.IgraJeGotova && komanda == "POLL")
                {
                    obavesteniOKraju.Add(veza);
                }
            }
            veza.PrijemniBafer.Clear();
            veza.PrijemniBafer.Append(sadrzaj);
        }


        private static string ObradiKomandu(string komanda, Igrac igrac, IgraLogika igra, ref string poslednjiDogadjaj, ref IgraLogika.RezultatPartije? rezultatPartije)
        {
            if (komanda == "POLL")
            {
                if (igra.IgraJeGotova)
                {
                    rezultatPartije ??= igra.IzracunajRezultatPartije();
                    return $"KRAJ|{rezultatPartije.PobjednickiTim}|{rezultatPartije.PoeniTim1}|{rezultatPartije.PoeniTim2}|{rezultatPartije.StihoviTim1}|{rezultatPartije.StihoviTim2}|{rezultatPartije.Razlog}";
                }

                string stoStr = igra.Sto.Count == 0
                    ? "PRAZNO"
                    : string.Join("; ", igra.Sto.Select(p => $"{p.Igrac.Ime}: {p.Karta}"));

                string rukaStr = igrac.KarteURuci.Count == 0
                    ? "PRAZNO"
                    : string.Join(";", igrac.KarteURuci.Select(k => k.ToString() + (k.Poeni ? " (STIH)" : "")));

                bool naPotezu = (igra.TrenutniIgrac == igrac);
                string koIgra = $"{igra.TrenutniIgrac.Ime} {igra.TrenutniIgrac.Prezime}";
                bool cekaNastavak = igra.CekaSeOdlukaONastavku;
                int preostalo = igra.Spil.PreostaloKarata;

                return $"STANJE|{(naPotezu ? 1 : 0)}|{(cekaNastavak ? 1 : 0)}|{koIgra}|{preostalo}|{stoStr}|{rukaStr}|{poslednjiDogadjaj}";
            }
            else if (komanda.StartsWith("POTEZ|"))
            {
                if (igra.TrenutniIgrac != igrac)
                {
                    return "GRESKA|Nisi na potezu!";
                }

                if (!int.TryParse(komanda.Split('|')[1], out int izbor))
                {
                    return "GRESKA|Nevazeci unos!";
                }

                if (izbor == 0)
                {
                    if (!igra.CekaSeOdlukaONastavku)
                    {
                        return "GRESKA|Trenutno ne mozes da preskocis potez.";
                    }
                    igra.OdustaniOdNastavka();
                    poslednjiDogadjaj = $"{igrac.Ime} je preskocio nastavak. Nosenje uzima {igra.ZadnjiUzeoNosenje?.Ime}.";
                    Console.WriteLine($"[POTEZ] {poslednjiDogadjaj}");
                    return "OK|Preskoceno";
                }

                int indeks = izbor - 1;
                if (indeks < 0 || indeks >= igrac.KarteURuci.Count)
                {
                    return "GRESKA|Izaberi broj karte od 1 do " + igrac.KarteURuci.Count;
                }

                Karta odabrana = igrac.KarteURuci[indeks];
                bool uspesno = igra.OdigrajKartu(igrac, indeks);

                if (!uspesno)
                {
                    return "GRESKA|Ta karta ne moze da sjece! Baci isti broj kao prva karta, sedmicu (7) ili 0.";
                }

                if (igra.Sto.Count == 0)
                {
                    poslednjiDogadjaj = $"{igrac.Ime} je odigrao {odabrana}. Krug zavrsen, nosi: {igra.ZadnjiUzeoNosenje?.Ime}.";
                }
                else if (igra.Sto.Count > 1 && igra.TrenutniPobjednikKrugaIndex != igra.PrviIgracKrugaIndex)
                {
                    var prvi = igra.Igraci[igra.PrviIgracKrugaIndex];
                    var pobjednik = igra.Igraci[igra.TrenutniPobjednikKrugaIndex];

                    if (pobjednik.Tim != prvi.Tim)
                    {
                        poslednjiDogadjaj = $"{igrac.Ime} je odigrao {odabrana}. [!] {pobjednik.Ime} (Tim {pobjednik.Tim}) je presjekao {prvi.Ime}!";
                    }
                    else
                    {
                        poslednjiDogadjaj = $"{igrac.Ime} je odigrao {odabrana}. [INFO] {pobjednik.Ime} je presjekao svog saigraca {prvi.Ime}!";
                    }
                }
                else
                {
                    poslednjiDogadjaj = $"{igrac.Ime} je odigrao {odabrana}.";
                }


                Console.WriteLine($"[POTEZ] {poslednjiDogadjaj}");
                return "OK|Odigrano";
            }

            return "GRESKA|Nepoznata komanda";
        }

        private static void PosaljiLiniju(Socket socket, string poruka)
        {
            try
            {
                byte[] podaci = Encoding.UTF8.GetBytes(poruka + "\n");
                socket.Send(podaci);
            }
            catch (SocketException) { }
        }
    }
}