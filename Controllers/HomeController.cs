using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OptiShape.Data;
using OptiShape.Models;
using System.Diagnostics;
using System.Net;
using System.Net.Mail;

namespace OptiShape.Controllers
{
    public class TrenerViewModel
    {
        public Korisnik Trener { get; set; }
        public int BrojKorisnika { get; set; }
    }

    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _logger = logger;
            _db = db;
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [Authorize]
        public IActionResult Dashboard()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [Authorize]
        public IActionResult StudentApplication()
        {
            return View();
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> SendStudentRequest(string emailTo)
        {
            try
            {
                var userName = User.Identity?.Name;
                _logger.LogInformation($"Sending student application email for user: {userName}");

                // Get the user's email from the Korisnik table
                var korisnik = await _db.Korisnik.FirstOrDefaultAsync(k => k.Email == userName);

                if (korisnik == null)
                {
                    TempData["Error"] = "Korisnik nije pronađen u bazi podataka.";
                    return RedirectToAction("StudentApplication");
                }

                var fromAddress = new MailAddress("ooooaadd1@gmail.com", "OptiShape App");
                // Use the user's email from the database instead of the entered one
                var toAddress = new MailAddress(korisnik.Email, korisnik.Ime + " " + korisnik.Prezime);

                var smtp = new SmtpClient
                {
                    Host = "smtp.gmail.com",
                    Port = 587,
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential("ooooaadd1@gmail.com", "xtkc ssht bihg mxzz")
                };

                using (var message = new MailMessage(fromAddress, toAddress)
                {
                    Subject = "Zahtjev za studentski status",
                    Body = $"<h3>Zahtjev za studentski status</h3>" +
                           $"<p><strong>Korisnik:</strong> {korisnik.Ime} {korisnik.Prezime}</p>" +
                           $"<p>Korisnik je podnio zahtjev za studentski status putem OptiShape aplikacije.</p>" +
                           $"<p>Datum i vrijeme zahtjeva: {DateTime.Now}</p>",
                    IsBodyHtml = true
                })
                {
                    await Task.Run(() => smtp.Send(message));
                    _logger.LogInformation("Email successfully sent to {0}", toAddress.Address);
                    TempData["Success"] = "Zahtjev je uspješno poslan. Očekujte odgovor na vaš email u narednih nekoliko dana.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send email: {ex.Message}");
                TempData["Error"] = $"Greška prilikom slanja zahtjeva: {ex.Message}";
            }

            return RedirectToAction("StudentApplication");
        }


        [Authorize]
        public async Task<IActionResult> IzborTrenera1()
        {
            var userEmail = User.Identity?.Name;
            var korisnik = await _db.Korisnik.FirstOrDefaultAsync(k => k.Email == userEmail);

            if (korisnik == null || korisnik.IdTrenera != null || User.IsInRole("Administrator") || User.IsInRole("Trener"))
            {
                return RedirectToAction("Dashboard");
            }

            var korisnikovCilj = korisnik.Cilj;

            // Dohvati sve Identity korisnike s rolom "Trener"
            var sviIdentityKorisnici = _userManager.Users.ToList();
            var treneriEmails = new List<string>();

            foreach (var identityUser in sviIdentityKorisnici)
            {
                var roles = await _userManager.GetRolesAsync(identityUser);
                if (roles.Contains("Trener"))
                {
                    treneriEmails.Add(identityUser.Email);
                }
            }

            // Pronađi trenere iz baze s istim ciljem
            var treneri = await _db.Korisnik
                .Where(k => treneriEmails.Contains(k.Email) && k.Cilj == korisnikovCilj)
                .ToListAsync();

            // Pripremi ViewModel s brojem korisnika po treneru
            var trenerVMs = treneri.Select(trener => new TrenerViewModel
            {
                Trener = trener,
                BrojKorisnika = _db.Korisnik.Count(k => k.IdTrenera == trener.IdKorisnika)
            }).ToList();

            return View(trenerVMs);
        }


        [Authorize]
        public async Task<IActionResult> IzborTrenera()
        {
            var userEmail = User.Identity?.Name;

            if (string.IsNullOrEmpty(userEmail))
                return RedirectToAction("Login", "Account");

            var korisnik = await _db.Korisnik
                .FirstOrDefaultAsync(k => k.Email == userEmail);

            if (korisnik == null)
                return NotFound();

            if (korisnik.IdTrenera != null)
                return RedirectToAction("Dashboard");

            if (User.IsInRole("Administrator") ||
                User.IsInRole("Trener"))
                return RedirectToAction("Dashboard");

            // ISPRAVLJENO za enum Cilj
            if (korisnik.Cilj == default)
            {
                TempData["Error"] = "Prvo morate definisati svoj cilj.";
                return RedirectToAction("Dashboard");
            }

            const int maksimalanBrojKorisnika = 10;

            var sviIdentityKorisnici = await _userManager.Users.ToListAsync();
            var treneriEmails = new List<string>();

            foreach (var identityUser in sviIdentityKorisnici)
            {
                if (string.IsNullOrWhiteSpace(identityUser.Email))
                    continue;

                var roles = await _userManager.GetRolesAsync(identityUser);

                foreach (var role in roles)
                {
                    if (role == "Trener")
                    {
                        treneriEmails.Add(identityUser.Email);
                        break;
                    }
                }
            }

            var treneri = await _db.Korisnik
                .Where(k => treneriEmails.Contains(k.Email))
                .ToListAsync();

            var trenerVMs = new List<TrenerViewModel>();

            foreach (var trener in treneri)
            {
                if (trener.IdKorisnika == korisnik.IdKorisnika)
                    continue;

                // ISPRAVLJENO za enum Cilj
                if (trener.Cilj == default)
                    continue;

                // ISPRAVLJENO za enum Cilj
                if (trener.Cilj != korisnik.Cilj)
                    continue;

                int brojKorisnika = await _db.Korisnik
                    .CountAsync(k => k.IdTrenera == trener.IdKorisnika);

                if (brojKorisnika >= maksimalanBrojKorisnika)
                    continue;

                int slobodnaMjesta =
                    maksimalanBrojKorisnika - brojKorisnika;

                double ocjena = 100.0;

                ocjena -= brojKorisnika * 5.0;

                ocjena += slobodnaMjesta * 2.0;

                if (brojKorisnika == 0)
                    ocjena += 10;

                if (brojKorisnika >= 7)
                    ocjena -= 15;

                if (slobodnaMjesta <= 2)
                    ocjena -= 10;

                if (ocjena < 0)
                    ocjena = 0;

                if (ocjena > 100)
                    ocjena = 100;

                trenerVMs.Add(new TrenerViewModel
                {
                    Trener = trener,
                    BrojKorisnika = brojKorisnika
                });
            }

            if (trenerVMs.Count == 0)
            {
                TempData["Error"] =
                    "Trenutno nema dostupnih trenera za vaš cilj.";
                return RedirectToAction("Dashboard");
            }

            trenerVMs = trenerVMs
                .OrderBy(t => t.BrojKorisnika)
                .ThenBy(t => t.Trener.Ime)
                .ToList();

            return View(trenerVMs);
        }

        // ============================================================
        // TEHNIKA 1: Eliminacija mrtvog koda (Dead Code Elimination)
        // Uklonjen nekorišteni izračun varijable 'ocjena' unutar petlje
        // ============================================================
        [Authorize]
        public async Task<IActionResult> IzborTrenera2()
        {
            var userEmail = User.Identity?.Name;
            if (string.IsNullOrEmpty(userEmail))
                return RedirectToAction("Login", "Account");

            var korisnik = await _db.Korisnik.FirstOrDefaultAsync(k => k.Email == userEmail);
            if (korisnik == null)
                return NotFound();

            if (korisnik.IdTrenera != null || User.IsInRole("Administrator") || User.IsInRole("Trener"))
                return RedirectToAction("Dashboard");

            if (korisnik.Cilj == default)
            {
                TempData["Error"] = "Prvo morate definisati svoj cilj.";
                return RedirectToAction("Dashboard");
            }

            const int maksimalanBrojKorisnika = 10;
            var sviIdentityKorisnici = await _userManager.Users.ToListAsync();
            var treneriEmails = new List<string>();

            foreach (var identityUser in sviIdentityKorisnici)
            {
                if (string.IsNullOrWhiteSpace(identityUser.Email))
                    continue;

                var roles = await _userManager.GetRolesAsync(identityUser);
                if (roles.Contains("Trener"))
                    treneriEmails.Add(identityUser.Email);
            }

            var treneri = await _db.Korisnik
                .Where(k => treneriEmails.Contains(k.Email))
                .ToListAsync();

            var trenerVMs = new List<TrenerViewModel>();

            foreach (var trener in treneri)
            {
                if (trener.IdKorisnika == korisnik.IdKorisnika || trener.Cilj == default || trener.Cilj != korisnik.Cilj)
                    continue;

                int brojKorisnika = await _db.Korisnik.CountAsync(k => k.IdTrenera == trener.IdKorisnika);
                if (brojKorisnika >= maksimalanBrojKorisnika)
                    continue;

                trenerVMs.Add(new TrenerViewModel { Trener = trener, BrojKorisnika = brojKorisnika });
            }

            if (trenerVMs.Count == 0)
            {
                TempData["Error"] = "Trenutno nema dostupnih trenera za vaš cilj.";
                return RedirectToAction("Dashboard");
            }

            return View(trenerVMs.OrderBy(t => t.BrojKorisnika).ThenBy(t => t.Trener.Ime).ToList());
        }

        // ============================================================
        // TEHNIKA 2: Eliminacija N+1 upita (GroupBy u Dictionary)
        // ============================================================
        [Authorize]
        public async Task<IActionResult> IzborTrenera3()
        {
            var userEmail = User.Identity?.Name;
            if (string.IsNullOrEmpty(userEmail))
                return RedirectToAction("Login", "Account");

            var korisnik = await _db.Korisnik.FirstOrDefaultAsync(k => k.Email == userEmail);
            if (korisnik == null)
                return NotFound();

            if (korisnik.IdTrenera != null || User.IsInRole("Administrator") || User.IsInRole("Trener"))
                return RedirectToAction("Dashboard");

            if (korisnik.Cilj == default)
            {
                TempData["Error"] = "Prvo morate definisati svoj cilj.";
                return RedirectToAction("Dashboard");
            }

            const int maksimalanBrojKorisnika = 10;
            var sviIdentityKorisnici = await _userManager.Users.ToListAsync();
            var treneriEmails = new List<string>();

            foreach (var identityUser in sviIdentityKorisnici)
            {
                if (string.IsNullOrWhiteSpace(identityUser.Email))
                    continue;

                var roles = await _userManager.GetRolesAsync(identityUser);
                if (roles.Contains("Trener"))
                    treneriEmails.Add(identityUser.Email);
            }

            var treneri = await _db.Korisnik
                .Where(k => treneriEmails.Contains(k.Email) &&
                            k.IdKorisnika != korisnik.IdKorisnika &&
                            k.Cilj == korisnik.Cilj)
                .ToListAsync();

            var trenerIds = treneri.Select(t => t.IdKorisnika).ToList();

            var brojKorisnikaPoTreneru = await _db.Korisnik
                .Where(k => k.IdTrenera != null && trenerIds.Contains(k.IdTrenera.Value))
                .GroupBy(k => k.IdTrenera!.Value)
                .Select(g => new { TrenerId = g.Key, Broj = g.Count() })
                .ToDictionaryAsync(x => x.TrenerId, x => x.Broj);

            var trenerVMs = new List<TrenerViewModel>();

            foreach (var trener in treneri)
            {
                int brojKorisnika = brojKorisnikaPoTreneru.GetValueOrDefault(trener.IdKorisnika, 0);
                if (brojKorisnika >= maksimalanBrojKorisnika)
                    continue;

                trenerVMs.Add(new TrenerViewModel { Trener = trener, BrojKorisnika = brojKorisnika });
            }

            if (trenerVMs.Count == 0)
            {
                TempData["Error"] = "Trenutno nema dostupnih trenera za vaš cilj.";
                return RedirectToAction("Dashboard");
            }

            return View(trenerVMs.OrderBy(t => t.BrojKorisnika).ThenBy(t => t.Trener.Ime).ToList());
        }

        // ============================================================
        // TEHNIKA 3: AsNoTracking() + HashSet<string> + pred-alokacija
        // ============================================================
        [Authorize]
        public async Task<IActionResult> IzborTrenera4()
        {
            var userEmail = User.Identity?.Name;
            if (string.IsNullOrEmpty(userEmail))
                return RedirectToAction("Login", "Account");

            var korisnik = await _db.Korisnik
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Email == userEmail);
            if (korisnik == null)
                return NotFound();

            if (korisnik.IdTrenera != null || User.IsInRole("Administrator") || User.IsInRole("Trener"))
                return RedirectToAction("Dashboard");

            if (korisnik.Cilj == default)
            {
                TempData["Error"] = "Prvo morate definisati svoj cilj.";
                return RedirectToAction("Dashboard");
            }

            const int maksimalanBrojKorisnika = 10;
            var sviIdentityKorisnici = await _userManager.Users.AsNoTracking().ToListAsync();
            var treneriEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var identityUser in sviIdentityKorisnici)
            {
                if (string.IsNullOrWhiteSpace(identityUser.Email))
                    continue;

                var roles = await _userManager.GetRolesAsync(identityUser);
                if (roles.Contains("Trener"))
                    treneriEmails.Add(identityUser.Email);
            }

