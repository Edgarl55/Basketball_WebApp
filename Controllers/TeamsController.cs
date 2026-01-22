using Basketball_WebApp.Data;
using Basketball_WebApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basketball_WebApp.Controllers
{
    public class TeamsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TeamsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // PUBLIC USER SECTION (Read Only)
        // ==========================================

        // GET: Teams (Public List)
        public async Task<IActionResult> Index(string searchString, int? countryId, int page = 1)
        {
            int pageSize = 50;
            var teamsQuery = _context.Teams
                .Include(t => t.League)
                .ThenInclude(l => l.Country)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                teamsQuery = teamsQuery.Where(t => t.Name.Contains(searchString) || t.Abbreviation.Contains(searchString));
            }

            if (countryId.HasValue)
            {
                teamsQuery = teamsQuery.Where(t => t.League.CountryId == countryId);
            }

            teamsQuery = teamsQuery.OrderBy(t => t.Name);

            int totalItems = await teamsQuery.CountAsync();
            var teams = await teamsQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.SearchString = searchString;
            ViewBag.SelectedCountryId = countryId;
            ViewBag.Countries = new SelectList(_context.Countries.OrderBy(c => c.Name), "CountryId", "Name", countryId);

            return View(teams);
        }

        // GET: Teams/Details/5 (Public Details)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            // FIX: Added .ThenInclude(s => s.Season) to load season names for the history table
            var team = await _context.Teams
                .Include(t => t.League)
                .Include(t => t.Standings)
                    .ThenInclude(s => s.Season)
                .FirstOrDefaultAsync(m => m.TeamId == id);

            if (team == null) return NotFound();

            return View(team);
        }

        // ==========================================
        // DEVELOPER / ADMIN SECTION (CRUD)
        // ==========================================

        // GET: Teams/Manage (Admin List with Buttons)
        public async Task<IActionResult> Manage(string searchString)
        {
            var teamsQuery = _context.Teams
                .Include(t => t.League)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                teamsQuery = teamsQuery.Where(t => t.Name.Contains(searchString));
            }

            return View(await teamsQuery.OrderByDescending(t => t.TeamId).Take(100).ToListAsync());
        }

        // GET: Teams/Create
        public IActionResult Create()
        {
            ViewData["Leagues"] = new SelectList(_context.Leagues.OrderBy(l => l.Name), "LeagueId", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TeamId,Name,City,Abbreviation,Arena,LogoUrl,LeagueId,Conference,Division")] Team team)
        {
            ModelState.Remove("League");
            ModelState.Remove("Standings");
            ModelState.Remove("Conference");
            ModelState.Remove("Division");
            ModelState.Remove("City");
            ModelState.Remove("Arena");
            ModelState.Remove("Abbreviation");
            ModelState.Remove("LogoUrl");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Add(team);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Manage));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Database Error: " + ex.Message);
                }
            }

            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            ViewBag.Error = "Failed to add team: " + string.Join(", ", errors);

            ViewData["Leagues"] = new SelectList(_context.Leagues, "LeagueId", "Name", team.LeagueId);
            return View(team);
        }

        // GET: Teams/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var team = await _context.Teams.FindAsync(id);
            if (team == null) return NotFound();
            ViewData["Leagues"] = new SelectList(_context.Leagues, "LeagueId", "Name", team.LeagueId);
            return View(team);
        }

        // POST: Teams/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("TeamId,Name,City,Abbreviation,Arena,LogoUrl,LeagueId,Conference,Division")] Team team)
        {
            if (id != team.TeamId) return NotFound();

            ModelState.Remove("League");
            ModelState.Remove("Standings");
            ModelState.Remove("Conference");
            ModelState.Remove("Division");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(team);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TeamExists(team.TeamId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Manage));
            }
            ViewData["Leagues"] = new SelectList(_context.Leagues, "LeagueId", "Name", team.LeagueId);
            return View(team);
        }

        // GET: Teams/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var team = await _context.Teams.Include(t => t.League).FirstOrDefaultAsync(m => m.TeamId == id);
            if (team == null) return NotFound();
            return View(team);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var team = await _context.Teams.FindAsync(id);
            _context.Teams.Remove(team);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Manage));
        }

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
                        if (v.Length < 2) continue;

                        var name = v[0].Trim();
                        var leagueName = v[1].Trim();
                        var league = await _context.Leagues.FirstOrDefaultAsync(l => l.Name == leagueName || l.Abbreviation == leagueName);

                        if (league != null && !_context.Teams.Any(t => t.Name == name && t.LeagueId == league.LeagueId))
                        {
                            _context.Teams.Add(new Team
                            {
                                Name = name,
                                LeagueId = league.LeagueId,
                                City = v.Length > 2 ? v[2].Trim() : null,
                                Abbreviation = v.Length > 3 ? v[3].Trim() : null,
                                Arena = v.Length > 4 ? v[4].Trim() : null,
                                LogoUrl = v.Length > 5 ? v[5].Trim() : null
                            });
                        }
                    }
                    await _context.SaveChangesAsync();
                    ViewBag.Success = "Imported successfully.";
                }
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View();
        }

        public IActionResult DownloadTemplate()
        {
            return File(Encoding.UTF8.GetBytes("Name,LeagueName,City,Abbreviation,Arena,LogoUrl\nTeamA,LeagueA,CityA,TA,,"), "text/csv", "teams.csv");
        }

        private bool TeamExists(int id) => _context.Teams.Any(e => e.TeamId == id);
    }
}