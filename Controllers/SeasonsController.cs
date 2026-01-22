using Basketball_WebApp.Data;
using Basketball_WebApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basketball_WebApp.Controllers
{
    public class SeasonsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SeasonsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // ADMIN ONLY SECTION
        // ==========================================

        // GET: Seasons/Manage
        public async Task<IActionResult> Manage()
        {
            // Order by start year descending (newest first)
            return View(await _context.Seasons.OrderByDescending(s => s.StartYear).ToListAsync());
        }

        // GET: Seasons/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Seasons/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("SeasonId,Name,StartYear,EndYear")] Season season)
        {
            if (ModelState.IsValid)
            {
                // Auto-generate Name if user didn't type one (e.g. 2023 -> "2023-2024")
                if (string.IsNullOrWhiteSpace(season.Name) && season.StartYear > 0)
                {
                    season.Name = $"{season.StartYear}-{season.StartYear + 1}";
                    season.EndYear = season.StartYear + 1;
                }
                // Fallback for EndYear if user entered Name manually but not EndYear
                else if (season.EndYear == 0 && season.StartYear > 0)
                {
                    season.EndYear = season.StartYear + 1;
                }

                _context.Add(season);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Manage));
            }
            return View(season);
        }

        // GET: Seasons/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var season = await _context.Seasons.FindAsync(id);
            if (season == null) return NotFound();
            return View(season);
        }

        // POST: Seasons/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("SeasonId,Name,StartYear,EndYear")] Season season)
        {
            if (id != season.SeasonId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(season);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!SeasonExists(season.SeasonId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Manage));
            }
            return View(season);
        }

        // GET: Seasons/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var season = await _context.Seasons.FirstOrDefaultAsync(m => m.SeasonId == id);
            if (season == null) return NotFound();
            return View(season);
        }

        // POST: Seasons/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // 1. Fetch Season and its related Standings
            var season = await _context.Seasons
                .Include(s => s.Standings) // Load child data
                .FirstOrDefaultAsync(s => s.SeasonId == id);

            if (season != null)
            {
                // 2. Delete all stats for this season first (Prevent Crash)
                if (season.Standings != null && season.Standings.Any())
                {
                    _context.TeamStandings.RemoveRange(season.Standings);
                }

                // 3. Delete the Season
                _context.Seasons.Remove(season);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Manage));
        }

        // CSV Upload Logic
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

                        // Expected Format: Name,StartYear (e.g. "2023-2024,2023")
                        if (v.Length >= 2)
                        {
                            var name = v[0].Trim();
                            if (int.TryParse(v[1].Trim(), out int startYear))
                            {
                                if (!_context.Seasons.Any(s => s.Name == name))
                                {
                                    _context.Seasons.Add(new Season
                                    {
                                        Name = name,
                                        StartYear = startYear,
                                        EndYear = startYear + 1
                                    });
                                }
                            }
                        }
                    }
                    await _context.SaveChangesAsync();
                    ViewBag.Success = "Seasons imported successfully.";
                }
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }
            return View();
        }

        public IActionResult DownloadTemplate() => File(Encoding.UTF8.GetBytes("Name,StartYear\n2023-2024,2023\n2022-2023,2022"), "text/csv", "seasons_template.csv");

        private bool SeasonExists(int id) => _context.Seasons.Any(e => e.SeasonId == id);
    }
}