using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Sedmica.Client
{
    public class Client
    {
        private const string ServerIp = "127.0.0.1";
        private const int ServerUdpPort = 9000;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Console.Write("Unesi ime: ");
            string ime = Console.ReadLine()?.Trim() ?? "Igrac";

            Console.Write("Unesi prezime: ");
            string prezime = Console.ReadLine()?.Trim() ?? "Prezime";

            Console.Write("Unesi tim (1 ili 2): ");
            if (!int.TryParse(Console.ReadLine(), out int tim) || (tim != 1 && tim != 2))
            {
                tim = 1;
            }

            // =========================================================================
            // ZADATAK 2: UDP PRIJAVA I DOBIJANJE TCP PORTA
            // =========================================================================
            Socket udpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            EndPoint serverUdpEp = new IPEndPoint(IPAddress.Parse(ServerIp), ServerUdpPort);

            byte[] prijavaBytes = Encoding.UTF8.GetBytes($"PRIJAVA|{ime}|{prezime}|{tim}");
            udpSocket.SendTo(prijavaBytes, serverUdpEp);

            Console.WriteLine("[KLIJENT] Prijava poslata. Cekam odgovor servera...");

            byte[] udpBuf = new byte[1024];
            EndPoint posiljalac = new IPEndPoint(IPAddress.Any, 0);
            int tcpPort = -1;

            udpSocket.ReceiveTimeout = 500;

            while (tcpPort == -1)
            {
                try
                {
                    int primljeno = udpSocket.ReceiveFrom(udpBuf, ref posiljalac);
                    string odgovor = Encoding.UTF8.GetString(udpBuf, 0, primljeno).Trim();
                    string[] delovi = odgovor.Split('|');

                    if (delovi[0] == "CEKANJE")
                    {
                        Console.WriteLine($"[SERVER] {delovi[1]}");
                    }
                    else if (delovi[0] == "START_TCP" && delovi.Length == 2)
                    {
                        tcpPort = int.Parse(delovi[1]);
                    }
                }
                catch (SocketException ex) when (ex.SocketErrorCode == SocketError.TimedOut)
                {
                    // Ponavljamo upit dok se svi igraci ne skupe i server ne otvori TCP
                    udpSocket.SendTo(prijavaBytes, serverUdpEp);
                }
            }
            udpSocket.Close();

            // =========================================================================
            // ZADATAK 5 & 7: TCP POVEZIVANJE, POLLING I VIZUELIZACIJA U REALNOM VREMENU
            // =========================================================================
            Socket tcpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            tcpSocket.Connect(new IPEndPoint(IPAddress.Parse(ServerIp), tcpPort));

            PosaljiLiniju(tcpSocket, $"HELLO|{ime}|{prezime}");

            StringBuilder prijemniBafer = new StringBuilder();
            string prethodniPrikaz = "";
            bool igraGotova = false;

            while (!igraGotova)
            {
                PosaljiLiniju(tcpSocket, "POLL");
                string odgovor = PrimajLiniju(tcpSocket, prijemniBafer);
                string[] delovi = odgovor.Split('|');

                if (delovi[0] == "KRAJ" && delovi.Length >= 7)
                {
                    Console.Clear();
                    Console.WriteLine("=========================================");
                    Console.WriteLine("             KRAJ PARTIJE!               ");
                    Console.WriteLine("=========================================");
                    Console.WriteLine($"Pobednik: TIM {delovi[1]}");
                    Console.WriteLine($"Razlog:   {delovi[6]}\n");
                    Console.WriteLine($"Tim 1 -> Stihovi: {delovi[4]} | Poeni: {delovi[2]}");
                    Console.WriteLine($"Tim 2 -> Stihovi: {delovi[5]} | Poeni: {delovi[3]}");
                    igraGotova = true;
                }
                else if (delovi[0] == "STANJE" && delovi.Length >= 8)
                {
                    bool naPotezu = delovi[1] == "1";
                    bool cekaNastavak = delovi[2] == "1";
                    string koIgra = delovi[3];
                    string preostalo = delovi[4];
                    string sto = delovi[5];
                    string rukaRaw = delovi[6];
                    string dogadjaj = delovi[7];

                    string trenutniSnapshot = $"{naPotezu}|{cekaNastavak}|{koIgra}|{preostalo}|{sto}|{rukaRaw}|{dogadjaj}";

                    if (trenutniSnapshot != prethodniPrikaz || naPotezu)
                    {
                        prethodniPrikaz = trenutniSnapshot;
                        PrikaziStanje(ime, tim, koIgra, preostalo, sto, rukaRaw, dogadjaj);
                    }

                    if (naPotezu)
                    {
                        string[] karteURuci = rukaRaw == "PRAZNO" ? Array.Empty<string>() : rukaRaw.Split(';');
                        bool potezPrihvacen = false;

                        while (!potezPrihvacen)
                        {
                            if (cekaNastavak)
                            {
                                Console.WriteLine("\n>>> PRESECEN SI! Izaberi kartu da nastavis (isti broj ili 7) ili 0 da preskocis:");
                                Console.Write($"Unos (0 ili 1-{karteURuci.Length}): ");
                            }
                            else
                            {
                                Console.Write($"\nNa potezu si! Izaberi kartu (1-{karteURuci.Length}): ");
                            }

                            string? unos = Console.ReadLine();
                            if (!int.TryParse(unos, out int izbor))
                            {
                                Console.WriteLine("Unesi validan broj.");
                                continue;
                            }

                            PosaljiLiniju(tcpSocket, $"POTEZ|{izbor}");
                            string rezPoteza = PrimajLiniju(tcpSocket, prijemniBafer);
                            string[] rezDelovi = rezPoteza.Split('|');

                            if (rezDelovi[0] == "OK")
                            {
                                potezPrihvacen = true;
                            }
                            else if (rezDelovi[0] == "KRAJ" && rezDelovi.Length >= 7)
                            {
                                PrikaziKrajPartije(rezDelovi);
                                igraGotova = true;
                                potezPrihvacen = true;

                            }
                            else
                            {
                                Console.WriteLine($"[UPOZORENJE] {(rezDelovi.Length > 1 ? rezDelovi[1] : rezPoteza)}");
                            }
                        }
                    }
                    else
                    {
                        Thread.Sleep(400);
                    }
                }
            }

            tcpSocket.Close();
            Console.WriteLine("\nPritisni Enter za izlaz...");
            Console.ReadLine();
        }

        private static void PrikaziStanje(string ime, int tim, string koIgra, string preostalo, string sto, string rukaRaw, string dogadjaj)
        {
            Console.Clear();
            Console.WriteLine("==================================================");
            Console.WriteLine($" SEDMICA | Igrac: {ime} (Tim {tim}) | Spil: {preostalo} karata");
            Console.WriteLine("==================================================");
            if (dogadjaj.Contains("[!]"))
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"Poslednji potez: {dogadjaj}");
                Console.ResetColor();
            }
            else
            {
                Console.WriteLine($"Poslednji potez: {dogadjaj}");
            }
            Console.WriteLine($"Na redu:         {koIgra}");
            Console.WriteLine("--------------------------------------------------");
            Console.WriteLine($"STO: {(sto == "PRAZNO" ? "[prazno]" : sto)}");
            Console.WriteLine("--------------------------------------------------");
            Console.WriteLine("Tvoje karte u ruci:");

            if (rukaRaw == "PRAZNO")
            {
                Console.WriteLine("  (Nemas vise karata u ruci)");
            }
            else
            {
                string[] karte = rukaRaw.Split(';');
                for (int i = 0; i < karte.Length; i++)
                {
                    Console.WriteLine($"  {i + 1}. {karte[i]}");
                }
            }
            Console.WriteLine("==================================================");
        }
        private static void PrikaziKrajPartije(string[] delovi)
        {
            Console.Clear();
            Console.WriteLine("=========================================");
            Console.WriteLine("             KRAJ PARTIJE!               ");
            Console.WriteLine("=========================================");
            Console.WriteLine($"Pobednik: TIM {delovi[1]}");
            Console.WriteLine($"Razlog:   {delovi[6]}\n");
            Console.WriteLine($"Tim 1 -> Stihovi: {delovi[4]} | Poeni: {delovi[2]}");
            Console.WriteLine($"Tim 2 -> Stihovi: {delovi[5]} | Poeni: {delovi[3]}");
        }


        private static void PosaljiLiniju(Socket socket, string poruka)
        {
            try
            {
                byte[] podaci = Encoding.UTF8.GetBytes(poruka + "\n");
                socket.Send(podaci);
            }
            catch (SocketException)
            {
                // Veza je vec prekinuta; PrimajLiniju ce uredno obraditi kraj partije
            }
        }

        private static string PrimajLiniju(Socket socket, StringBuilder bafer)
        {
            byte[] temp = new byte[1024];
            try
            {
                while (true)
                {
                    string trenutni = bafer.ToString();
                    int idx = trenutni.IndexOf('\n');
                    if (idx != -1)
                    {
                        string linija = trenutni.Substring(0, idx).Trim();
                        bafer.Remove(0, idx + 1);
                        return linija;
                    }

                    int primljeno = socket.Receive(temp);
                    if (primljeno == 0) return "KRAJ|0|0|0|0|0|Veza sa serverom je prekinuta";
                    bafer.Append(Encoding.UTF8.GetString(temp, 0, primljeno));
                }
            }
            catch (SocketException)
            {
                return "KRAJ|0|0|0|0|0|Veza sa serverom je prekinuta";
            }
        }


    }
}