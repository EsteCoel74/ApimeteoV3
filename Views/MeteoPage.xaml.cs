using ApimeteoV2.Models;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ApimeteoV2.Views
{
    /// <summary>
    /// Logique d'interaction pour MeteoPage.xaml
    /// </summary>
    public partial class MeteoPage : UserControl
    {
        private string villeActuelle = "Paris";
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            FloatParseHandling = FloatParseHandling.Double
        };

        public MeteoPage()
        {
            InitializeComponent();
            // Charger la météo au démarrage
            _ = ChargerMeteoAsync(villeActuelle);
        }

        /// <summary>
        /// Méthode pour charger la météo d'une ville (async Task)
        /// </summary>
        public async Task ChargerMeteoAsync(string ville)
        {
            await ChargerMeteo(ville);
        }

        /// <summary>
        /// Méthode interne pour charger la météo d'une ville
        /// </summary>
        private async Task ChargerMeteo(string ville)
        {
            try
            {
                villeActuelle = ville;
                VilleText.Text = ville;

                // Appel à l'API météo
                using HttpClient client = new HttpClient();
                string url = $"https://www.prevision-meteo.ch/services/json/{Uri.EscapeDataString(ville)}";
                using HttpResponseMessage response = await client.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    // Désérialiser la réponse JSON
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

                    // Afficher la météo actuelle
                    AfficherMeteoActuelle(weatherData);

                    // Afficher les prévisions des 4 prochains jours
                    AfficherPrevisions(weatherData);

                    // Cacher le message d'erreur si visible
                    ErrorBorder.Visibility = Visibility.Collapsed;
                }
                else
                {
                    AfficherErreur($"Erreur réseau : {response.StatusCode}. Vérifiez le nom de la ville.");
                }
            }
            catch (JsonException jex)
            {
                AfficherErreur($"Erreur de désérialisation : {jex.Message}");
            }
            catch (HttpRequestException hex)
            {
                AfficherErreur($"Erreur réseau : {hex.Message}");
            }
            catch (Exception ex)
            {
                AfficherErreur($"Erreur : {ex.Message}");
            }
        }

        /// <summary>
        /// Afficher les données météo actuelles
        /// </summary>
        private void AfficherMeteoActuelle(Root weatherData)
        {
            if (weatherData?.current_condition == null || weatherData?.fcst_day_0 == null)
                return;

            var current = weatherData.current_condition;
            var today = weatherData.fcst_day_0;

            DateActuelleText.Text = $"{villeActuelle} - Aujourd'hui - {current.date}";
            TemperatureText.Text = $"{current.tmp}°C";
            ConditionText.Text = current.condition ?? "Indisponible";
            TempMinText.Text = $"{today.tmin}°C";
            TempMaxText.Text = $"{today.tmax}°C";
            HumiditeText.Text = $"{current.humidity}%";

            // Charger l'icône de la météo actuelle
            if (!string.IsNullOrEmpty(current.icon))
            {
                try
                {
                    var bitmapImage = new System.Windows.Media.Imaging.BitmapImage();
                    bitmapImage.BeginInit();
                    bitmapImage.UriSource = new Uri(current.icon, UriKind.Absolute);
                    bitmapImage.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bitmapImage.EndInit();
                    IconImageActuel.Source = bitmapImage;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement de l'icône : {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Afficher les prévisions des 4 prochains jours
        /// </summary>
        private void AfficherPrevisions(Root weatherData)
        {
            if (weatherData == null)
                return;

            // Effacer les anciennes prévisions
            PrevisionsPanel.Children.Clear();

            // Ajouter les 4 prochains jours (sans le jour actuel)
            if (weatherData.fcst_day_1 != null)
                AjouterJourPrevision(weatherData.fcst_day_1);
            if (weatherData.fcst_day_2 != null)
                AjouterJourPrevision(weatherData.fcst_day_2);
            if (weatherData.fcst_day_3 != null)
                AjouterJourPrevision(weatherData.fcst_day_3);
            if (weatherData.fcst_day_4 != null)
                AjouterJourPrevision(weatherData.fcst_day_4);
        }

        /// <summary>
        /// Ajouter une carte de prévision pour un jour
        /// </summary>
        private void AjouterJourPrevision(dynamic jour)
        {
            try
            {
                if (jour == null)
                    return;

                // Créer une bordure pour chaque jour avec effet de carte moderne
                Border jourBorder = new Border
                {
                    Background = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromArgb(80, 255, 255, 255)), // Blanc semi-transparent
                    Margin = new Thickness(8, 0, 8, 0),
                    Padding = new Thickness(20, 15, 20, 15),
                    CornerRadius = new CornerRadius(15),
                    Width = 180,
                    Effect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        Color = System.Windows.Media.Colors.Black,
                        BlurRadius = 15,
                        ShadowDepth = 3,
                        Opacity = 0.3
                    }
                };

                // Effet hover (changement de couleur au survol)
                jourBorder.MouseEnter += (s, e) =>
                {
                    jourBorder.Background = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromArgb(100, 255, 255, 255));
                };
                jourBorder.MouseLeave += (s, e) =>
                {
                    jourBorder.Background = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromArgb(80, 255, 255, 255));
                };

                // Créer un StackPanel vertical pour les infos
                StackPanel jourPanel = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                // Nom du jour
                TextBlock jourText = new TextBlock
                {
                    Text = jour.day_short ?? "N/A",
                    Foreground = System.Windows.Media.Brushes.White,
                    FontSize = 20,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                // Date du jour
                TextBlock dateText = new TextBlock
                {
                    Text = jour.date ?? "N/A",
                    Foreground = System.Windows.Media.Brushes.White,
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 10),
                    Opacity = 0.8
                };

                // Image de la météo
                Image iconImage = new Image
                {
                    Width = 80,
                    Height = 80,
                    Margin = new Thickness(0, 0, 0, 10),
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                // Charger l'icône depuis l'URL
                if (!string.IsNullOrEmpty(jour.icon))
                {
                    try
                    {
                        var bitmapImage = new System.Windows.Media.Imaging.BitmapImage();
                        bitmapImage.BeginInit();
                        bitmapImage.UriSource = new Uri(jour.icon, UriKind.Absolute);
                        bitmapImage.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                        bitmapImage.EndInit();
                        iconImage.Source = bitmapImage;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Erreur lors du chargement de l'icône : {ex.Message}");
                    }
                }

                // Séparateur décoratif
                Border separateur = new Border
                {
                    Height = 2,
                    Background = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromArgb(100, 255, 255, 255)),
                    CornerRadius = new CornerRadius(1),
                    Margin = new Thickness(10, 0, 10, 10)
                };

                // Condition météo avec icône emoji
                TextBlock conditionText = new TextBlock
                {
                    Text = GetWeatherIcon(jour.condition_key) + " " + (jour.condition ?? "Indisponible"),
                    Foreground = System.Windows.Media.Brushes.White,
                    FontSize = 14,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 12),
                    FontWeight = FontWeights.SemiBold
                };

                // Températures avec style moderne
                Border tempBorder = new Border
                {
                    Background = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromArgb(60, 255, 255, 255)),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(12, 8, 12, 8)
                };

                StackPanel tempStack = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                TextBlock tempMinIcon = new TextBlock
                {
                    Text = "❄️",
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 5, 0)
                };

                TextBlock tempMinText = new TextBlock
                {
                    Text = $"{jour.tmin}°",
                    Foreground = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(135, 206, 250)), // Bleu clair
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 8, 0)
                };

                TextBlock separator = new TextBlock
                {
                    Text = "/",
                    Foreground = System.Windows.Media.Brushes.White,
                    FontSize = 16,
                    Margin = new Thickness(0, 0, 8, 0)
                };

                TextBlock tempMaxIcon = new TextBlock
                {
                    Text = "☀️",
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 5, 0)
                };

                TextBlock tempMaxText = new TextBlock
                {
                    Text = $"{jour.tmax}°",
                    Foreground = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(255, 165, 0)), // Orange
                    FontSize = 16,
                    FontWeight = FontWeights.Bold
                };

                tempStack.Children.Add(tempMinIcon);
                tempStack.Children.Add(tempMinText);
                tempStack.Children.Add(separator);
                tempStack.Children.Add(tempMaxIcon);
                tempStack.Children.Add(tempMaxText);
                tempBorder.Child = tempStack;

                // Ajouter les éléments au panel
                jourPanel.Children.Add(jourText);
                jourPanel.Children.Add(dateText);
                jourPanel.Children.Add(iconImage);
                jourPanel.Children.Add(separateur);
                jourPanel.Children.Add(conditionText);
                jourPanel.Children.Add(tempBorder);

                jourBorder.Child = jourPanel;
                PrevisionsPanel.Children.Add(jourBorder);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors de l'ajout de la prévision : {ex.Message}");
            }
        }

        /// <summary>
        /// Obtenir une icône emoji selon la condition météo
        /// </summary>
        private string GetWeatherIcon(string conditionKey)
        {
            if (string.IsNullOrEmpty(conditionKey)) return "🌡️";

            switch (conditionKey.ToLower())
            {
                case "clear":
                case "sunny":
                    return "☀️";
                case "partly_cloudy":
                case "mostly_sunny":
                    return "⛅";
                case "cloudy":
                case "overcast":
                    return "☁️";
                case "rain":
                case "light_rain":
                case "showers":
                    return "🌧️";
                case "heavy_rain":
                case "storm":
                    return "⛈️";
                case "snow":
                case "light_snow":
                    return "🌨️";
                case "heavy_snow":
                    return "❄️";
                case "fog":
                case "mist":
                    return "🌫️";
                case "thunderstorm":
                    return "⚡";
                case "windy":
                    return "💨";
                default:
                    return "🌡️";
            }
        }

        /// <summary>
        /// Afficher un message d'erreur
        /// </summary>
        private void AfficherErreur(string message)
        {
            if (ErrorText != null && ErrorBorder != null)
            {
                ErrorText.Text = message;
                ErrorBorder.Visibility = Visibility.Visible;
            }
        }

        /// <summary>
        /// Méthode publique pour afficher les données météo directement (depuis MainWindow)
        /// </summary>
        public async Task AfficherMeteoAsync(Root weatherData)
        {
            await Dispatcher.InvokeAsync(() =>
            {
                if (weatherData?.current_condition != null && weatherData?.fcst_day_0 != null)
                {
                    villeActuelle = weatherData.city_info?.name ?? "Ville inconnue";
                    VilleText.Text = villeActuelle;

                    // Afficher la météo actuelle
                    AfficherMeteoActuelle(weatherData);

                    // Afficher les prévisions
                    AfficherPrevisions(weatherData);

                    // Cacher le message d'erreur
                    if (ErrorBorder != null)
                        ErrorBorder.Visibility = Visibility.Collapsed;
                }
            });
        }
    }
}
