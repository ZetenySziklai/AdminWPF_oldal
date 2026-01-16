using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using AdminWPF.Models;

namespace AdminWPF
{
    /// <summary>
    /// AdminOldal - Fő ablak kezelése
    /// </summary>
    public partial class MainWindow : Window
    {
        // Ez az osztály kezeli az adatokat (asztalok, időpontok, foglalások)
        private AdatokLekerese adatokKezelo;

        // Ez jelzi, hogy van-e mentetlen változás
        private bool vanMentetlenValtozas = false;

        // Konstruktor - itt inicializáljuk az adatkezelőt
        public MainWindow()
        {
            InitializeComponent();
            adatokKezelo = new AdatokLekerese();
            this.Loaded += Window_Loaded;
        }

        // Window betöltésekor automatikusan betöltjük az adatokat az API-ból
        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await AdatokBetolteseAPIbol();
        }

        // ============================================
        // ADATOK BETÖLTÉSE AZ API-BÓL
        // ============================================
        /// <summary>
        /// Betölti az adatokat az API-ból (asztalok, időpontok, foglalások)
        /// Ha nincs adat vagy az API nem elérhető, üres táblát mutat
        /// </summary>
        private async System.Threading.Tasks.Task AdatokBetolteseAPIbol()
        {
            // Először töröljük az összes adatot, hogy biztosan ne legyen beégetett adat
            adatokKezelo.adatok.Clear();
            adatokKezelo.asztalKapacitasok.Clear();
            
            try
            {
                UpdateStatus("⏳ Adatok betöltése az API-ból...", Colors.Orange);

                // 1. LÉPÉS: Asztalok lekérése az API-ból
                var asztalEredmeny = await adatokKezelo.AsztalokLekereseAPIbol();
                
                if (!asztalEredmeny.Sikeres)
                {
                    // Ha nem sikerült (pl. API nem elérhető), NEM töltünk be semmilyen adatot
                    // Csak hibaüzenetet mutatunk
                    string hibaUzenet = "API nem elérhető: " + adatokKezelo.UtolsoHiba;
                    UpdateStatus("❌ " + hibaUzenet, Colors.Red);
                    
                    // Üres táblázat
                    dataGrid1.Columns.Clear();
                    dataGrid1.ItemsSource = null;
                    comboBoxAsztalTorlendo.Items.Clear();
                    comboBoxIdopontTorlendo.Items.Clear();
                    vanMentetlenValtozas = false;
                    
                    // Részletes hibaüzenet
                    string reszletesHiba = "Az API nem elérhető!\n\n" +
                        "Hiba részletek:\n" + adatokKezelo.UtolsoHiba + "\n\n" +
                        "Ellenőrizd:\n" +
                        "1. Fut-e a Backend? (npm run start vagy npm run dev)\n" +
                        "   URL: http://localhost:8000/api/asztalok\n" +
                        "2. Fut-e a MySQL? (XAMPP)\n" +
                        "3. Létre van-e hozva az 'asztalfoglalas' adatbázis?\n" +
                        "4. A backend fut-e a 8000-es porton?\n\n" +
                        "Teszteld a böngészőben:\n" +
                        "http://localhost:8000/api/asztalok\n\n" +
                        "Az alkalmazás üres táblázattal folytatja.\n" +
                        "Nincs helyi adat - minden adat az API-ból jön.";
                    
                    MessageBox.Show(
                        reszletesHiba,
                        "API nem elérhető",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }
                
                // Ha nincs asztal az adatbázisban, ez NEM hiba - csak üres lista
                if (adatokKezelo.asztalKapacitasok.Count == 0)
                {
                    UpdateStatus("ℹ️ Nincs asztal az adatbázisban - üres táblázat", Colors.Gray);
                }

                // 2. LÉPÉS: Időpontok lekérése az API-ból
                var idopontEredmeny = await adatokKezelo.IdopontokLekereseAPIbol();
                
                if (!idopontEredmeny.Sikeres)
                {
                    // Ha valódi hiba történt (nem csak üres lista)
                    string hibaUzenet = "Hiba az időpontok lekérésekor: " + adatokKezelo.UtolsoHiba;
                    UpdateStatus("⚠️ " + hibaUzenet, Colors.Orange);
                }
                else
                {
                    int idopontokSzama = adatokKezelo.adatok.Count;
                    int asztalokSzama = adatokKezelo.asztalKapacitasok.Count;
                    
                    if (asztalokSzama == 0 && idopontokSzama == 0)
                    {
                        UpdateStatus("ℹ️ Nincsenek adatok az adatbázisban - üres táblázat", Colors.Gray);
                    }
                    else if (idopontokSzama == 0)
                    {
                        UpdateStatus("✅ Asztalok betöltve (" + asztalokSzama + " asztal), nincs időpont az adatbázisban", Colors.LightGreen);
                    }
                    else
                    {
                        UpdateStatus("✅ Adatok betöltve az API-ból (" + asztalokSzama + " asztal, " + idopontokSzama + " időpont)", Colors.LightGreen);
                    }
                }

                // 3. LÉPÉS: Foglalások lekérése (mai napra)
                string maiDatum = DateTime.Now.ToString("yyyy-MM-dd");
                var foglalasEredmeny = await adatokKezelo.FoglalasokLekereseAPIbol(maiDatum);
                
                if (foglalasEredmeny.Sikeres)
                {
                    List<FoglalasDto> foglalasok = (List<FoglalasDto>)foglalasEredmeny.Eredmeny;
                    if (foglalasok != null && foglalasok.Count > 0)
                    {
                        adatokKezelo.FrissitElerhetosegekFoglalasokAlapjan(foglalasok);
                    }
                }
            }
            catch (Exception ex)
            {
                // Hiba esetén töröljük az összes adatot
                adatokKezelo.adatok.Clear();
                adatokKezelo.asztalKapacitasok.Clear();
                
                // Hiba esetén NEM töltünk be semmilyen adatot
                string hibaUzenet = "API hiba: " + ex.Message;
                UpdateStatus("❌ " + hibaUzenet, Colors.Red);
                
                // Üres táblázat
                dataGrid1.Columns.Clear();
                dataGrid1.ItemsSource = null;
                comboBoxAsztalTorlendo.Items.Clear();
                comboBoxIdopontTorlendo.Items.Clear();
                vanMentetlenValtozas = false;
                
                // Részletes hibaüzenet
                string reszletesHiba = "Hiba történt az API elérésekor!\n\n" +
                    "Hiba részletek:\n" + ex.Message + "\n\n";
                
                if (ex.InnerException != null)
                {
                    reszletesHiba += "Belső hiba: " + ex.InnerException.Message + "\n\n";
                }
                
                reszletesHiba += "Ellenőrizd:\n" +
                    "1. Fut-e a Backend? (npm run start vagy npm run dev)\n" +
                    "   URL: http://localhost:8000/api/asztalok\n" +
                    "2. Fut-e a MySQL? (XAMPP)\n" +
                    "3. Létre van-e hozva az 'asztalfoglalas' adatbázis?\n" +
                    "4. A backend fut-e a 8000-es porton?\n\n" +
                    "Teszteld a böngészőben:\n" +
                    "http://localhost:8000/api/asztalok\n\n" +
                    "Az alkalmazás üres táblázattal folytatja.\n" +
                    "Nincs helyi adat - minden adat az API-ból jön.";
                
                MessageBox.Show(
                    reszletesHiba,
                    "API hiba",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            // Grid és ComboBox-ok frissítése
            GridBeallitasa();
            GridFrissitese();
            ComboBoxokFrissitese();
            vanMentetlenValtozas = false;
        }

        /// <summary>
        /// Status label frissítése
        /// </summary>
        private void UpdateStatus(string text, Color color)
        {
            Dispatcher.Invoke(() =>
            {
                labelStatus.Content = text;
                labelStatus.Foreground = new SolidColorBrush(color);
            });
        }

        // ============================================
        // GRID BEÁLLÍTÁSA ÉS FRISSÍTÉSE
        // ============================================
        /// <summary>
        /// Beállítja a grid oszlopait (asztalok)
        /// </summary>
        private void GridBeallitasa()
        {
            // Töröljük a régi oszlopokat
            dataGrid1.Columns.Clear();
            
            // Asztal oszlopok hozzáadása
            int asztalokSzama = adatokKezelo.SzamolAsztalokSzama();
            for (int i = 0; i < asztalokSzama; i++)
            {
                // Kapacitás lekérése
                int kapacitas = 0;
                if (i < adatokKezelo.asztalKapacitasok.Count)
                {
                    kapacitas = adatokKezelo.asztalKapacitasok[i];
                }

                // Új oszlop létrehozása
                DataGridTextColumn oszlop = new DataGridTextColumn();
                oszlop.Header = "Asztal " + (i + 1) + "\n(" + kapacitas + " fő)";
                oszlop.Binding = new System.Windows.Data.Binding($"AsztalAllapotok[{i}]")
                {
                    Converter = new BoolToTextConverter()
                };
                oszlop.Width = new DataGridLength(100);
                oszlop.IsReadOnly = true;
                oszlop.ElementStyle = new Style(typeof(TextBlock))
                {
                    Setters =
                    {
                        new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Center),
                        new Setter(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center),
                        new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center),
                        new Setter(TextBlock.PaddingProperty, new Thickness(10))
                    }
                };
                dataGrid1.Columns.Add(oszlop);
            }
        }

        /// <summary>
        /// Feltölti a grid-et az adatokkal
        /// </summary>
        private void GridFrissitese()
        {
            // Töröljük a régi sorokat
            dataGrid1.ItemsSource = null;
            
            // Ha nincs időpont, üres táblát mutatunk
            if (adatokKezelo.adatok.Count == 0)
            {
                return;
            }
            
            // Grid adatforrás létrehozása
            List<GridRowData> gridAdatok = new List<GridRowData>();
            
            // Minden időponthoz hozzáadunk egy sort
            foreach (var idopont in adatokKezelo.adatok)
            {
                GridRowData sor = new GridRowData();
                sor.Idopont = idopont.ido;
                sor.AsztalAllapotok = new List<bool>(idopont.asztal);
                
                gridAdatok.Add(sor);
            }
            
            dataGrid1.ItemsSource = gridAdatok;
        }

        /// <summary>
        /// Frissíti a ComboBox-okat (asztal és időpont törléshez)
        /// </summary>
        private void ComboBoxokFrissitese()
        {
            // Asztal törlés ComboBox
            comboBoxAsztalTorlendo.Items.Clear();
            int asztalokSzama = adatokKezelo.SzamolAsztalokSzama();
            for (int i = 0; i < asztalokSzama; i++)
            {
                int kapacitas = 0;
                if (i < adatokKezelo.asztalKapacitasok.Count)
                {
                    kapacitas = adatokKezelo.asztalKapacitasok[i];
                }
                comboBoxAsztalTorlendo.Items.Add("Asztal " + (i + 1) + " (" + kapacitas + " fő)");
            }

            // Időpont törlés ComboBox
            comboBoxIdopontTorlendo.Items.Clear();
            foreach (var idopont in adatokKezelo.adatok)
            {
                comboBoxIdopontTorlendo.Items.Add(idopont.ido);
            }
        }

        // ============================================
        // CELLÁK KEZELÉSE
        // ============================================
        private void DataGrid1_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // TODO: Implementálás - cella kattintás kezelése
        }

