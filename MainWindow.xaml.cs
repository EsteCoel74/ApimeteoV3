using ApimeteoV2.Models;
using ApimeteoV2.Views;
using Newtonsoft.Json;
using System.Net.Http;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Globalization;

namespace ApimeteoV2
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private DispatcherTimer horloge;
        private string villeActuelle = "Paris";
        private MeteoPage? meteoPage;
        private SettingsPage? settingsPage;
        private Root? currentWeatherData;
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            FloatParseHandling = FloatParseHandling.Double
        };

        public MainWindow()
        {
            InitializeComponent();

            // Initialiser les pages (ne pas les afficher encore)
            meteoPage = new MeteoPage();
            settingsPage = new SettingsPage();

            // S'abonner à l'événement de changement de ville
            if (settingsPage != null)
            {
                settingsPage.VilleChangee += async (ville) =>
                {
                    await ChargerMeteoAsync(ville);
                    // Afficher les données dans la page méteo
                    if (currentWeatherData != null && meteoPage != null)
                    {
                        await meteoPage.AfficherMeteoAsync(currentWeatherData);
                    }
                };
            }

            // Initialiser l'horloge pour afficher la date et l'heure
            InitialiserHorloge();

            // Ne pas afficher de page par défaut - le contenu sera vide
            ContentPresenter.Content = null;

            // Charger la dernière ville sauvegardée en arrière-plan
            if (settingsPage != null)
            {
                villeActuelle = settingsPage.ChargerDerniereVille();
            }

            // Charger la météo initiale avec la ville sauvegardée (en arrière-plan, sans afficher la page)
            _ = ChargerMeteoAsync(villeActuelle);
        }

        /// <summary>
        /// Initialiser l'horloge pour afficher la date et l'heure en temps réel
        /// </summary>
        private void InitialiserHorloge()
        {
            horloge = new DispatcherTimer();
            horloge.Interval = TimeSpan.FromSeconds(1);
            horloge.Tick += (s, e) =>
            {
                DateTime maintenant = DateTime.Now;
                DateHeureText.Text = maintenant.ToString("dddd d MMMM yyyy - HH:mm:ss", CultureInfo.GetCultureInfo("fr-FR"));
            };
            horloge.Start();

            // Afficher immédiatement la date et l'heure
            DateTime maintenant = DateTime.Now;
            DateHeureText.Text = maintenant.ToString("dddd d MMMM yyyy - HH:mm:ss", CultureInfo.GetCultureInfo("fr-FR"));
        }

        /// <summary>
        /// Charger la météo d'une ville via l'API
        /// </summary>
        private async Task ChargerMeteoAsync(string ville)
        {
            try
            {
                villeActuelle = ville;

                using HttpClient client = new HttpClient();
                string url = $"https://www.prevision-meteo.ch/services/json/{Uri.EscapeDataString(ville)}";
                using HttpResponseMessage response = await client.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();

                    if (string.IsNullOrWhiteSpace(content))
                    {
                        AfficherErreur("Réponse vide de l'API météo.");
                        return;
                    }

                    Root? weatherData = JsonConvert.DeserializeObject<Root>(content, JsonSettings);

                    if (weatherData == null || weatherData.current_condition == null || weatherData.fcst_day_0 == null)
                    {
                        AfficherErreur("Données météo invalides ou ville non trouvée.");
                        return;
                    }

                    // Stocker les données actuelles
                    currentWeatherData = weatherData;

                    // Afficher les données dans la page méteo si elle est affichée
                    if (meteoPage != null)
                    {
                        await meteoPage.AfficherMeteoAsync(weatherData);
                    }
                }
                else
                {
                    AfficherErreur($"Erreur réseau : {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                AfficherErreur($"Erreur : {ex.Message}");
            }
        }

        /// <summary>
        /// Afficher un message d'erreur
        /// </summary>
        private void AfficherErreur(string message)
        {
            MessageBox.Show(message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        /// <summary>
        /// Afficher la page Météo
        /// </summary>
        private void AfficherMeteo()
        {
            ContentPresenter.Content = meteoPage;
            MeteoButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#764ba2"));
            SettingsButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#667eea"));
        }

        /// <summary>
        /// Afficher la page Paramètres
        /// </summary>
        private void AfficherSettings()
        {
            ContentPresenter.Content = settingsPage;
            SettingsButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#764ba2"));
            MeteoButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#667eea"));
        }

        /// <summary>
        /// Clic sur le bouton Météo
        /// </summary>
        private void MeteoButton_Click(object sender, RoutedEventArgs e)
        {
            AfficherMeteo();
        }

        /// <summary>
        /// Clic sur le bouton Paramètres
        /// </summary>
        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            AfficherSettings();
        }
    }
}
