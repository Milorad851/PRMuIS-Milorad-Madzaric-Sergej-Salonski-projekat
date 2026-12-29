using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Sedmica.Common;
using Sedmica.Server;

namespace Sedmica.UI
{
    public partial class MainWindow : Window
    {
        private Igrac ti;
        private Igrac bot;
        private IgraLogika igra;
        private bool botRazmislja = false;

        public MainWindow()
        {
            InitializeComponent();
            PokreniNovuPartiju();
        }

        private void PokreniNovuPartiju()
        {
            ti = new Igrac("Igrač 1", "Ti", 1);
            bot = new Igrac("Bot", "Protivnik", 2);
            igra = new IgraLogika(new List<Igrac> { ti, bot });
            OsvjeziPrikaz();
        }

        private void OsvjeziPrikaz()
        {
            TxtSpil.Text = $"U špilu: {igra.Spil.PreostaloKarata}";
            PanelSto.Children.Clear();
            PanelRuka.Children.Clear();
            TxtHint.Text = "";

            // 1. Prikaz karata na stolu
            foreach (var potez in igra.Sto)
            {
                var kartica = NapraviVizuelnuKartu(potez.Karta, potez.Igrac.Ime, false);
                PanelSto.Children.Add(kartica);
            }

            // 2. Provjera kraja partije
            if (igra.IgraJeGotova)
            {
                var r = igra.IzracunajRezultatPartije();
                BtnPreskoci.Visibility = Visibility.Collapsed;
                TxtStatus.Text = "KRAJ PARTIJE!";

                var izbor = MessageBox.Show(
                    $"{r.Razlog}\n\n" +
                    $"Tim 1 (Ti): {r.OsvojeneKarte1.Count} karata | {r.StihoviTim1} štihova | {r.PoeniTim1} poena\n" +
                    $"Tim 2 (Bot): {r.OsvojeneKarte2.Count} karata | {r.StihoviTim2} štihova | {r.PoeniTim2} poena\n\n" +
                    $"Zadnje nošenje: {igra.ZadnjiUzeoNosenje?.Ime}\n\n" +
                    $"Hoćeš li novu partiju?",
                    "Kraj partije", MessageBoxButton.YesNo, MessageBoxImage.Information);

                if (izbor == MessageBoxResult.Yes)
                    PokreniNovuPartiju();
                return;
            }

            // 3. Prikaz tvojih karata u ruci
            bool mojRed = igra.TrenutniIgrac == ti && !botRazmislja;
            for (int i = 0; i < ti.KarteURuci.Count; i++)
            {
                int indeks = i; // lokalna kopija za lambda izraz
                var btn = NapraviDugmeKarte(ti.KarteURuci[i], mojRed);
                btn.Click += (s, e) => KlikNaKartu(indeks);
                PanelRuka.Children.Add(btn);
            }

            // 4. Status i dugme "Preskoči" za tuču / blef
            if (igra.TrenutniIgrac == ti)
            {
                if (igra.CekaSeOdlukaONastavku)
                {
                    TxtStatus.Text = "Presječen si! Nastavi ili preskoči.";
                    BtnPreskoci.Visibility = Visibility.Visible;
                    if (!igra.MozeDaNastavi(ti))
                        TxtHint.Text = "(Nemaš kartu za nastavak — klikni Preskoči)";
                }
                else
                {
                    TxtStatus.Text = "Tvoj potez!";
                    BtnPreskoci.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                TxtStatus.Text = "Bot igra...";
                BtnPreskoci.Visibility = Visibility.Collapsed;
                _ = OdigrajBotPotezAsync();
            }
        }

        private async void KlikNaKartu(int indeks)
        {
            if (igra.TrenutniIgrac != ti || botRazmislja) return;

            bool proslo = igra.OdigrajKartu(ti, indeks);
            if (!proslo)
            {
                TxtHint.Text = "Ta karta ne može da sječe! (Baci isti broj, 7 ili Preskoči)";
                return;
            }

            OsvjeziPrikaz();

            // Ako se krug završio i sto se očistio, kratko pokaži poruku ko nosi
            if (igra.Sto.Count == 0)
            {
                TxtStatus.Text = $"Nosi: {igra.ZadnjiUzeoNosenje?.Ime}";
                await Task.Delay(700);
                OsvjeziPrikaz();
            }
        }

        private async void BtnPreskoci_Click(object sender, RoutedEventArgs e)
        {
            if (!igra.CekaSeOdlukaONastavku || igra.TrenutniIgrac != ti) return;

            igra.OdustaniOdNastavka();
            TxtStatus.Text = $"Nosi: {igra.ZadnjiUzeoNosenje?.Ime}";
            await Task.Delay(500);
            OsvjeziPrikaz();
        }

        private async Task OdigrajBotPotezAsync()
        {
            if (botRazmislja) return;
            botRazmislja = true;

            await Task.Delay(600);

            if (igra.CekaSeOdlukaONastavku)
            {
                igra.OdustaniOdNastavka();
            }
            else
            {
                int botIndeks = igra.IzaberiPotezBota(bot);
                igra.OdigrajKartu(bot, botIndeks);
            }

            botRazmislja = false;
            OsvjeziPrikaz();
        }

        private Button NapraviDugmeKarte(Karta k, bool aktivno)
        {
            var btn = new Button
            {
                Width = 110,
                Height = 155,
                Margin = new Thickness(8, 0, 8, 0),
                Background = Brushes.White,
                BorderBrush = aktivno ? Brushes.Black : Brushes.Gray,
                BorderThickness = new Thickness(2),
                IsEnabled = aktivno,
                Cursor = System.Windows.Input.Cursors.Hand,
                Content = NapraviSadrzajKarte(k)
            };
            return btn;
        }

        private Border NapraviVizuelnuKartu(Karta k, string vlasnik, bool mala)
        {
            var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            panel.Children.Add(new TextBlock
            {
                Text = vlasnik,
                Foreground = Brushes.White,
                FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4)
            });

            var card = new Border
            {
                Width = 110,
                Height = 155,
                Background = Brushes.White,
                CornerRadius = new CornerRadius(8),
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(2),
                Child = NapraviSadrzajKarte(k)
            };
            panel.Children.Add(card);

            return new Border { Child = panel, Margin = new Thickness(12, 0, 12, 0) };
        }

        private Grid NapraviSadrzajKarte(Karta k)
        {
            // Pretpostavka: k.Znak ili ToString() sadrži Herc/Karo/Pik/Tref
            string tekst = k.ToString() ?? "";
            bool crvena = tekst.Contains("Herc") || tekst.Contains("Karo") || tekst.Contains("♥") || tekst.Contains("♦");
            Brush boja = crvena ? Brushes.Crimson : Brushes.Black;

            var grid = new Grid { Margin = new Thickness(6) };

            grid.Children.Add(new TextBlock
            {
                Text = tekst,
                Foreground = boja,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            if (k.Poeni)
            {
                grid.Children.Add(new TextBlock
                {
                    Text = "ŠTIH",
                    Foreground = Brushes.DarkGoldenrod,
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
            }

            return grid;
        }
    }
}
