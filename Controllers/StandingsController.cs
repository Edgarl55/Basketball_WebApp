using Basketball_WebApp.Data;
using Basketball_WebApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basketball_WebApp.Controllers
{
    public class StandingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StandingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // ADMIN MANAGEMENT
        // ==========================================

        // GET: Standings/Manage
        public async Task<IActionResult> Manage(int? leagueId, int? seasonId)
        {
            var standings = _context.TeamStandings
                .Include(ts => ts.Team)
                .Include(ts => ts.Season)
                .AsQueryable();

            // Filter for easier management
            if (leagueId.HasValue)
                standings = standings.Where(ts => ts.Team.LeagueId == leagueId);
            if (seasonId.HasValue)
                standings = standings.Where(ts => ts.SeasonId == seasonId);

            ViewBag.Leagues = new SelectList(_context.Leagues.OrderBy(l => l.Name), "LeagueId", "Name", leagueId);
            ViewBag.Seasons = new SelectList(_context.Seasons.OrderByDescending(s => s.StartYear), "SeasonId", "Name", seasonId);

            return View(await standings.OrderByDescending(s => s.Season.StartYear).ThenByDescending(s => s.Points).Take(100).ToListAsync());
        }

        // GET: Standings/Create
        public IActionResult Create()
        {
            ViewData["Teams"] = new SelectList(_context.Teams.OrderBy(t => t.Name), "TeamId", "Name");
            ViewData["Seasons"] = new SelectList(_context.Seasons.OrderByDescending(s => s.StartYear), "SeasonId", "Name");
            return View();
        }

        // POST: Standings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("StandingId,TeamId,SeasonId,GamesPlayed,Wins,Losses,Draws,Points,GoalsFor,GoalsAgainst")] TeamStanding standing)
        {
            // Remove navigation properties from validation
            ModelState.Remove("Team");
            ModelState.Remove("Season");

            if (ModelState.IsValid)
            {
                // Check if entry already exists to prevent duplicates
                bool exists = await _context.TeamStandings.AnyAsync(ts => ts.TeamId == standing.TeamId && ts.SeasonId == standing.SeasonId);
                if (exists)
                {
                    ModelState.AddModelError("", "This team already has stats for this season.");
                }
                else
                {
                    _context.Add(standing);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Manage));
                }
            }
            ViewData["Teams"] = new SelectList(_context.Teams.OrderBy(t => t.Name), "TeamId", "Name", standing.TeamId);
            ViewData["Seasons"] = new SelectList(_context.Seasons.OrderByDescending(s => s.StartYear), "SeasonId", "Name", standing.SeasonId);
            return View(standing);
        }

        // GET: Standings/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var standing = await _context.TeamStandings
                .Include(ts => ts.Team)
                .Include(ts => ts.Season)
                .FirstOrDefaultAsync(m => m.StandingId == id);

            if (standing == null) return NotFound();
            return View(standing);
        }

        // POST: Standings/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var standing = await _context.TeamStandings.FindAsync(id);
            _context.TeamStandings.Remove(standing);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Manage));
        }

        // ==========================================
        // CSV IMPORT LOGIC (The most important part)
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
                    int successCount = 0;
                    int errorCount = 0;
                    var errorLog = new System.Collections.Generic.List<string>();

                    // Cache for performance
                    var teams = await _context.Teams.ToListAsync();
                    var seasons = await _context.Seasons.ToListAsync();

                    while (!reader.EndOfStream)
                    {
                        var line = await reader.ReadLineAsync();
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var v = line.Split(',');

                        // Expected: TeamName, SeasonName, GP, W, L, Pts
                        if (v.Length < 6) { errorCount++; continue; }

                        try
                        {
                            var teamName = v[0].Trim();
                            var seasonName = v[1].Trim();

                            var team = teams.FirstOrDefault(t => t.Name.Equals(teamName, StringComparison.OrdinalIgnoreCase));
                            var season = seasons.FirstOrDefault(s => s.Name.Equals(seasonName, StringComparison.OrdinalIgnoreCase));

                            if (team == null) { errorLog.Add($"Team not found: {teamName}"); errorCount++; continue; }
                            if (season == null) { errorLog.Add($"Season not found: {seasonName}"); errorCount++; continue; }

                            // Check duplicate
                            if (!_context.TeamStandings.Any(ts => ts.TeamId == team.TeamId && ts.SeasonId == season.SeasonId))
                            {
                                var standing = new TeamStanding
                                {
                                    TeamId = team.TeamId,
                                    SeasonId = season.SeasonId,
                                    GamesPlayed = int.Parse(v[2]),
                                    Wins = int.Parse(v[3]),
                                    Losses = int.Parse(v[4]),
                                    Points = int.Parse(v[5]),
                                    // Optional fields check
                                    Draws = v.Length > 6 && !string.IsNullOrWhiteSpace(v[6]) ? int.Parse(v[6]) : null,
                                    GoalsFor = v.Length > 7 && !string.IsNullOrWhiteSpace(v[7]) ? int.Parse(v[7]) : null,
                                    GoalsAgainst = v.Length > 8 && !string.IsNullOrWhiteSpace(v[8]) ? int.Parse(v[8]) : null,
                                };
                                _context.TeamStandings.Add(standing);
                                successCount++;
                            }
                        }
                        catch (Exception ex)
                        {
                            errorCount++;
                            errorLog.Add($"Error line '{line}': {ex.Message}");
                        }
                    }
                    await _context.SaveChangesAsync();
                    ViewBag.Success = $"Imported {successCount} records.";
                    if (errorLog.Any()) ViewBag.Errors = errorLog;
                }
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View();
        }

        public IActionResult DownloadTemplate() => File(Encoding.UTF8.GetBytes("TeamName,SeasonName,GP,W,L,Pts,Draws,GF,GA\nReal Madrid,2023-2024,34,27,7,54,,,"), "text/csv", "standings_template.csv");
    }
}