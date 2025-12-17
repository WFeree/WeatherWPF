using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WeatherApp
{
    public partial class MainWindow : Window
    {
        private const string ApiKey = "d51f9f5b97ae5d68019076f0c71a66a2";

        public ObservableCollection<ForecastDay> Forecast { get; set; } = new();

        public MainWindow()
        {
            InitializeComponent();
            ForecastItemsControl.ItemsSource = Forecast;
        }

        private string WeatherToEmoji(string w) => w?.ToLower() switch
        {
            "clear" => "☀️",
            "clouds" => "☁️",
            "rain" => "🌧️",
            "snow" => "❄️",
            _ => "🌈"
        };

        private async Task LoadWeatherAsync(string city)
        {
            using var http = new HttpClient();
            string url = $"https://api.openweathermap.org/data/2.5/forecast?q={city}&units=metric&appid={ApiKey}";

            var json = JObject.Parse(await http.GetStringAsync(url));
            var list = json["list"]!;

            var grouped = list
                .GroupBy(x => DateTime.Parse(x["dt_txt"]!.ToString()).Date)
                .Take(5)
                .ToList();

            // Aktuális
            var now = list[0];
            string condition = now["weather"]?[0]?["main"]?.ToString() ?? "N/A";
            double currentTemp = now["main"]?["temp"]?.Value<double>() ?? 0;

            WeatherConditionTextBlock.Text = $"{condition} {WeatherToEmoji(condition)}";
            CurrentTempTextBlock.Text = $"Hőmérséklet: {currentTemp:0}°C";
            HumidityTextBlock.Text = $"Páratartalom: {now["main"]?["humidity"] ?? "N/A"}%";
            WindTextBlock.Text = $"Szél: {now["wind"]?["speed"] ?? "N/A"} m/s";

            Forecast.Clear();
            List<double> trend = new();

            foreach (var day in grouped)
            {
                var temps = day.Select(x => x["main"]!["temp"]!.Value<double>()).ToList();
                double min = temps.Min();
                double max = temps.Max();
                double avg = temps.Average();

                trend.Add(avg);

                Forecast.Add(new ForecastDay
                {
                    Date = day.Key.ToString("MM.dd"),
                    MinTemp = $"{min:0}°C",
                    MaxTemp = $"{max:0}°C",
                    Condition = day.First()["weather"]?[0]?["main"]?.ToString() ?? "N/A",
                    Emoji = WeatherToEmoji(day.First()["weather"]?[0]?["main"]?.ToString())
                });


                if (day == grouped.First())
                    WinterTireTextBlock.Visibility = avg < 7 ? Visibility.Visible : Visibility.Collapsed;
            }

            DrawTrend(trend);
        }

        private void DrawTrend(List<double> temps)
        {
            TrendCanvas.Children.Clear();

            double w = TrendCanvas.ActualWidth == 0 ? 300 : TrendCanvas.ActualWidth;
            double h = TrendCanvas.Height;
            double min = temps.Min();
            double max = temps.Max();

            Polyline line = new()
            {
                Stroke = Brushes.DeepSkyBlue,
                StrokeThickness = 3
            };

            for (int i = 0; i < temps.Count; i++)
            {
                double x = i * (w / (temps.Count - 1));
                double y = h - ((temps[i] - min) / (max - min + 0.1)) * h;
                line.Points.Add(new Point(x, y));
            }

            TrendCanvas.Children.Add(line);
        }

        private async void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(CityTextBox.Text))
                await LoadWeatherAsync(CityTextBox.Text);
        }

        private void CityTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (CityTextBox.Text == "Település")
                CityTextBox.Text = "";
        }
    }
}