        private void DataGrid1_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            if (e.Row.Item is GridRowData rowData)
            {
                e.Row.Header = rowData.Idopont;
                e.Row.Height = 35;
                
                // Cellák színének beállítása
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    for (int i = 0; i < dataGrid1.Columns.Count && i < rowData.AsztalAllapotok.Count; i++)
                    {
                        var column = dataGrid1.Columns[i];
                        var cellContent = column.GetCellContent(e.Row);
                        if (cellContent != null)
                        {
                            var cell = cellContent.Parent as DataGridCell;
                            if (cell != null)
                            {
                                bool elerheto = rowData.AsztalAllapotok[i];
                                Color cellColor = elerheto ? Color.FromRgb(40, 167, 69) : Color.FromRgb(220, 53, 69);
                                cell.Background = new SolidColorBrush(cellColor);
                                cell.Foreground = new SolidColorBrush(Colors.White);
                            }
                        }
                    }
                }), DispatcherPriority.Loaded);
            }
        }

        // ============================================
        // ASZTAL HOZZÁADÁSA
        // ============================================
        private async void BtnAsztalHozzaad_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implementálás
        }

        // ============================================
        // ASZTAL TÖRLÉSE
        // ============================================
        private async void BtnAsztalTorol_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implementálás
        }

        // ============================================
        // IDŐPONT HOZZÁADÁSA
        // ============================================
        private async void BtnIdopontHozzaad_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implementálás
        }

        // ============================================
        // IDŐPONT TÖRLÉSE
        // ============================================
        private async void BtnIdopontTorol_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implementálás
        }

        // ============================================
        // MENTÉS ÉS FRISSÍTÉS
        // ============================================
        private async void BtnMentes_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implementálás
        }

        private async void BtnFrissites_Click(object sender, RoutedEventArgs e)
        {
            if (vanMentetlenValtozas)
            {
                var megerosites = MessageBox.Show(
                    "Mentetlen változásaid vannak!\n\nBiztosan szeretnéd újratölteni az adatokat az API-ból?\nA változásaid elvesznek!",
                    "Figyelmeztetés",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (megerosites != MessageBoxResult.Yes)
                    return;
            }

            await AdatokBetolteseAPIbol();
            MessageBox.Show("Adatok frissítve!", "Frissítés", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ============================================
        // WINDOW BEZÁRÁSA
        // ============================================
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (vanMentetlenValtozas)
            {
                var eredmeny = MessageBox.Show(
                    "Mentetlen változásaid vannak!\n\nSzeretned menteni kilépés előtt?",
                    "Mentetlen változások",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Warning);

                if (eredmeny == MessageBoxResult.Yes)
                {
                    BtnMentes_Click(this, new RoutedEventArgs());
                }
                else if (eredmeny == MessageBoxResult.Cancel)
                {
                    e.Cancel = true;
                }
            }
            base.OnClosing(e);
        }
    }

    /// <summary>
    /// Grid sor adat osztály
    /// </summary>
    public class GridRowData
    {
        public string Idopont { get; set; }
        public List<bool> AsztalAllapotok { get; set; } = new List<bool>();
    }

    /// <summary>
    /// Converter: bool -> "Szabad"/"Foglalt"
    /// </summary>
    public class BoolToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool elerheto)
            {
                return elerheto ? "Szabad" : "Foglalt";
            }
            return "Szabad";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
