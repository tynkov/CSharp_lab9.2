using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace WeatherApp
{
    public partial class MainWindow : Window
    {
        private const string ApiKey = "eee93df78b698b5d406fa38e06904b84";
        private HttpClient client = new HttpClient();

        public MainWindow()
        {
            InitializeComponent();
            LoadCities();
        }

        private void LoadCities()
        {
            try
            {
                CityList.Items.Clear();

                var lines = File.ReadAllLines("city.txt");

                foreach (var rawLine in lines)
                {
                    if (string.IsNullOrWhiteSpace(rawLine))
                        continue;

                    string line = rawLine.Trim('\uFEFF', ' ', '\t');

                    string name;
                    string coordPart;

                    var tabSplit = line.Split('\t');
                    if (tabSplit.Length == 2)
                    {
                        name = tabSplit[0].Trim();
                        coordPart = tabSplit[1].Trim();
                    }
                    else
                    {
                        int idx = line.LastIndexOf(' ');
                        if (idx < 0) continue;

                        name = line.Substring(0, idx).Trim();
                        coordPart = line.Substring(idx).Trim();
                    }

                    //координаты
                    var latLon = coordPart.Split(',');
                    if (latLon.Length != 2)
                        continue;

                    if (!double.TryParse(latLon[0].Trim(),
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out double lat))
                        continue;

                    if (!double.TryParse(latLon[1].Trim(),
                        System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out double lon))
                        continue;

                    CityList.Items.Add(new CityItem
                    {
                        Name = name,
                        Lat = lat,
                        Lon = lon
                    });
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка чтения: " + ex.Message);
            }
        }



        private class CityItem
        {
            public string Name { get; set; }
            public double Lat { get; set; }
            public double Lon { get; set; }

            public override string ToString() => Name;
        }

        private async void LoadWeather_Click(object sender, RoutedEventArgs e)
        {
            if (CityList.SelectedItem is not CityItem city)
            {
                MessageBox.Show("Выберите город");
                return;
            }

            WeatherInfo.Text = "Загрузка...";

            try
            {
                var weather = await GetWeatherAsync(city.Lat, city.Lon);

                WeatherInfo.Text =
                    $"Страна: {weather.Country}\n" +
                    $"Местность: {weather.Name}\n" +
                    $"Температура: {weather.Temp} °C\n" +
                    $"Описание: {weather.Description}";
            }
            catch (Exception ex)
            {
                WeatherInfo.Text = "Ошибка загрузки: " + ex.Message;
            }
        }

        private async Task<Weather> GetWeatherAsync(double lat, double lon)
        {
            string url =
                $"https://api.openweathermap.org/data/2.5/weather?lat={lat}&lon={lon}&appid={ApiKey}&units=metric";

            string json = await client.GetStringAsync(url);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string country = root.GetProperty("sys").GetProperty("country").GetString();
            string name = root.GetProperty("name").GetString();
            double temp = root.GetProperty("main").GetProperty("temp").GetDouble();
            string desc = root.GetProperty("weather")[0].GetProperty("description").GetString();

            return new Weather
            {
                Country = country,
                Name = name,
                Temp = temp,
                Description = desc
            };
        }
    }
}