            var treneri = await _db.Korisnik
                .AsNoTracking()
                .Where(k => treneriEmails.Contains(k.Email) &&
                            k.IdKorisnika != korisnik.IdKorisnika &&
                            k.Cilj == korisnik.Cilj)
                .ToListAsync();

            var trenerIds = treneri.Select(t => t.IdKorisnika).ToHashSet();

            var brojKorisnikaPoTreneru = await _db.Korisnik
                .AsNoTracking()
                .Where(k => k.IdTrenera != null && trenerIds.Contains(k.IdTrenera.Value))
                .GroupBy(k => k.IdTrenera!.Value)
                .Select(g => new { TrenerId = g.Key, Broj = g.Count() })
                .ToDictionaryAsync(x => x.TrenerId, x => x.Broj);

            var trenerVMs = new List<TrenerViewModel>(treneri.Count);

            foreach (var trener in treneri)
            {
                int brojKorisnika = brojKorisnikaPoTreneru.GetValueOrDefault(trener.IdKorisnika, 0);
                if (brojKorisnika < maksimalanBrojKorisnika)
                {
                    trenerVMs.Add(new TrenerViewModel { Trener = trener, BrojKorisnika = brojKorisnika });
                }
            }

            if (trenerVMs.Count == 0)
            {
                TempData["Error"] = "Trenutno nema dostupnih trenera za vaš cilj.";
                return RedirectToAction("Dashboard");
            }

