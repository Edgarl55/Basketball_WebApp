using Basketball_WebApp.Data;
using Basketball_WebApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text.Json;

namespace Basketball_WebApp.Controllers
{
    public class ImportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ImportController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Import
        public IActionResult Index()
        {
            ViewBag.ContinentCount = _context.Continents.Count();
            ViewBag.CountryCount = _context.Countries.Count();
            ViewBag.LeagueCount = _context.Leagues.Count();
            ViewBag.TeamCount = _context.Teams.Count();
            ViewBag.SeasonCount = _context.Seasons.Count();
            ViewBag.StandingCount = _context.TeamStandings.Count();

            return View();
        }

        // POST: Import/ImportContinentsAndCountries
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportContinentsAndCountries()
        {
            try
            {
                using var client = new HttpClient();
                string url = "https://restcountries.com/v3.1/all?fields=name,cca2,cca3,region,flags";

                var response = await client.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = "Could not fetch data from REST Countries API.";
                    return RedirectToAction(nameof(Index));
                }

                var json = await response.Content.ReadAsStringAsync();
                using var document = JsonDocument.Parse(json);

                var continentsToAdd = new List<Continent>();
                var countriesToAdd = new List<Country>();

                // Step 1: Collect unique continents
                var regions = new HashSet<string>();
                foreach (var element in document.RootElement.EnumerateArray())
                {
                    if (element.TryGetProperty("region", out var regionProp))
                    {
                        var region = regionProp.GetString();
                        if (!string.IsNullOrEmpty(region))
                        {
                            regions.Add(region);
                        }
                    }
                }

                // Add continents
                foreach (var region in regions)
                {
                    if (!_context.Continents.Any(c => c.Name == region))
                    {
                        var code = region switch
                        {
                            "Africa" => "AF",
                            "Americas" => "AM",
                            "Asia" => "AS",
                            "Europe" => "EU",
                            "Oceania" => "OC",
                            "Antarctic" => "AN",
                            _ => "UN"
                        };

                        continentsToAdd.Add(new Continent
                        {
                            Name = region,
                            Code = code
                        });
                    }
                }

                if (continentsToAdd.Any())
                {
                    _context.Continents.AddRange(continentsToAdd);
                    await _context.SaveChangesAsync();
                }

                // Step 2: Load continents into memory
                var continents = await _context.Continents.ToListAsync();

                // Step 3: Add countries
                foreach (var element in document.RootElement.EnumerateArray())
                {
                    if (!element.TryGetProperty("name", out var nameProp) ||
                        !nameProp.TryGetProperty("common", out var commonProp))
                        continue;

                    var name = commonProp.GetString();
                    if (string.IsNullOrEmpty(name)) continue;

                    if (_context.Countries.Any(c => c.Name == name))
                        continue;

                    var cca3 = element.TryGetProperty("cca3", out var cca3Prop) ? cca3Prop.GetString() : null;
                    var cca2 = element.TryGetProperty("cca2", out var cca2Prop) ? cca2Prop.GetString() : null;
                    var region = element.TryGetProperty("region", out var regionProp) ? regionProp.GetString() : null;

                    string flagUrl = null;
                    if (element.TryGetProperty("flags", out var flagsProp) &&
                        flagsProp.TryGetProperty("png", out var pngProp))
                    {
                        flagUrl = pngProp.GetString();
                    }

                    var continent = continents.FirstOrDefault(c => c.Name == region);
                    if (continent == null) continue;

                    countriesToAdd.Add(new Country
                    {
                        Name = name,
                        Code = cca3,
                        Alpha2Code = cca2,
                        FlagUrl = flagUrl,
                        ContinentId = continent.ContinentId
                    });
                }

                if (countriesToAdd.Any())
                {
                    _context.Countries.AddRange(countriesToAdd);
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = $"Successfully imported {continentsToAdd.Count} continents and {countriesToAdd.Count} countries!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Import/ClearAll
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearAllData()
        {
            try
            {
                _context.TeamStandings.RemoveRange(_context.TeamStandings);
                _context.Seasons.RemoveRange(_context.Seasons);
                _context.Teams.RemoveRange(_context.Teams);
                _context.Leagues.RemoveRange(_context.Leagues);
                _context.Countries.RemoveRange(_context.Countries);
                _context.Continents.RemoveRange(_context.Continents);

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "All data cleared successfully";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error clearing data: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}