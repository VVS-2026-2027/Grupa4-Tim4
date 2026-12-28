using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using OptiShape.Data;
using OptiShape.Models;

namespace OptiShape.Controllers
{
    [Authorize(Roles = "Administrator, Korisnik, Trener")]

    public class StatistikeNapretkaController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StatistikeNapretkaController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: StatistikeNapretka
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Administrator"))
            {
                var statistike = await _context.StatistikeNapretka
                    .Include(s => s.Korisnik)
                    .ToListAsync();
                return View(statistike);
            }
            else if (User.IsInRole("Trener"))
            {
                var email = User.Identity?.Name;
                var trener = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                if (trener == null)
                    return Unauthorized();

                var statistike = await _context.StatistikeNapretka
                    .Include(s => s.Korisnik)
                    .Where(s => s.Korisnik != null && s.Korisnik.IdTrenera == trener.IdKorisnika)
                    .ToListAsync();

                return View(statistike); // možeš imati poseban view ako želiš
            }
            else // Korisnik
            {
                var email = User.Identity?.Name;
                var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                if (korisnik == null)
                    return NotFound("Korisnik nije pronađen.");

                var statistike = await _context.StatistikeNapretka
                    .Include(s => s.Korisnik)
                    .Where(s => s.IdKorisnika == korisnik.IdKorisnika)
                    .ToListAsync();

                return View(statistike);
            }
        }


        // GET: StatistikeNapretka/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var statistika = await _context.StatistikeNapretka
                .Include(s => s.Korisnik)
                .FirstOrDefaultAsync(m => m.IdZapisa == id);

            if (statistika == null)
                return NotFound();

            if (User.IsInRole("Korisnik"))
            {
                var email = User.Identity?.Name;
                var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                if (korisnik == null || statistika.IdKorisnika != korisnik.IdKorisnika)
                    return Forbid();
            }
            else if (User.IsInRole("Trener"))
            {
                var email = User.Identity?.Name;
                var trener = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                if (trener == null || statistika.Korisnik?.IdTrenera != trener.IdKorisnika)
                    return Forbid();
            }


            return View(statistika);
        }

        // GET: StatistikeNapretka/Create
        [Authorize(Roles = "Administrator")]
        public IActionResult Create()
        {
            var korisnici = _context.Korisnik
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToList();
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme");
            return View();
        }

        // POST: StatistikeNapretka/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create([Bind("IdZapisa,Datum,Tezina,KalorijskiUnos,IdKorisnika")] StatistikeNapretka statistikeNapretka)
        {
            // Pronađi korisnika i uzmi visinu
            var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.IdKorisnika == statistikeNapretka.IdKorisnika);

            if (korisnik == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                // BMI = tezina (kg) / (visina (m))^2
                var visinaMetri = korisnik.Visina / 100.0;
                if (visinaMetri > 0)
                {
                    statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(statistikeNapretka);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Statistika napretka je uspješno dodana.";
                return RedirectToAction(nameof(Index));
            }

            // Prikaz grešaka u konzoli (debug)
            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    Console.WriteLine($"Greška za {entry.Key}: {error.ErrorMessage}");
                }
            }

            var korisnici = _context.Korisnik
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToList();
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        [NonAction]
        public async Task<IActionResult> Create1([Bind("IdZapisa,Datum,Tezina,KalorijskiUnos,IdKorisnika")] StatistikeNapretka statistikeNapretka)
        {
            var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.IdKorisnika == statistikeNapretka.IdKorisnika);

            if (korisnik == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                var visinaMetri = korisnik.Visina / 100.0;
                if (visinaMetri > 0 && statistikeNapretka.Tezina > 0)
                {
                    statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);

                    if (statistikeNapretka.Bmi < 18.5)
                        TempData["BmiKategorija"] = "Pothranjenost";
                    else if (statistikeNapretka.Bmi < 25.0)
                        TempData["BmiKategorija"] = "Normalna tjelesna masa";
                    else
                        TempData["BmiKategorija"] = "Povećana tjelesna masa";
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina ili težina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(statistikeNapretka);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Statistika napretka je uspješno dodana.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    Console.WriteLine($"Greška za {entry.Key}: {error.ErrorMessage}");
                }
            }

            var korisnici = _context.Korisnik
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToList();
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        [NonAction]
        public async Task<IActionResult> Create2([Bind("IdZapisa,Datum,Tezina,KalorijskiUnos,IdKorisnika")] StatistikeNapretka statistikeNapretka)
        {
            var korisnik = await _context.Korisnik
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.IdKorisnika == statistikeNapretka.IdKorisnika);

            if (korisnik == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                var visinaMetri = korisnik.Visina / 100.0;
                if (visinaMetri > 0 && statistikeNapretka.Tezina > 0)
                {
                    statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);

                    if (statistikeNapretka.Bmi < 18.5)
                        TempData["BmiKategorija"] = "Pothranjenost";
                    else if (statistikeNapretka.Bmi < 25.0)
                        TempData["BmiKategorija"] = "Normalna tjelesna masa";
                    else
                        TempData["BmiKategorija"] = "Povećana tjelesna masa";
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina ili težina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(statistikeNapretka);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Statistika napretka je uspješno dodana.";
                return RedirectToAction(nameof(Index));
            }

            var korisnici = await _context.Korisnik
                .AsNoTracking()
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        [NonAction]
        public async Task<IActionResult> Create3([Bind("IdZapisa,Datum,Tezina,KalorijskiUnos,IdKorisnika")] StatistikeNapretka statistikeNapretka)
        {
            var visina = await _context.Korisnik
                .AsNoTracking()
                .Where(k => k.IdKorisnika == statistikeNapretka.IdKorisnika)
                .Select(k => (double?)k.Visina)
                .FirstOrDefaultAsync();

            if (visina == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                var visinaMetri = visina.Value / 100.0;
                if (visinaMetri > 0 && statistikeNapretka.Tezina > 0)
                {
                    statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);

                    if (statistikeNapretka.Bmi < 18.5)
                        TempData["BmiKategorija"] = "Pothranjenost";
                    else if (statistikeNapretka.Bmi < 25.0)
                        TempData["BmiKategorija"] = "Normalna tjelesna masa";
                    else
                        TempData["BmiKategorija"] = "Povećana tjelesna masa";
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina ili težina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(statistikeNapretka);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Statistika napretka je uspješno dodana.";
                return RedirectToAction(nameof(Index));
            }

            var korisnici = await _context.Korisnik
                .AsNoTracking()
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        [NonAction]
        public async Task<IActionResult> Create4([Bind("IdZapisa,Datum,Tezina,KalorijskiUnos,IdKorisnika")] StatistikeNapretka statistikeNapretka)
        {
            var visina = await _context.Korisnik
                .AsNoTracking()
                .Where(k => k.IdKorisnika == statistikeNapretka.IdKorisnika)
                .Select(k => (double?)k.Visina)
                .FirstOrDefaultAsync();

            if (visina == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                var visinaMetri = visina.Value / 100.0;
                var tezina = statistikeNapretka.Tezina;

                if (visinaMetri > 0 && tezina > 0)
                {
                    var bmi = Math.Round(tezina / (visinaMetri * visinaMetri), 2);
                    statistikeNapretka.Bmi = bmi;

                    TempData["BmiKategorija"] = bmi switch
                    {
                        < 18.5 => "Pothranjenost",
                        < 25.0 => "Normalna tjelesna masa",
                        _ => "Povećana tjelesna masa"
                    };
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina ili težina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(statistikeNapretka);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Statistika napretka je uspješno dodana.";
                return RedirectToAction(nameof(Index));
            }

            var korisnici = await _context.Korisnik
                .AsNoTracking()
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        private const double CentimetriUMetre = 100.0;
        private const double BmiPragPothranjenost = 18.5;
        private const double BmiPragNormalno = 25.0;

        [NonAction]
        public async Task<IActionResult> CreateRefactored([Bind("IdZapisa,Datum,Tezina,KalorijskiUnos,IdKorisnika")] StatistikeNapretka statistikeNapretka)
        {
            var visina = await _context.Korisnik
                .AsNoTracking()
                .Where(k => k.IdKorisnika == statistikeNapretka.IdKorisnika)
                .Select(k => (double?)k.Visina)
                .FirstOrDefaultAsync();

            if (visina == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
                await PopuniKorisnikeZaView(statistikeNapretka.IdKorisnika);
                return View(statistikeNapretka);
            }

            if (!ValidirajIIzracunajBmi(statistikeNapretka, visina.Value))
            {
                ModelState.AddModelError("IdKorisnika", "Visina ili težina korisnika nije validna.");
            }

            if (!ModelState.IsValid)
            {
                await PopuniKorisnikeZaView(statistikeNapretka.IdKorisnika);
                return View(statistikeNapretka);
            }

            _context.Add(statistikeNapretka);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Statistika napretka je uspješno dodana.";
            return RedirectToAction(nameof(Index));
        }

        private bool ValidirajIIzracunajBmi(StatistikeNapretka model, double visinaCm)
        {
            var visinaMetri = visinaCm / CentimetriUMetre;
            if (visinaMetri <= 0 || model.Tezina <= 0)
                return false;

            var bmi = Math.Round(model.Tezina / (visinaMetri * visinaMetri), 2);
            model.Bmi = bmi;
            TempData["BmiKategorija"] = bmi switch
            {
                < BmiPragPothranjenost => "Pothranjenost",
                < BmiPragNormalno => "Normalna tjelesna masa",
                _ => "Povećana tjelesna masa"
            };
            return true;
        }

        private async Task PopuniKorisnikeZaView(int odabraniId)
        {
            var korisnici = await _context.Korisnik
                .AsNoTracking()
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", odabraniId);
        }

        // GET: StatistikeNapretka/Edit/5
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var statistika = await _context.StatistikeNapretka
                .Include(s => s.Korisnik)
                .FirstOrDefaultAsync(s => s.IdZapisa == id);

            if (statistika == null)
                return NotFound();

            if (User.IsInRole("Trener"))
            {
                var email = User.Identity?.Name;
                var trener = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                if (trener == null || statistika.Korisnik?.IdTrenera != trener.IdKorisnika)
                    return Forbid();
            }

            var korisnici = await _context.Korisnik
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();

            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistika.IdKorisnika);
            return View(statistika);
        }


        // POST: StatistikeNapretka/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id, [Bind("IdZapisa,Datum,Tezina,KalorijskiUnos,IdKorisnika")] StatistikeNapretka statistikeNapretka)
        {
            if (id != statistikeNapretka.IdZapisa)
                return NotFound();

            var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.IdKorisnika == statistikeNapretka.IdKorisnika);

            if (korisnik == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                // Provjeri da li je trener vlasnik korisnika
                if (User.IsInRole("Trener"))
                {
                    var email = User.Identity?.Name;
                    var trener = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                    if (trener == null || korisnik.IdTrenera != trener.IdKorisnika)
                        return Forbid();
                }

                var visinaMetri = korisnik.Visina / 100.0;
                if (visinaMetri > 0)
                {
                    statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(statistikeNapretka);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Statistika napretka je uspješno ažurirana.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StatistikeNapretkaExists(statistikeNapretka.IdZapisa))
                        return NotFound();
                    else
                        throw;
                }
            }

            // Debug greške u modelu
            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    Console.WriteLine($"Greška za {entry.Key}: {error.ErrorMessage}");
                }
            }

            var korisnici = await _context.Korisnik
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();

            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }


        // =====================================================================
        // VVS Projektni zadatak II - Anes Mirvić
        // Analizirana metoda: Edit (POST) - izmjena statistike napretka i izračun BMI.
        // Edit1 = početna verzija (kopija originala), Edit2-Edit4 = code tuning,
        // EditRefaktorisano = verzija nakon refaktoringa.
        // [NonAction] => metode nisu dostupne kao web akcije, koriste se iz testova.
        // =====================================================================

        // ---------- Edit1: početna verzija (baseline, identična originalnoj Edit metodi) ----------
        [NonAction]
        public async Task<IActionResult> Edit1(int id, StatistikeNapretka statistikeNapretka)
        {
            if (id != statistikeNapretka.IdZapisa)
                return NotFound();

            var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.IdKorisnika == statistikeNapretka.IdKorisnika);

            if (korisnik == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                if (User.IsInRole("Trener"))
                {
                    var email = User.Identity?.Name;
                    var trener = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                    if (trener == null || korisnik.IdTrenera != trener.IdKorisnika)
                        return Forbid();
                }

                var visinaMetri = korisnik.Visina / 100.0;
                if (visinaMetri > 0)
                {
                    statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(statistikeNapretka);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Statistika napretka je uspješno ažurirana.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StatistikeNapretkaExists(statistikeNapretka.IdZapisa))
                        return NotFound();
                    else
                        throw;
                }
            }

            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    Console.WriteLine($"Greška za {entry.Key}: {error.ErrorMessage}");
                }
            }

            var korisnici = await _context.Korisnik
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();

            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        // ---------- Edit2: TEHNIKA 1 - minimizacija posla unutar petlje ----------
        // Console.WriteLine (skupa I/O operacija) se više ne poziva u svakoj iteraciji,
        // nego se poruke skupljaju u StringBuilder i ispisuju jednim pozivom nakon petlje.
        [NonAction]
        public async Task<IActionResult> Edit2(int id, StatistikeNapretka statistikeNapretka)
        {
            if (id != statistikeNapretka.IdZapisa)
                return NotFound();

            var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.IdKorisnika == statistikeNapretka.IdKorisnika);

            if (korisnik == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                if (User.IsInRole("Trener"))
                {
                    var email = User.Identity?.Name;
                    var trener = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                    if (trener == null || korisnik.IdTrenera != trener.IdKorisnika)
                        return Forbid();
                }

                var visinaMetri = korisnik.Visina / 100.0;
                if (visinaMetri > 0)
                {
                    statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(statistikeNapretka);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Statistika napretka je uspješno ažurirana.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StatistikeNapretkaExists(statistikeNapretka.IdZapisa))
                        return NotFound();
                    else
                        throw;
                }
            }

            var log = new System.Text.StringBuilder();
            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    log.Append("Greška za ").Append(entry.Key).Append(": ").AppendLine(error.ErrorMessage);
                }
            }
            Console.Write(log.ToString());

            var korisnici = await _context.Korisnik
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();

            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        // ---------- Edit3: TEHNIKA 2 - smanjenje obima učitanih podataka ----------
        // AsNoTracking() (EF ne prati entitete koji se samo čitaju) + projekcija Select(...)
        // samo na kolone koje metoda stvarno koristi, umjesto učitavanja cijelog Korisnik entiteta.
        [NonAction]
        public async Task<IActionResult> Edit3(int id, StatistikeNapretka statistikeNapretka)
        {
            if (id != statistikeNapretka.IdZapisa)
                return NotFound();

            var korisnik = await _context.Korisnik.AsNoTracking()
                .Where(k => k.IdKorisnika == statistikeNapretka.IdKorisnika)
                .Select(k => new { k.IdTrenera, k.Visina })
                .FirstOrDefaultAsync();

            if (korisnik == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                if (User.IsInRole("Trener"))
                {
                    var email = User.Identity?.Name;
                    var trener = await _context.Korisnik.AsNoTracking()
                        .Where(k => k.Email == email)
                        .Select(k => new { k.IdKorisnika })
                        .FirstOrDefaultAsync();

                    if (trener == null || korisnik.IdTrenera != trener.IdKorisnika)
                        return Forbid();
                }

                var visinaMetri = korisnik.Visina / 100.0;
                if (visinaMetri > 0)
                {
                    statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(statistikeNapretka);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Statistika napretka je uspješno ažurirana.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StatistikeNapretkaExists(statistikeNapretka.IdZapisa))
                        return NotFound();
                    else
                        throw;
                }
            }

            var log = new System.Text.StringBuilder();
            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    log.Append("Greška za ").Append(entry.Key).Append(": ").AppendLine(error.ErrorMessage);
                }
            }
            Console.Write(log.ToString());

            var korisnici = await _context.Korisnik.AsNoTracking()
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();

            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        // ---------- Edit4: TEHNIKA 3 - spajanje upita (jamming) ----------
        // Korisnik i prijavljeni trener se dohvataju JEDNIM upitom umjesto dva odvojena
        // (manje odlazaka u bazu). Uloga se provjerava jednom i rezultat se pamti u varijabli.
        [NonAction]
        public async Task<IActionResult> Edit4(int id, StatistikeNapretka statistikeNapretka)
        {
            if (id != statistikeNapretka.IdZapisa)
                return NotFound();

            var jeTrener = User.IsInRole("Trener");
            var email = jeTrener ? User.Identity?.Name : null;
            var idKorisnika = statistikeNapretka.IdKorisnika;

            var osobe = await _context.Korisnik.AsNoTracking()
                .Where(k => k.IdKorisnika == idKorisnika || (jeTrener && k.Email == email))
                .Select(k => new { k.IdKorisnika, k.Email, k.IdTrenera, k.Visina })
                .ToListAsync();

            var korisnik = osobe.FirstOrDefault(k => k.IdKorisnika == idKorisnika);

            if (korisnik == null)
            {
                ModelState.AddModelError("IdKorisnika", "Korisnik nije pronađen.");
            }
            else
            {
                if (jeTrener)
                {
                    var trener = osobe.FirstOrDefault(k => k.Email == email);

                    if (trener == null || korisnik.IdTrenera != trener.IdKorisnika)
                        return Forbid();
                }

                var visinaMetri = korisnik.Visina / 100.0;
                if (visinaMetri > 0)
                {
                    statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);
                }
                else
                {
                    ModelState.AddModelError("IdKorisnika", "Visina korisnika nije validna.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(statistikeNapretka);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Statistika napretka je uspješno ažurirana.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StatistikeNapretkaExists(statistikeNapretka.IdZapisa))
                        return NotFound();
                    else
                        throw;
                }
            }

            var log = new System.Text.StringBuilder();
            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    log.Append("Greška za ").Append(entry.Key).Append(": ").AppendLine(error.ErrorMessage);
                }
            }
            Console.Write(log.ToString());

            var korisnici = await _context.Korisnik.AsNoTracking()
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();

            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        // =====================================================================
        // REFAKTORING (nakon code tuninga, polazi od Edit4)
        // =====================================================================

        // Replace Magic Literal: konstante umjesto ponovljenih stringova
        private const string UlogaTrener = "Trener";
        private const string KljucKorisnik = "IdKorisnika";
        private const string PorukaKorisnikNijePronadjen = "Korisnik nije pronađen.";
        private const string PorukaNevalidnaVisina = "Visina korisnika nije validna.";
        private const string PorukaIzmjenaUspjesna = "Statistika napretka je uspješno ažurirana.";

        // Introduce Parameter Object / Replace anonymous type: imenovani tip za podatke o osobi
        private sealed record OsobaPodaci(int IdKorisnika, string Email, int? IdTrenera, double Visina);

        [NonAction]
        public async Task<IActionResult> EditRefaktorisano(int id, StatistikeNapretka statistikeNapretka)
        {
            if (id != statistikeNapretka.IdZapisa)
                return NotFound();

            var jeTrener = User.IsInRole(UlogaTrener);
            var (korisnik, trener) = await DohvatiKorisnikaITreneraAsync(statistikeNapretka.IdKorisnika, jeTrener);

            if (korisnik != null && !SmijeUredjivati(korisnik, trener, jeTrener))
                return Forbid();

            PostaviBmiIliGresku(statistikeNapretka, korisnik);

            if (ModelState.IsValid)
                return await SnimiIzmjenuAsync(statistikeNapretka);

            ZabiljeziGreskeModela();
            await PopuniPadajuciMeniKorisnikaAsync(statistikeNapretka.IdKorisnika);
            return View(statistikeNapretka);
        }

        // Extract Method: jedan upit za korisnika i (ako je prijavljen trener) trenera
        private async Task<(OsobaPodaci? korisnik, OsobaPodaci? trener)> DohvatiKorisnikaITreneraAsync(int idKorisnika, bool jeTrener)
        {
            var emailTrenera = jeTrener ? User.Identity?.Name : null;

            var osobe = await _context.Korisnik.AsNoTracking()
                .Where(k => k.IdKorisnika == idKorisnika || (jeTrener && k.Email == emailTrenera))
                .Select(k => new OsobaPodaci(k.IdKorisnika, k.Email, k.IdTrenera, k.Visina))
                .ToListAsync();

            var korisnik = osobe.FirstOrDefault(o => o.IdKorisnika == idKorisnika);
            var trener = jeTrener ? osobe.FirstOrDefault(o => o.Email == emailTrenera) : null;
            return (korisnik, trener);
        }

        // Decompose Conditional: pravilo pristupa izdvojeno u metodu s imenom koje ga objašnjava
        private static bool SmijeUredjivati(OsobaPodaci korisnik, OsobaPodaci? trener, bool jeTrener)
            => !jeTrener || (trener != null && korisnik.IdTrenera == trener.IdKorisnika);

        // Extract Method + Replace Nested Conditional with Guard Clauses
        private void PostaviBmiIliGresku(StatistikeNapretka statistika, OsobaPodaci? korisnik)
        {
            if (korisnik == null)
            {
                ModelState.AddModelError(KljucKorisnik, PorukaKorisnikNijePronadjen);
                return;
            }

            if (korisnik.Visina <= 0)
            {
                ModelState.AddModelError(KljucKorisnik, PorukaNevalidnaVisina);
                return;
            }

            statistika.Bmi = IzracunajBmi(statistika.Tezina, korisnik.Visina);
        }

        // Extract Method: formula za BMI na jednom mjestu (ponovo iskoristiva)
        public static double IzracunajBmi(double tezinaKg, double visinaCm)
        {
            var visinaMetri = visinaCm / 100.0;
            return Math.Round(tezinaKg / (visinaMetri * visinaMetri), 2);
        }

        // Extract Method: snimanje + obrada konkurentne izmjene (exception filter umjesto if/else + throw)
        private async Task<IActionResult> SnimiIzmjenuAsync(StatistikeNapretka statistika)
        {
            try
            {
                _context.Update(statistika);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = PorukaIzmjenaUspjesna;
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException) when (!StatistikeNapretkaExists(statistika.IdZapisa))
            {
                return NotFound();
            }
        }

        // Replace Loop with Pipeline (LINQ): ugniježđene foreach petlje zamijenjene jednim izrazom
        private void ZabiljeziGreskeModela()
        {
            var poruke = ModelState.SelectMany(stavka => stavka.Value!.Errors
                .Select(greska => $"Greška za {stavka.Key}: {greska.ErrorMessage}"));
            Console.WriteLine(string.Join(Environment.NewLine, poruke));
        }

        // Extract Method: punjenje padajućeg menija korisnika
        private async Task PopuniPadajuciMeniKorisnikaAsync(int odabraniKorisnik)
        {
            var korisnici = await _context.Korisnik.AsNoTracking()
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToListAsync();

            ViewData[KljucKorisnik] = new SelectList(korisnici, "IdKorisnika", "PunoIme", odabraniKorisnik);
        }

        // GET: StatistikeNapretka/Delete/5
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var statistika = await _context.StatistikeNapretka
                .Include(s => s.Korisnik)
                .FirstOrDefaultAsync(m => m.IdZapisa == id);

            if (statistika == null)
                return NotFound();

            return View(statistika);
        }

        // POST: StatistikeNapretka/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var statistika = await _context.StatistikeNapretka.FindAsync(id);
            if (statistika != null)
            {
                _context.StatistikeNapretka.Remove(statistika);
                TempData["DeleteMessage"] = "Statistika napretka je uspješno obrisana.";
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // za korisnika create poseban (GET)
        [Authorize(Roles = "Korisnik")]
        public IActionResult CreateForUser()
        {
            // Initialize the model with default values
            var statistika = new StatistikeNapretka
            {
                Datum = DateTime.Today // Set default date to today
            };

            ViewData["Title"] = "Dodaj statistiku napretka";
            return View("CreateForUser", statistika); // Pass the model to the view
        }


        // ZA KORISNIKA POST CREATE
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Korisnik")]
        public async Task<IActionResult> CreateForUser([Bind("Datum,Tezina")] StatistikeNapretka statistikeNapretka)
        {
            var email = User.Identity?.Name;
            var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

            if (korisnik == null)
                return NotFound("Korisnik nije pronađen.");

            var visinaMetri = korisnik.Visina / 100.0;
            if (visinaMetri <= 0)
            {
                ModelState.AddModelError(string.Empty, "Visina korisnika nije validna.");
                return View("CreateForUser", statistikeNapretka);
            }

            statistikeNapretka.IdKorisnika = korisnik.IdKorisnika;
            statistikeNapretka.Bmi = Math.Round(statistikeNapretka.Tezina / (visinaMetri * visinaMetri), 2);
            statistikeNapretka.KalorijskiUnos = (int)Math.Round(24 * statistikeNapretka.Tezina * 1.2, 0);
            // primjer: BMR * aktivnost

            if (ModelState.IsValid)
            {
                _context.Add(statistikeNapretka);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Statistika je uspješno dodana.";
                return RedirectToAction(nameof(Index));
            }

            return View("CreateForUser", statistikeNapretka);
        }





        private bool StatistikeNapretkaExists(int id)
        {
            return _context.StatistikeNapretka.Any(e => e.IdZapisa == id);
        }
        [Authorize(Roles = "Korisnik")]
        public async Task<IActionResult> Graf()
        {
            List<StatistikeNapretka> statistike;

            if (User.IsInRole("Administrator"))
            {
                statistike = await _context.StatistikeNapretka
                    .Include(s => s.Korisnik)
                    .ToListAsync();
            }
            else if (User.IsInRole("Trener"))
            {
                var email = User.Identity?.Name;
                var trener = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                statistike = await _context.StatistikeNapretka
                    .Include(s => s.Korisnik)
                    .Where(s => s.Korisnik != null && s.Korisnik.IdTrenera == trener.IdKorisnika)
                    .ToListAsync();
            }
            else // Korisnik
            {
                var email = User.Identity?.Name;
                var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

                statistike = await _context.StatistikeNapretka
                    .Where(s => s.IdKorisnika == korisnik.IdKorisnika)
                    .ToListAsync();
            }

            statistike = statistike.OrderBy(s => s.Datum).ToList();
            return View("Graf", statistike);
        } // za grafikon statistike napretka korisnika




    }


}