            return View(trenerVMs.OrderBy(t => t.BrojKorisnika).ThenBy(t => t.Trener.Ime).ToList());
        }

        // ============================================================
        // FAZA 4: Refaktoring (na bazi najbrže verzije IzborTrenera4)
        // Primijenjene tehnike:
        //  1. Replace Magic Literal (konstante)
        //  2. Extract Method (helper metode)
        //  3. Decompose Conditional (čitljiv uslov prava pristupa)
        //  4. Eliminate Duplicate Code
        //  5. Replace Loop with LINQ
        // ============================================================
        private const int MaksimalanBrojKorisnika = 10;
        private const string UlogaAdministrator = "Administrator";
        private const string UlogaTrener = "Trener";
        private const string PorukaNemaCilj = "Prvo morate definisati svoj cilj.";
        private const string PorukaNemaTrenera = "Trenutno nema dostupnih trenera za vaš cilj.";

        [Authorize]
        public async Task<IActionResult> IzborTreneraRefaktorisano()
        {
            var userEmail = User.Identity?.Name;
            if (string.IsNullOrEmpty(userEmail))
                return RedirectToAction("Login", "Account");

            var korisnik = await _db.Korisnik
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Email == userEmail);

            if (korisnik == null)
                return NotFound();

            if (KorisnikNemaPravoNaIzborTrenera(korisnik))
                return RedirectToAction("Dashboard");

            if (korisnik.Cilj == default)
            {
                TempData["Error"] = PorukaNemaCilj;
                return RedirectToAction("Dashboard");
            }

            var treneriEmails = await DohvatiEmailoveTreneraAsync();
            var treneri = await DohvatiKandidateTreneraAsync(treneriEmails, korisnik);
            var brojKlijenataPoTreneru = await DohvatiBrojKlijenataPoTreneruAsync(treneri);
            var trenerVMs = KreirajSortiranuListuTrenera(treneri, brojKlijenataPoTreneru);

            if (trenerVMs.Count == 0)
            {
                TempData["Error"] = PorukaNemaTrenera;
                return RedirectToAction("Dashboard");
            }

            return View(trenerVMs);
        }

        private bool KorisnikNemaPravoNaIzborTrenera(Korisnik korisnik)
        {
            return korisnik.IdTrenera != null
                || User.IsInRole(UlogaAdministrator)
                || User.IsInRole(UlogaTrener);
        }

        private async Task<HashSet<string>> DohvatiEmailoveTreneraAsync()
        {
            var sviIdentityKorisnici = await _userManager.Users.AsNoTracking().ToListAsync();
            var treneriEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var identityUser in sviIdentityKorisnici)
            {
                if (string.IsNullOrWhiteSpace(identityUser.Email))
                    continue;

                var roles = await _userManager.GetRolesAsync(identityUser);
                if (roles.Contains(UlogaTrener))
                    treneriEmails.Add(identityUser.Email);
            }

            return treneriEmails;
        }

        private async Task<List<Korisnik>> DohvatiKandidateTreneraAsync(
            HashSet<string> treneriEmails,
            Korisnik korisnik)
        {
            return await _db.Korisnik
                .AsNoTracking()
                .Where(k => treneriEmails.Contains(k.Email) &&
                            k.IdKorisnika != korisnik.IdKorisnika &&
                            k.Cilj == korisnik.Cilj)
                .ToListAsync();
        }

        private async Task<Dictionary<int, int>> DohvatiBrojKlijenataPoTreneruAsync(List<Korisnik> treneri)
        {
            var trenerIds = treneri.Select(t => t.IdKorisnika).ToHashSet();

            return await _db.Korisnik
                .AsNoTracking()
                .Where(k => k.IdTrenera != null && trenerIds.Contains(k.IdTrenera.Value))
                .GroupBy(k => k.IdTrenera!.Value)
                .Select(g => new { TrenerId = g.Key, Broj = g.Count() })
                .ToDictionaryAsync(x => x.TrenerId, x => x.Broj);
        }

        private static List<TrenerViewModel> KreirajSortiranuListuTrenera(
            List<Korisnik> treneri,
            Dictionary<int, int> brojKlijenataPoTreneru)
        {
            return treneri
                .Select(t => new TrenerViewModel
                {
                    Trener = t,
                    BrojKorisnika = brojKlijenataPoTreneru.GetValueOrDefault(t.IdKorisnika, 0)
                })
                .Where(vm => vm.BrojKorisnika < MaksimalanBrojKorisnika)
                .OrderBy(vm => vm.BrojKorisnika)
                .ThenBy(vm => vm.Trener.Ime)
                .ToList();
        }
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> OdaberiTrenera(int trenerId)
        {
            var userEmail = User.Identity?.Name;
            var korisnik = await _db.Korisnik.FirstOrDefaultAsync(k => k.Email == userEmail);

            if (korisnik == null || korisnik.IdTrenera != null)
            {
                return RedirectToAction("Dashboard");
            }

            var trener = await _db.Korisnik.FirstOrDefaultAsync(k => k.IdKorisnika == trenerId);
            if (trener == null)
            {
                TempData["Error"] = "Odabrani trener ne postoji.";
                return RedirectToAction("IzborTrenera");
            }

            korisnik.IdTrenera = trenerId;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Uspješno ste odabrali trenera!";
            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> GuestDashboard()
        {
            try
            {
                // Get trainers directly with a single efficient query
                var trenerVMs = await GetTrainersOptimized();

                // Set TempData message to inform the user they're in guest mode
                TempData["GuestMode"] = "Pregledavate aplikaciju u gost načinu rada. Neke funkcionalnosti nisu dostupne za goste.";

                return View(trenerVMs);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error loading guest dashboard: {ex.Message}");

                // Return the view with an empty list if there's an error
                TempData["Error"] = "Došlo je do greške prilikom učitavanja podataka o trenerima.";
                return View(new List<TrenerViewModel>());
            }
        }

        private async Task<List<TrenerViewModel>> GetTrainersOptimized()
        {
            // Get trainers and their client counts in a single efficient query
            var trenerData = await (
                from k in _db.Korisnik
                join u in _userManager.Users on k.Email equals u.Email
                join ur in _db.UserRoles on u.Id equals ur.UserId
                join r in _db.Roles on ur.RoleId equals r.Id
                where r.Name == "Trener"
                select new
                {
                    Trener = k,
                    // Use left join logic to count clients
                    ClientCount = _db.Korisnik.Count(client => client.IdTrenera == k.IdKorisnika)
                }
            ).ToListAsync();

            // Convert to view model
            return trenerData.Select(td => new TrenerViewModel
            {
                Trener = td.Trener,
                BrojKorisnika = td.ClientCount
            }).ToList();
        }
    }

}
