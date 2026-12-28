using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OptiShape.Controllers;
using OptiShape.Data;
using OptiShape.Models;
using System.Security.Claims;

namespace OptiShapeTestsAzra.Projekat2
{
    [TestClass]
    public partial class CreateForUserWhiteBoxTests
    {
        private ApplicationDbContext _context = null!;
        private PlacanjeController _controller = null!;

        private const string Email = "azra@test.com";

        [TestInitialize]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _controller = new PlacanjeController(_context);

            PostaviKorisnika(Email);
        }

        private void PostaviKorisnika(string? email)
        {
            var httpContext = new DefaultHttpContext();

            if (email != null)
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, email),
                    new Claim(ClaimTypes.Role, "Korisnik")
                };

                var identity = new ClaimsIdentity(claims, "TestAuth");
                httpContext.User = new ClaimsPrincipal(identity);
            }
            else
            {
                httpContext.User = new ClaimsPrincipal();
            }

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };

            _controller.TempData = new TempDataDictionary(
                httpContext, new TestTempDataProvider());
        }

        private void DodajKorisnika(bool student)
        {
            var korisnik = new Korisnik
            {
                IdKorisnika = 1,
                Ime = "Azra",
                Prezime = "Niksic",
                Email = Email,
                Sifra = "Test123!",
                DatumRodjenja = new DateTime(2003, 1, 1),
                Visina = 180,
                Tezina = 70,
                Spol = (Spol)0,
                Cilj = (Cilj)0,
                StudentskiStatus = student,
                BrojTelefona = "061123456"
            };

            _context.Korisnik.Add(korisnik);
            _context.SaveChanges();
        }

        private Placanje KreirajPlacanje()
        {
            return new Placanje
            {
                DatumPlacanja = new DateTime(2026, 12, 20),
                NacinPlacanja = NacinPlacanja.KARTICA,
                Iznos = 10.00
            };
        }

        // TC-01: Branch coverage i Basis path testing (P1)
        // Korisnik postoji u identitetu, ali nije pronađen u bazi.
        [TestMethod]
        public async Task CreateForUser_KorisnikNePostoji_VracaNotFound()
        {
            var placanje = KreirajPlacanje();

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsInstanceOfType<NotFoundObjectResult>(rezultat);
            Assert.AreEqual(0, _context.Placanje.Count());
        }

        // TC-02: Condition coverage i Basis path testing (P2)
        // Identitet korisnika je null.
        [TestMethod]
        public async Task CreateForUser_IdentitetNull_VracaNotFound()
        {
            PostaviKorisnika(null);

            var placanje = KreirajPlacanje();

            Assert.IsNull(_controller.User.Identity);

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsInstanceOfType<NotFoundObjectResult>(rezultat);
            Assert.AreEqual(0, _context.Placanje.Count());
        }

        // TC-03: Statement coverage, Branch coverage i Basis path (P3)
        // Student ostvaruje popust od 30% i plaća 7 KM.
        [TestMethod]
        public async Task CreateForUser_Student_IznosSedam()
        {
            DodajKorisnika(true);
            var placanje = KreirajPlacanje();

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

            var redirect = (RedirectToActionResult)rezultat;

            Assert.AreEqual("Dashboard", redirect.ActionName);
            Assert.AreEqual("Home", redirect.ControllerName);

            var sacuvano = _context.Placanje.AsNoTracking().Single();

            Assert.AreEqual(7.00, sacuvano.Iznos, 0.001);
            Assert.IsTrue(sacuvano.PopustPrimijenjen);
            Assert.AreEqual(1, sacuvano.IdKorisnika);
            Assert.IsNotNull(_controller.TempData["SuccessMessage"]);
        }

        // TC-04: Branch coverage i Basis path testing (P4)
        // Korisnik bez studentskog statusa plaća punu cijenu.
        [TestMethod]
        public async Task CreateForUser_NijeStudent_IznosDeset()
        {
            DodajKorisnika(false);
            var placanje = KreirajPlacanje();

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

            var sacuvano = _context.Placanje.AsNoTracking().Single();

            Assert.AreEqual(10.00, sacuvano.Iznos, 0.001);
            Assert.IsFalse(sacuvano.PopustPrimijenjen);
            Assert.AreEqual(1, sacuvano.IdKorisnika);
        }

        // TC-05: Branch coverage, Loop testing i Basis path (P5)
        // Student ima nevalidan model sa jednom greškom.
        [TestMethod]
        public async Task CreateForUser_StudentNevalidanModel_VracaView()
        {
            DodajKorisnika(true);
            var placanje = KreirajPlacanje();

            _controller.ModelState.AddModelError(
                "DatumPlacanja", "Neispravan datum");

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsInstanceOfType<ViewResult>(rezultat);

            var view = (ViewResult)rezultat;

            Assert.AreSame(placanje, view.Model);
            Assert.IsTrue((bool)_controller.ViewBag.IsStudent);
            Assert.AreEqual(7.00, (double)_controller.ViewBag.Amount, 0.001);
            Assert.AreEqual(0, _context.Placanje.Count());
        }

        // TC-06: Branch coverage, Loop testing i Basis path (P6)
        // Korisnik bez studentskog statusa ima nevalidan model.
        [TestMethod]
        public async Task CreateForUser_NijeStudentNevalidanModel_VracaView()
        {
            DodajKorisnika(false);
            var placanje = KreirajPlacanje();

            _controller.ModelState.AddModelError(
                "DatumPlacanja", "Neispravan datum");

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsInstanceOfType<ViewResult>(rezultat);
            Assert.IsFalse((bool)_controller.ViewBag.IsStudent);
            Assert.AreEqual(10.00, (double)_controller.ViewBag.Amount, 0.001);
            Assert.AreEqual(0, _context.Placanje.Count());
        }

        // TC-07: Loop testing i Basis path testing (P7)
        // Vanjska petlja ima dvije iteracije.
        // Prvi unos nema grešaka, drugi ima jednu grešku.
        [TestMethod]
        public async Task CreateForUser_ViseUnosa_VracaView()
        {
            DodajKorisnika(false);
            var placanje = KreirajPlacanje();

            _controller.ModelState.SetModelValue(
                "DatumPlacanja", "20.12.2026", "20.12.2026");

            _controller.ModelState.MarkFieldValid("DatumPlacanja");

            _controller.ModelState.AddModelError(
                "NacinPlacanja", "Neispravan način plaćanja");

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsInstanceOfType<ViewResult>(rezultat);
            Assert.AreEqual(2, _controller.ModelState.Count);
            Assert.AreEqual(1, _controller.ModelState.ErrorCount);
            Assert.AreEqual(0, _context.Placanje.Count());
        }

        // TC-08: Loop testing i Basis path testing (P8)
        // Unutrašnja petlja ima dvije iteracije za isto polje.
        [TestMethod]
        public async Task CreateForUser_DvijeGreskeNaIstomPolju_VracaView()
        {
            DodajKorisnika(false);
            var placanje = KreirajPlacanje();

            _controller.ModelState.AddModelError(
                "DatumPlacanja", "Datum nije validan");

            _controller.ModelState.AddModelError(
                "DatumPlacanja", "Datum je izvan dozvoljenog raspona");

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsInstanceOfType<ViewResult>(rezultat);
            Assert.AreEqual(1, _controller.ModelState.Count);
            Assert.AreEqual(2, _controller.ModelState.ErrorCount);
            Assert.AreEqual(0, _context.Placanje.Count());
        }

        // TC-09: Statement coverage i Data flow testing
        // Provjera da metoda prepisuje proizvoljno uneseni iznos.
        [TestMethod]
        public async Task CreateForUser_PogresanIznos_PostavljaIspravanIznos()
        {
            DodajKorisnika(false);
            var placanje = KreirajPlacanje();

            placanje.Iznos = 0.01;

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

            var sacuvano = _context.Placanje.AsNoTracking().Single();

            Assert.AreEqual(10.00, sacuvano.Iznos, 0.001);
            Assert.IsFalse(sacuvano.PopustPrimijenjen);
        }

        // TC-10: Statement coverage i Branch coverage
        // Jedina greška odnosi se na Iznos koji metoda sama određuje.
        [TestMethod]
        public async Task CreateForUser_GreskaIznosa_UklanjaGreskuISprema()
        {
            DodajKorisnika(true);
            var placanje = KreirajPlacanje();

            _controller.ModelState.AddModelError(
                "Iznos", "Neispravan iznos");

            Assert.IsFalse(_controller.ModelState.IsValid);

            var rezultat = await _controller.CreateForUser(placanje);

            Assert.IsTrue(_controller.ModelState.IsValid);
            Assert.IsFalse(_controller.ModelState.ContainsKey("Iznos"));
            Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

            var sacuvano = _context.Placanje.AsNoTracking().Single();

            Assert.AreEqual(7.00, sacuvano.Iznos, 0.001);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
            _controller.Dispose();
        }

        private class TestTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(
                HttpContext context)
            {
                return new Dictionary<string, object>();
            }

            public void SaveTempData(
                HttpContext context,
                IDictionary<string, object> values)
            {
            }
        }
    }
}