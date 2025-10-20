


using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Memory_Game
{
    /// <summary>
    /// Interaktionslogik für MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        DispatcherTimer timer = new DispatcherTimer();

        // Zeit-/Spielstatus
        int tenthsOfSec = 0;
        int matchsFound;
        bool matchFound = false;
        TextBlock textblockclicked;
        bool startgame = false;

        // Klick-Limit (Level-Feature)
        int clicksUsed = 0;
        int clickLimit = int.MaxValue; // Level 1 (Beginner) = ∞

        // Zeit-Limit (Level-Feature)
        int timeLimitTicks = int.MaxValue; // Ticks gemäß deiner Anzeige (/4F)
        bool useTimeLimit = false;         // Zeitlimit aktiv?

        // EIN Random für alle Verteilungen
        private readonly Random random = new Random();

        public MainWindow()
        {
            InitializeComponent();

            timer.Interval = TimeSpan.FromMilliseconds(100);
            timer.Tick += Timer_Tick;

            // Board vorbereiten (ohne Start)
            startGame();
            timeTextBlock.Text = "Ready. Press Start";
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            tenthsOfSec++;
            timeTextBlock.Text = (tenthsOfSec / 4F).ToString("0.0s"); // bewusst /4F

            // --- ZEITLIMIT: 30s in Level 2 (oder aus in Level 1) ---
            if (useTimeLimit && tenthsOfSec >= timeLimitTicks && matchsFound < 8)
            {
                timer.Stop();
                startgame = false; // weitere Klicks blockieren
                timeTextBlock.Text = (tenthsOfSec / 4) + " TIME OVER – play again ?";
                return;
            }

            // Sieg?
            if (matchsFound == 8)
            {
                timer.Stop();
                timeTextBlock.Text = tenthsOfSec / 4 + " play again ?";
                startgame = false; // erst wieder Start drücken
            }
        }

        // Start-Button: mischen, Zähler resetten, Timer starten
        private void startButton_Click(object sender, RoutedEventArgs e)
        {
            startgame = true;
            tenthsOfSec = 0;
            clicksUsed = 0;
            timeTextBlock.Text = "0.0s";

            startGame();
            timer.Start();
        }

        private void startGame()
        {
            var memorycards = new List<string>() {
                "😊","😊","❤","❤","🌹","🌹",
                "🐉","🐉",
                "🐱","🐱",
                "🚀","🚀",
                "👽","👽","🧠","🧠"
            };

            matchsFound = 0;
            matchFound = false;
            tenthsOfSec = 0;
            textblockclicked = null;

            // Alle TextBlocks neu befüllen
            foreach (TextBlock textBlock in mainGrid.Children.OfType<TextBlock>())
            {
                if (textBlock == timeTextBlock) continue;

                int index = random.Next(memorycards.Count);
                string nextCard = memorycards[index];
                textBlock.Tag = nextCard;                  // verdeckter Wert
                textBlock.Text = "?";                      // Anzeige verdeckt
                textBlock.Visibility = Visibility.Visible; // sicher sichtbar
                memorycards.RemoveAt(index);
            }

            // Timer wird NICHT hier gestartet (Start-Button macht das)
        }

        bool isBusy = false; // während Wartephasen keine Klicks annehmen

        private async void TextBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!startgame) return;
            if (isBusy) return;

            TextBlock textBlock = sender as TextBlock;
            if (textBlock == null) return;
            if (textBlock == timeTextBlock) return;

            // Schon offen? Dann nichts tun
            if (textBlock.Text != "?") return;

            // --- KLICKLIMIT: Level 2 = 32 Klicks ---
            if (clicksUsed >= clickLimit)
            {
                // Limit erreicht -> verlieren
                timer.Stop();
                startgame = false;
                timeTextBlock.Text = $"{tenthsOfSec / 4} GAME OVER (Limit erreicht) – play again ?";
                return;
            }
            clicksUsed++; // gültiger Aufdeck-Klick gezählt

            // Aufdecken (Symbol steckt in Tag)
            string symbol = textBlock.Tag as string;
            if (symbol == null) return;
            textBlock.Text = symbol;

            if (!matchFound)
            {
                // Erste Karte
                textblockclicked = textBlock;
                matchFound = true;
                return;
            }

            // Zweite Karte
            if (textblockclicked != null && (textblockclicked.Tag as string) == symbol)
            {
                // Treffer: beide verschwinden – Klicks kurz blocken
                isBusy = true;
                try
                {
                    await Task.Delay(1000);
                    textBlock.Visibility = Visibility.Hidden;
                    textblockclicked.Visibility = Visibility.Hidden;
                    matchsFound++;

                    // Runde zurücksetzen
                    textblockclicked = null;
                    matchFound = false;

                    // Sofortiger Sieg-Check (zusätzlich zum Tick)
                    if (matchsFound == 8)
                    {
                        timer.Stop();
                        timeTextBlock.Text = tenthsOfSec / 4 + " play again ?";
                        startgame = false;
                    }
                }
                finally
                {
                    isBusy = false;
                }
            }
            else
            {
                // Kein Treffer: 1 s zeigen, dann zudecken
                isBusy = true;
                try
                {
                    await Task.Delay(1000);
                    textBlock.Text = "?";
                    if (textblockclicked != null) textblockclicked.Text = "?";

                    // Runde zurücksetzen
                    textblockclicked = null;
                    matchFound = false;
                }
                finally
                {
                    isBusy = false;
                }
            }
        }

        private void timeTextBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            // Nach Spielende: Klick auf Zeit bereitet neu vor (wartet wieder auf Start)
            if (matchsFound == 8 || (!startgame && (useTimeLimit || clicksUsed >= clickLimit)))
                startGame();
        }

        // Level 1 (Beginner): ∞ Klicks, KEIN Zeitlimit
        private void radioButtin1_Checked(object sender, RoutedEventArgs e)
        {
            if (radioButtin1.IsChecked == true)
            {
                clickLimit = int.MaxValue; // unbegrenzt
                useTimeLimit = false;
                timeLimitTicks = int.MaxValue;
                // Optional: startGame(); // wenn du beim Levelwechsel neu mischen willst
            }
        }

        // Level 2 (Intermediate): 32 Klicks, 30 Sekunden Zeitlimit
      

        private void radioButton2_Checked(object sender, RoutedEventArgs e)
        {
            if (radioButton2.IsChecked == true)
            {
                clickLimit = 32;
                useTimeLimit = true;
                timeLimitTicks = 30 * 4; // 30 s gemäß deiner Anzeige ( /4F )
                // Optional: startGame(); // wenn du beim Levelwechsel neu mischen willst
            }

        }
    }
}


