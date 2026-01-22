using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace Basketball_WebApp.Services
{
    public class RestCountriesApiService
    {
        private readonly HttpClient _httpClient;
        private const string API_URL = "https://restcountries.com/v3.1/all?fields=name,cca2,cca3,region,flags";

        public RestCountriesApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<CountryApiResponse>> GetAllCountriesAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync(API_URL);
                response.EnsureSuccessStatusCode();

                var content = await response.Content.ReadAsStringAsync();
                var countries = JsonSerializer.Deserialize<List<CountryApiResponse>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                return countries ?? new List<CountryApiResponse>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                return new List<CountryApiResponse>();
            }
        }

        public List<ContinentInfo> GetContinents(List<CountryApiResponse> countries)
        {
            var continents = countries
                .Where(c => !string.IsNullOrEmpty(c.Region))
                .Select(c => c.Region)
                .Distinct()
                .OrderBy(r => r)
                .Select(region => new ContinentInfo
                {
                    Name = region,
                    Code = GetContinentCode(region)
                })
                .ToList();

            return continents;
        }

        private string GetContinentCode(string region)
        {
            return region switch
            {
                "Africa" => "AF",
                "Americas" => "AM",
                "Asia" => "AS",
                "Europe" => "EU",
                "Oceania" => "OC",
                "Antarctic" => "AN",
                _ => "UN"
            };
        }
    }

    public class CountryApiResponse
    {
        [JsonPropertyName("name")]
        public NameInfo? Name { get; set; }

        [JsonPropertyName("cca2")]
        public string? Cca2 { get; set; }

        [JsonPropertyName("cca3")]
        public string? Cca3 { get; set; }

        [JsonPropertyName("region")]
        public string? Region { get; set; }

        [JsonPropertyName("flags")]
        public FlagsInfo? Flags { get; set; }
    }

    public class NameInfo
    {
        [JsonPropertyName("common")]
        public string? Common { get; set; }

        [JsonPropertyName("official")]
        public string? Official { get; set; }
    }

    public class FlagsInfo
    {
        [JsonPropertyName("png")]
        public string? Png { get; set; }

        [JsonPropertyName("svg")]
        public string? Svg { get; set; }
    }

    public class ContinentInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
}