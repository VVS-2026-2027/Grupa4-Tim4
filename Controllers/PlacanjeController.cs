using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using OptiShape.Data;
using OptiShape.Models;

namespace OptiShape.Controllers
{
    [Authorize(Roles = "Administrator")] // Default authorization for admin-only actions
    public class PlacanjeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PlacanjeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Placanje
        public async Task<IActionResult> Index()
        {
            var placanja = await _context.Placanje
                .Include(p => p.Korisnik)
                .ToListAsync();
            return View(placanja);
        }

        // GET: Placanje/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var placanje = await _context.Placanje
                .Include(p => p.Korisnik)
                .FirstOrDefaultAsync(m => m.IdPlacanja == id);

            if (placanje == null)
                return NotFound();

            return View(placanje);
        }

        // GET: Placanje/Create
        public IActionResult Create()
        {
            var korisnici = _context.Korisnik
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToList();
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme");
            return View();
        }

        // POST: Placanje/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPlacanja,DatumPlacanja,Iznos,PopustPrimijenjen,NacinPlacanja,IdKorisnika")] Placanje placanje)
        {
            if (ModelState.IsValid)
            {
                _context.Add(placanje);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Plaćanje je uspješno dodano.";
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
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", placanje.IdKorisnika);
            return View(placanje);
        }

        // GET: Placanje/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var placanje = await _context.Placanje.FindAsync(id);
            if (placanje == null)
                return NotFound();

            var korisnici = _context.Korisnik
                .Select(k => new { k.IdKorisnika, PunoIme = k.Ime + " " + k.Prezime })
                .ToList();
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", placanje.IdKorisnika);
            return View(placanje);
        }

        // POST: Placanje/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdPlacanja,DatumPlacanja,Iznos,PopustPrimijenjen,NacinPlacanja,IdKorisnika")] Placanje placanje)
        {
            if (id != placanje.IdPlacanja)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(placanje);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Plaćanje je uspješno ažurirano.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PlacanjeExists(placanje.IdPlacanja))
                        return NotFound();
                    else
                        throw;
                }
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
            ViewData["IdKorisnika"] = new SelectList(korisnici, "IdKorisnika", "PunoIme", placanje.IdKorisnika);
            return View(placanje);
        }

        // GET: Placanje/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var placanje = await _context.Placanje
                .Include(p => p.Korisnik)
                .FirstOrDefaultAsync(m => m.IdPlacanja == id);

            if (placanje == null)
                return NotFound();

            return View(placanje);
        }

        // POST: Placanje/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var placanje = await _context.Placanje.FindAsync(id);
            if (placanje != null)
            {
                _context.Placanje.Remove(placanje);
                TempData["SuccessMessage"] = "Plaćanje je uspješno obrisano.";
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Placanje/CreateForUser
        [AllowAnonymous] // Override the class-level authorization
        [Authorize(Roles = "Korisnik")]
        public async Task<IActionResult> CreateForUser()
        {
            // Get current user information to determine if they have student status
            var email = User.Identity?.Name;
            var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

            if (korisnik == null)
                return NotFound("Korisnik nije pronađen.");

            // Set ViewBag properties for the view
            ViewBag.IsStudent = korisnik.StudentskiStatus;
            ViewBag.Amount = korisnik.StudentskiStatus ? 7.00 : 10.00;

            // Create model with default values
            var placanje = new Placanje
            {
                DatumPlacanja = DateTime.Now,
                Iznos = korisnik.StudentskiStatus ? 7.00 : 10.00,
                NacinPlacanja = NacinPlacanja.KARTICA // Default payment method
            };

            return View(placanje);
        }

        // POST: Placanje/CreateForUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous] // Override the class-level authorization
        [Authorize(Roles = "Korisnik")]
        public async Task<IActionResult> CreateForUser([Bind("DatumPlacanja,NacinPlacanja,Iznos")] Placanje placanje)
        {
            // Get current user information
            var email = User.Identity?.Name;
            var korisnik = await _context.Korisnik.FirstOrDefaultAsync(k => k.Email == email);

            if (korisnik == null)
                return NotFound("Korisnik nije pronađen.");

            placanje.IdKorisnika = korisnik.IdKorisnika;
            placanje.PopustPrimijenjen = korisnik.StudentskiStatus;

            double osnovnaCijena = 10.00;
            double popust = 0.00;

            if (korisnik.StudentskiStatus)
            {
                popust = osnovnaCijena * 0.30;
            }

            placanje.Iznos = osnovnaCijena - popust;

            // Remove Iznos field from ModelState validation since we're setting it programmatically
            ModelState.Remove("Iznos");

            if (ModelState.IsValid)
            {
                _context.Add(placanje);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Plaćanje članarine je uspješno izvršeno.";
                return RedirectToAction("Dashboard", "Home");
            }

            // Debug any other validation errors
            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    Console.WriteLine($"Greška za {entry.Key}: {error.ErrorMessage}");
                }
            }

            // If we got this far, something failed, redisplay form
            ViewBag.IsStudent = korisnik.StudentskiStatus;
            ViewBag.Amount = korisnik.StudentskiStatus ? 7.00 : 10.00;
            return View(placanje);
        }
        // CODE TUNING 1
        // Uklanjanje nepotrebnog praćenja entiteta
        [NonAction]
        public async Task<IActionResult> CreateForUser1(Placanje placanje)
        {
            var email = User.Identity?.Name;

            var korisnik = await _context.Korisnik
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Email == email);

            if (korisnik == null)
                return NotFound("Korisnik nije pronađen.");

            placanje.IdKorisnika = korisnik.IdKorisnika;
            placanje.PopustPrimijenjen = korisnik.StudentskiStatus;

            double osnovnaCijena = 10.00;
            double popust = 0.00;

            if (korisnik.StudentskiStatus)
            {
                popust = osnovnaCijena * 0.30;
            }

            placanje.Iznos = osnovnaCijena - popust;

            ModelState.Remove("Iznos");

            if (ModelState.IsValid)
            {
                _context.Add(placanje);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] =
                    "Plaćanje članarine je uspješno izvršeno.";

                return RedirectToAction("Dashboard", "Home");
            }

            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    Console.WriteLine(
                        $"Greška za {entry.Key}: {error.ErrorMessage}");
                }
            }

            ViewBag.IsStudent = korisnik.StudentskiStatus;
            ViewBag.Amount = korisnik.StudentskiStatus ? 7.00 : 10.00;

            return View(placanje);
        }
        
        // CODE TUNING 2
         // Dohvatanje samo potrebnih atributa korisnika
        [NonAction]
        public async Task<IActionResult> CreateForUser2(Placanje placanje)
        {
            var email = User.Identity?.Name;

            var korisnik = await _context.Korisnik
                .AsNoTracking()
                .Where(k => k.Email == email)
                .Select(k => new
                {
                    k.IdKorisnika,
                    k.StudentskiStatus
                })
                .FirstOrDefaultAsync();

            if (korisnik == null)
                return NotFound("Korisnik nije pronađen.");

            placanje.IdKorisnika = korisnik.IdKorisnika;
            placanje.PopustPrimijenjen = korisnik.StudentskiStatus;

            double osnovnaCijena = 10.00;
            double popust = 0.00;

            if (korisnik.StudentskiStatus)
            {
                popust = osnovnaCijena * 0.30;
            }

            placanje.Iznos = osnovnaCijena - popust;

            ModelState.Remove("Iznos");

            if (ModelState.IsValid)
            {
                _context.Add(placanje);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] =
                    "Plaćanje članarine je uspješno izvršeno.";

                return RedirectToAction("Dashboard", "Home");
            }

            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    Console.WriteLine(
                        $"Greška za {entry.Key}: {error.ErrorMessage}");
                }
            }

            ViewBag.IsStudent = korisnik.StudentskiStatus;
            ViewBag.Amount = korisnik.StudentskiStatus ? 7.00 : 10.00;

            return View(placanje);
        }
        
        // CODE TUNING 3
         // Ponovna upotreba prethodno izračunate vrijednosti
        [NonAction]
        public async Task<IActionResult> CreateForUser3(Placanje placanje)
        {
            var email = User.Identity?.Name;

            var korisnik = await _context.Korisnik
                .AsNoTracking()
                .Where(k => k.Email == email)
                .Select(k => new
                {
                    k.IdKorisnika,
                    k.StudentskiStatus
                })
                .FirstOrDefaultAsync();

            if (korisnik == null)
                return NotFound("Korisnik nije pronađen.");

            placanje.IdKorisnika = korisnik.IdKorisnika;
            placanje.PopustPrimijenjen = korisnik.StudentskiStatus;

            double osnovnaCijena = 10.00;
            double popust = 0.00;

            if (korisnik.StudentskiStatus)
            {
                popust = osnovnaCijena * 0.30;
            }

            placanje.Iznos = osnovnaCijena - popust;

            ModelState.Remove("Iznos");

            if (ModelState.IsValid)
            {
                _context.Add(placanje);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] =
                    "Plaćanje članarine je uspješno izvršeno.";

                return RedirectToAction("Dashboard", "Home");
            }

            foreach (var entry in ModelState)
            {
                foreach (var error in entry.Value.Errors)
                {
                    Console.WriteLine(
                        $"Greška za {entry.Key}: {error.ErrorMessage}");
                }
            }

            ViewBag.IsStudent = korisnik.StudentskiStatus;
            ViewBag.Amount = placanje.Iznos;

            return View(placanje);
        }

        // =====================================================
        // REFAKTORING METODE CreateForUser3
        // =====================================================

        // Replace Magic Literal
        private const double OsnovnaCijenaClanarine = 10.00;
        private const double StopaStudentskogPopusta = 0.30;

        private const string PorukaKorisnikNePostoji =
            "Korisnik nije pronađen.";

        private const string PorukaUspjesnogPlacanja =
            "Plaćanje članarine je uspješno izvršeno.";

        // Replace Anonymous Type with Named Type
        private sealed record PodaciZaPlacanje(
            int IdKorisnika,
            bool StudentskiStatus
        );

        // Glavna refaktorisana metoda
        [NonAction]
        public async Task<IActionResult> CreateForUserRefaktorisano(
            Placanje placanje)
        {
            var korisnik = await DohvatiPodatkeZaPlacanjeAsync();

            if (korisnik == null)
                return NotFound(PorukaKorisnikNePostoji);

            PripremiPlacanje(placanje, korisnik);

            ModelState.Remove(nameof(Placanje.Iznos));

            if (!ModelState.IsValid)
                return PrikaziNevalidnoPlacanje(placanje);

            return await SacuvajPlacanjeAsync(placanje);
        }

        // Extract Method
        // Dohvatanje potrebnih podataka o korisniku
        private async Task<PodaciZaPlacanje?>
            DohvatiPodatkeZaPlacanjeAsync()
        {
            var email = User.Identity?.Name;

            return await _context.Korisnik
                .AsNoTracking()
                .Where(k => k.Email == email)
                .Select(k => new PodaciZaPlacanje(
                    k.IdKorisnika,
                    k.StudentskiStatus))
                .FirstOrDefaultAsync();
        }

        // Extract Method
        // Priprema podataka za placanje
        private static void PripremiPlacanje(
            Placanje placanje,
            PodaciZaPlacanje korisnik)
        {
            placanje.IdKorisnika = korisnik.IdKorisnika;
            placanje.PopustPrimijenjen = korisnik.StudentskiStatus;

            placanje.Iznos =
                IzracunajIznosClanarine(korisnik.StudentskiStatus);
        }

        // Extract Method
        // Izdvajanje poslovne logike obracuna clanarine
        private static double IzracunajIznosClanarine(
            bool studentskiStatus)
        {
            double popust = studentskiStatus
                ? OsnovnaCijenaClanarine * StopaStudentskogPopusta
                : 0.00;

            return OsnovnaCijenaClanarine - popust;
        }

        // Extract Method
        // Spremanje placanja u bazu podataka
        private async Task<IActionResult> SacuvajPlacanjeAsync(
            Placanje placanje)
        {
            _context.Add(placanje);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = PorukaUspjesnogPlacanja;

            return RedirectToAction("Dashboard", "Home");
        }

        // Extract Method
        // Obrada nevalidnog modela
        private IActionResult PrikaziNevalidnoPlacanje(
            Placanje placanje)
        {
            EvidentirajGreskePlacanja();

            ViewBag.IsStudent = placanje.PopustPrimijenjen;
            ViewBag.Amount = placanje.Iznos;

            return View(placanje);
        }

        // Replace Loop with Pipeline
        // Uklanjanje ugnijezdenih foreach petlji
        private void EvidentirajGreskePlacanja()
        {
            var greske = ModelState.SelectMany(
                entry => entry.Value.Errors.Select(
                    error => $"Greška za {entry.Key}: {error.ErrorMessage}"));

            foreach (var greska in greske)
            {
                Console.WriteLine(greska);
            }
        }

        private bool PlacanjeExists(int id)
        {
            return _context.Placanje.Any(e => e.IdPlacanja == id);
        }
    }
}