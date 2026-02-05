using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Newtonsoft.Json;
using ApimeteoV2.Properties;

namespace ApimeteoV2.Views
{
    /// <summary>
    /// Logique d'interaction pour SettingsPage.xaml
    /// </summary>
    public partial class SettingsPage : UserControl
    {
        // Événement déclenché quand la ville change
        public event Action<string> VilleChangee;
        
        // Clé pour les paramètres
        private const string VilleSauvegardeeKey = "DerniereVille";

        public SettingsPage()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Charger la dernière ville sauvegardée
        /// </summary>
        public string ChargerDerniereVille()
        {
            try
            {
                string ville = Properties.Settings.Default.LastCity ?? "Paris";
                VilleTextBox.Text = ville;
                return ville;
            }
            catch
            {
                return "Paris";
            }
        }

        /// <summary>
        /// Sauvegarder la ville sélectionnée
        /// </summary>
        private void SauvegarderVille(string ville)
        {
            try
            {
                Properties.Settings.Default.LastCity = ville;
                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur lors de la sauvegarde de la ville : {ex.Message}");
            }
        }

        private void ChangerVilleButton_Click(object sender, RoutedEventArgs e)
        {
            _ = ActualiserVilleAsync();
        }

        /// <summary>
        /// Gestion du clic sur un bouton de ville rapide
        /// </summary>
        private void VilleRapide_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Content != null)
            {
                VilleTextBox.Text = btn.Content.ToString();
                _ = ActualiserVilleAsync();
            }
        }

        /// <summary>
        /// Vérifier si une ville existe en appellant l'API météo
        /// </summary>
        private async Task<bool> VerifierVilleAsync(string ville)
        {
            try
            {
                using HttpClient client = new HttpClient();
                string url = $"https://www.prevision-meteo.ch/services/json/{ville}";
                using HttpResponseMessage response = await client.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();

                    if (string.IsNullOrWhiteSpace(content))
                        return false;

                    // Essayer de désérialiser les données pour vérifier la validité
                    dynamic weatherData = JsonConvert.DeserializeObject(content);

                    // Vérifier que les données contiennent les informations essentielles
                    if (weatherData?.current_condition != null && weatherData?.fcst_day_0 != null)
                        return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Méthode commune pour actualiser la ville (async)
        /// </summary>
        private async Task ActualiserVilleAsync()
        {
            string nouvelleVille = VilleTextBox?.Text?.Trim();

            // Vérifier que le champ n'est pas vide
            if (string.IsNullOrWhiteSpace(nouvelleVille))
            {
                AfficherMessageErreur("Veuillez entrer un nom de ville.");
                return;
            }

            // Vérifier que la ville existe via l'API
            bool villeExiste = await VerifierVilleAsync(nouvelleVille);

            if (!villeExiste)
            {
                AfficherMessageErreur($"❌ Ville non trouvée : '{nouvelleVille}' n'existe pas ou n'est pas disponible.");
                return;
            }

            // Sauvegarder la ville
            SauvegarderVille(nouvelleVille);

            // Déclencher l'événement pour informer le MainWindow
            VilleChangee?.Invoke(nouvelleVille);

            // Afficher un message de confirmation avec animation
            AfficherMessageConfirmation($"Météo actualisée pour {nouvelleVille} !");
        }

        /// <summary>
        /// Afficher un message d'erreur
        /// </summary>
        private void AfficherMessageErreur(string message)
        {
            if (MessageBorder != null && MessageText != null)
            {
                MessageBorder.Background = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromArgb(255, 244, 67, 54)); // Rouge pour erreur

                MessageText.Text = message;
                MessageBorder.Visibility = Visibility.Visible;

                // Animation de fade in
                var fadeIn = new DoubleAnimation
                {
                    From = 0,
                    To = 1,
                    Duration = TimeSpan.FromMilliseconds(300)
                };
                MessageBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn);

                // Cacher le message après 4 secondes avec fade out
                var timer = new DispatcherTimer();
                timer.Interval = TimeSpan.FromSeconds(4);
                timer.Tick += (s, args) =>
                {
                    var fadeOut = new DoubleAnimation
                    {
                        From = 1,
                        To = 0,
                        Duration = TimeSpan.FromMilliseconds(300)
                    };
                    fadeOut.Completed += (ss, ee) =>
                    {
                        MessageBorder.Visibility = Visibility.Collapsed;
                    };
                    MessageBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut);
                    timer.Stop();
                };
                timer.Start();
            }
        }

        /// <summary>
        /// Afficher un message de confirmation
        /// </summary>
        private void AfficherMessageConfirmation(string message)
        {
            if (MessageBorder != null && MessageText != null)
            {
                MessageBorder.Background = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromArgb(255, 76, 175, 80)); // Vert pour succès

                MessageText.Text = message;
                MessageBorder.Visibility = Visibility.Visible;

                // Animation de fade in
                var fadeIn = new DoubleAnimation
                {
                    From = 0,
                    To = 1,
                    Duration = TimeSpan.FromMilliseconds(300)
                };
                MessageBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn);

                // Cacher le message après 3 secondes avec fade out
                var timer = new DispatcherTimer();
                timer.Interval = TimeSpan.FromSeconds(3);
                timer.Tick += (s, args) =>
                {
                    var fadeOut = new DoubleAnimation
                    {
                        From = 1,
                        To = 0,
                        Duration = TimeSpan.FromMilliseconds(300)
                    };
                    fadeOut.Completed += (ss, ee) =>
                    {
                        MessageBorder.Visibility = Visibility.Collapsed;
                    };
                    MessageBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut);
                    timer.Stop();
                };
                timer.Start();
            }
        }

        /// <summary>
        /// Définir la ville par défaut dans le TextBox
        /// </summary>
        public void DefinirVille(string ville)
        {
            if (VilleTextBox != null)
            {
                VilleTextBox.Text = ville;
            }
        }
    }
}
