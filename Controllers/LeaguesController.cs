using Basketball_WebApp.Data;
using Basketball_WebApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basketball_WebApp.Controllers
{
    public class LeaguesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LeaguesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // PUBLIC USER SECTION (Read Only)
        // ==========================================

        // GET: Leagues
        public async Task<IActionResult> Index()
        {
            var continents = await _context.Continents
                .Include(c => c.Countries)
                .ThenInclude(c => c.Leagues)
                .Where(c => c.Countries.Any(cnt => cnt.Leagues.Any()))
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(continents);
        }

        // GET: Leagues/Details/5 (Updated for Dynamic Standings)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var league = await _context.Leagues
                .Include(l => l.Country)
                .Include(l => l.Teams) // Load teams to show count or list if needed
                .FirstOrDefaultAsync(m => m.LeagueId == id);

            if (league == null) return NotFound();

            // 1. Get all seasons that have stats for this specific league
            var availableSeasons = await _context.TeamStandings
                .Where(ts => ts.Team.LeagueId == id)
                .Select(ts => ts.Season)
                .Distinct()
                .OrderByDescending(s => s.StartYear)
                .ToListAsync();

            // 2. Determine Default Season (Newest)
            var defaultSeason = availableSeasons.FirstOrDefault();
            ViewBag.CurrentSeasonId = defaultSeason?.SeasonId ?? 0;

            // 3. Populate Dropdown
            ViewBag.Seasons = new SelectList(availableSeasons, "SeasonId", "Name");

            // 4. Load Initial Standings (for the default season)
            if (defaultSeason != null)
            {
                ViewBag.InitialStandings = await _context.TeamStandings
                    .Include(ts => ts.Team)
                    .Where(ts => ts.Team.LeagueId == id && ts.SeasonId == defaultSeason.SeasonId)
                    .OrderByDescending(ts => ts.Points)
                    .ThenByDescending(ts => (ts.GoalsFor - ts.GoalsAgainst)) // Tie-breaker
                    .ToListAsync();
            }

            return View(league);
        }

        // AJAX ENDPOINT: Called by JavaScript in Details.cshtml
        public async Task<IActionResult> GetStandings(int leagueId, int seasonId)
        {
            var standings = await _context.TeamStandings
                .Include(ts => ts.Team)
                .Where(ts => ts.Team.LeagueId == leagueId && ts.SeasonId == seasonId)
                .OrderByDescending(ts => ts.Points)
                .ThenByDescending(ts => (ts.GoalsFor - ts.GoalsAgainst))
                .ToListAsync();

            // Returns just the Table HTML (Partial View)
            return PartialView("_StandingsTable", standings);
        }

        // ==========================================
        // ADMIN SECTION (Manage)
        // ==========================================

        public async Task<IActionResult> Manage(string searchString)
        {
            var leagues = _context.Leagues
                .Include(l => l.Country)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                leagues = leagues.Where(l => l.Name.Contains(searchString) || l.Abbreviation.Contains(searchString));
            }

            return View(await leagues.OrderBy(l => l.Name).ToListAsync());
        }

        public IActionResult Create()
        {
            ViewBag.Countries = new SelectList(_context.Countries.OrderBy(c => c.Name), "CountryId", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Abbreviation,CountryId,LogoUrl")] League league)
        {
            ModelState.Remove("Country");
            ModelState.Remove("Teams");

            if (ModelState.IsValid)
            {
                _context.Add(league);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Manage));
            }
            ViewBag.Countries = new SelectList(_context.Countries, "CountryId", "Name", league.CountryId);
            return View(league);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var league = await _context.Leagues.FindAsync(id);
            if (league == null) return NotFound();
            ViewBag.Countries = new SelectList(_context.Countries, "CountryId", "Name", league.CountryId);
            return View(league);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("LeagueId,Name,Abbreviation,CountryId,LogoUrl")] League league)
        {
            if (id != league.LeagueId) return NotFound();
            ModelState.Remove("Country");
            ModelState.Remove("Teams");

            if (ModelState.IsValid)
            {
                try { _context.Update(league); await _context.SaveChangesAsync(); }
                catch (DbUpdateConcurrencyException) { if (!LeagueExists(league.LeagueId)) return NotFound(); else throw; }
                return RedirectToAction(nameof(Manage));
            }
            ViewBag.Countries = new SelectList(_context.Countries, "CountryId", "Name", league.CountryId);
            return View(league);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var league = await _context.Leagues.Include(l => l.Country).FirstOrDefaultAsync(m => m.LeagueId == id);
            if (league == null) return NotFound();
            return View(league);
        }

        // POST: Leagues/Delete/5 (Includes Safety Logic)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var league = await _context.Leagues
                .Include(l => l.Teams) // Load children
                .FirstOrDefaultAsync(l => l.LeagueId == id);

            if (league != null)
            {
                // Delete Teams first to prevent Foreign Key Crash
                if (league.Teams != null && league.Teams.Any())
                {
                    _context.Teams.RemoveRange(league.Teams);
                }

                _context.Leagues.Remove(league);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Manage));
        }

        // ==========================================
        // CSV UPLOAD LOGIC
        // ==========================================
        public IActionResult UploadCSV() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadCSV(Microsoft.AspNetCore.Http.IFormFile file)
        {
            if (file == null || file.Length == 0) return View();
            try
            {
                using (var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8))
                {
                    await reader.ReadLineAsync(); // Skip header
                    while (!reader.EndOfStream)
                    {
                        var line = await reader.ReadLineAsync();
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var v = line.Split(',');
                        if (v.Length < 3) continue;

                        var name = v[0].Trim();
                        var countryCode = v[2].Trim();

                        // Find Country by 2-letter OR 3-letter code
                        var country = await _context.Countries
                            .FirstOrDefaultAsync(c => c.Code == countryCode || c.Alpha2Code == countryCode);

                        if (country != null && !_context.Leagues.Any(l => l.Name == name && l.CountryId == country.CountryId))
                        {
                            _context.Leagues.Add(new League
                            {
                                Name = name,
                                Abbreviation = v[1].Trim(),
                                CountryId = country.CountryId,
                                LogoUrl = v.Length > 3 ? v[3].Trim() : null
                            });
                        }
                    }
                    await _context.SaveChangesAsync();
                    ViewBag.Success = "Imported successfully.";
                }
            }
            catch (System.Exception ex) { ViewBag.Error = ex.Message; }
            return View();
        }

        public IActionResult DownloadTemplate() => File(Encoding.UTF8.GetBytes("Name,Abbreviation,CountryCode,LogoUrl\nNBA,NBA,US,"), "text/csv", "leagues.csv");

        private bool LeagueExists(int id) => _context.Leagues.Any(e => e.LeagueId == id);
    }
}