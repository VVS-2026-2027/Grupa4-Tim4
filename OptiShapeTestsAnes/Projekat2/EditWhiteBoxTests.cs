using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OptiShape.Controllers;
using OptiShape.Data;
using OptiShape.Models;
using OptiShapeTestsAnes.Helpers;

namespace OptiShapeTestsAnes.Projekat2
{
    /// <summary>
    /// VVS Projektni zadatak II - white box testovi metode StatistikeNapretkaController.Edit (POST).
    /// Oznake čvorova (N1..N20) i putanja (P1..P12) odgovaraju kontrolnom grafu iz izvještaja AnesMirvic.md.
    /// </summary>
    [TestClass]
    public class EditWhiteBoxTests
    {
        private const int IdStatistike = 1;

        private ApplicationDbContext baza = null!;
        private StatistikeNapretkaController kontroler = null!;

        [TestInitialize]
        public void Inicijalizacija()
        {
            baza = TestHelper.NovaBaza();
            TestHelper.DodajKorisnike(baza);
            baza.StatistikeNapretka.Add(NovaStatistika(TestHelper.KorisnikId));
            baza.SaveChanges();
            baza.ChangeTracker.Clear();

            kontroler = new StatistikeNapretkaController(baza, TestHelper.MockUserManager().Object);
            TestHelper.PrijaviKorisnika(kontroler, TestHelper.AdminEmail, "Administrator");
        }

        [TestCleanup]
        public void Ciscenje()
        {
            kontroler.Dispose();
            baza.Dispose();
        }

        private static StatistikeNapretka NovaStatistika(int idKorisnika, double tezina = 81, int idZapisa = IdStatistike)
            => new StatistikeNapretka
            {
                IdZapisa = idZapisa,
                Datum = new DateTime(2026, 12, 1),
                Tezina = tezina,
                KalorijskiUnos = 2200,
                IdKorisnika = idKorisnika
            };

        // White box: STATEMENT + BRANCH coverage, putanja P1 (N1 -> N2 -> KRAJ)
        // Slučaj: odluka D1 (id != IdZapisa) = TRUE -> NotFound, ništa se ne čita iz baze.
        [TestMethod]
        public async Task Edit_IdSeNePoklapa_VracaNotFound()
        {
            var rezultat = await kontroler.Edit(99, NovaStatistika(TestHelper.KorisnikId));

            Assert.IsInstanceOfType<NotFoundResult>(rezultat);
        }

        // White box: BRANCH coverage (D2 = TRUE) + LOOP coverage (vanjska i unutrašnja petlja: tačno 1 iteracija), putanja P2
        // Slučaj: korisnik ne postoji -> greška u ModelState, vraća se forma.
        [TestMethod]
        public async Task Edit_KorisnikNePostoji_VracaFormuSaJednomGreskom()
        {
            var rezultat = await kontroler.Edit(IdStatistike, NovaStatistika(999)) as ViewResult;

            Assert.IsNotNull(rezultat);
            Assert.AreEqual(1, kontroler.ModelState.ErrorCount);
            Assert.AreEqual("Korisnik nije pronađen.", kontroler.ModelState["IdKorisnika"]!.Errors[0].ErrorMessage);
            Assert.IsNotNull(kontroler.ViewData["IdKorisnika"]);
        }

        // White box: CONDITION + MC/DC coverage za uslov (A || B), A = trener == null, B = IdTrenera != trener.Id
        // Slučaj: A = TRUE (prijavljeni trener ne postoji u tabeli Korisnik) -> Forbid. Putanja P3.
        [TestMethod]
        public async Task Edit_TrenerNijeUBazi_VracaForbid()
        {
            TestHelper.PrijaviKorisnika(kontroler, "nepoznat.trener@optishape.ba", "Trener");

            var rezultat = await kontroler.Edit(IdStatistike, NovaStatistika(TestHelper.KorisnikId));

            Assert.IsInstanceOfType<ForbidResult>(rezultat);
        }

        // White box: CONDITION + MC/DC coverage, A = FALSE, B = TRUE
        // Slučaj: trener postoji, ali korisnik nije njegov -> Forbid. Putanja P4.
        [TestMethod]
        public async Task Edit_TrenerTudjegKorisnika_VracaForbid()
        {
            TestHelper.PrijaviKorisnika(kontroler, TestHelper.DrugiTrenerEmail, "Trener");

            var rezultat = await kontroler.Edit(IdStatistike, NovaStatistika(TestHelper.KorisnikId));

            Assert.IsInstanceOfType<ForbidResult>(rezultat);
        }

        // White box: CONDITION + MC/DC coverage, A = FALSE, B = FALSE; BRANCH D3 = TRUE, D5 = TRUE, D6 = TRUE
        // Slučaj: trener mijenja statistiku svog korisnika -> BMI se računa i snima. Putanja P5.
        [TestMethod]
        public async Task Edit_TrenerSvogKorisnika_RacunaBmiISnima()
        {
            TestHelper.PrijaviKorisnika(kontroler, TestHelper.TrenerEmail, "Trener");

            var rezultat = await kontroler.Edit(IdStatistike, NovaStatistika(TestHelper.KorisnikId, 81));

            Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
            Assert.AreEqual(25.0, baza.StatistikeNapretka.AsNoTracking().Single().Bmi, 0.001); // 81 / 1.8^2 = 25.00
        }

        // White box: BRANCH D3 = FALSE (nije trener), D5 = TRUE, D6 = TRUE + DATA FLOW (def visinaMetri -> use u formuli BMI)
        // Slučaj: administrator mijenja statistiku -> BMI računat iz visine korisnika. Putanja P6.
        [TestMethod]
        [DataRow(TestHelper.KorisnikId, 72.0, 22.22)]     // visina 180 cm
        [DataRow(TestHelper.DrugiKorisnikId, 60.0, 22.04)] // visina 165 cm
        public async Task Edit_Administrator_RacunaBmiPremaVisini(int idKorisnika, double tezina, double ocekivaniBmi)
        {
            var statistika = NovaStatistika(idKorisnika, tezina);

            var rezultat = await kontroler.Edit(IdStatistike, statistika);

            Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
            Assert.AreEqual(ocekivaniBmi, statistika.Bmi, 0.001);
            Assert.AreEqual("Statistika napretka je uspješno ažurirana.", kontroler.TempData["SuccessMessage"]);
        }

        // White box: BRANCH D5 = FALSE (visina <= 0) -> D6 = FALSE, petlje se izvršavaju. Putanja P7.
        // Slučaj: korisnik ima visinu 0 -> greška, BMI se ne računa (data flow: Bmi ostaje nedefinisan/0).
        [TestMethod]
        public async Task Edit_VisinaKorisnikaNula_VracaFormuSaGreskomVisine()
        {
            var statistika = NovaStatistika(TestHelper.KorisnikBezVisineId);

            var rezultat = await kontroler.Edit(IdStatistike, statistika) as ViewResult;

            Assert.IsNotNull(rezultat);
            Assert.AreEqual("Visina korisnika nije validna.", kontroler.ModelState["IdKorisnika"]!.Errors[0].ErrorMessage);
            Assert.AreEqual(0.0, statistika.Bmi);
        }

        // White box: LOOP coverage - vanjska petlja 3 iteracije (3 ključa); unutrašnja petlja: 0 iteracija (Datum bez greške),
        // 1 iteracija (Tezina) i 2 iteracije (dvije greške na IdKorisnika). Putanje P10 i P11.
        // Slučaj: validna vrijednost Datum + greška iz model bindinga (Tezina) + dvije greške na IdKorisnika.
        [TestMethod]
        public async Task Edit_ViseGresakaUModelu_PetljeProlazeKrozSveGreske()
        {
            kontroler.ModelState.SetModelValue("Datum", "2026-12-01", "2026-12-01");
            kontroler.ModelState.AddModelError("Tezina", "Težina mora biti između 30 i 200 kg.");
            kontroler.ModelState.AddModelError("IdKorisnika", "Odaberite korisnika.");

            var rezultat = await kontroler.Edit(IdStatistike, NovaStatistika(999)) as ViewResult;

            Assert.IsNotNull(rezultat);
            Assert.AreEqual(3, kontroler.ModelState.Count);
            Assert.AreEqual(3, kontroler.ModelState.ErrorCount);
        }

        // White box: BRANCH D7 (catch) + D8 = TRUE. Putanja P8.
        // Slučaj: zapis je u međuvremenu obrisan -> DbUpdateConcurrencyException, zapis ne postoji -> NotFound.
        [TestMethod]
        public async Task Edit_ZapisObrisanUMedjuvremenu_VracaNotFound()
        {
            var statistika = NovaStatistika(TestHelper.KorisnikId, 80, idZapisa: 50);

            var rezultat = await kontroler.Edit(50, statistika);

            Assert.IsInstanceOfType<NotFoundResult>(rezultat);
        }

        // White box: BRANCH D8 = FALSE (throw;) - putanja P9.
        // Slučaj: konkurentna izmjena postojećeg zapisa -> izuzetak se prosljeđuje dalje.
        // Zamjenski objekat: kontekst koji pri snimanju uvijek baca DbUpdateConcurrencyException.
        [TestMethod]
        public async Task Edit_KonkurentnaIzmjenaPostojecegZapisa_BacaIzuzetak()
        {
            var naziv = Guid.NewGuid().ToString();
            using (var priprema = new ApplicationDbContext(Opcije(naziv)))
            {
                TestHelper.DodajKorisnike(priprema);
                priprema.StatistikeNapretka.Add(NovaStatistika(TestHelper.KorisnikId));
                priprema.SaveChanges();
            }
            using var konfliktnaBaza = new KonfliktnaBaza(naziv);
            using var konfliktniKontroler = new StatistikeNapretkaController(konfliktnaBaza, TestHelper.MockUserManager().Object);
            TestHelper.PrijaviKorisnika(konfliktniKontroler, TestHelper.AdminEmail, "Administrator");

            await Assert.ThrowsExactlyAsync<DbUpdateConcurrencyException>(
                () => konfliktniKontroler.Edit(IdStatistike, NovaStatistika(TestHelper.KorisnikId)));
        }

        // White box (dopuna): REGRESIJSKO testiranje putanja P1-P7 nad svim verzijama nakon code tuninga i refaktoringa.
        // Slučaj: Edit2, Edit3, Edit4 i EditRefaktorisano moraju dati isti rezultat, BMI i broj grešaka kao originalni Edit.
        [TestMethod]
        [DataRow("Edit2")]
        [DataRow("Edit3")]
        [DataRow("Edit4")]
        [DataRow("EditRefaktorisano")]
        public async Task SveVerzije_IstiRezultatKaoOriginal(string verzija)
        {
            var ocekivano = await Pokreni(null);
            var dobijeno = await Pokreni(verzija);

            CollectionAssert.AreEqual(ocekivano, dobijeno);
        }

        // Pokreće 6 karakterističnih scenarija nad originalom (verzija == null) ili nad datom verzijom.
        private static async Task<List<string>> Pokreni(string? verzija)
        {
            var scenariji = new (string Email, string Uloga, int Id, int IdKorisnika, double Tezina)[]
            {
                (TestHelper.AdminEmail, "Administrator", 99, TestHelper.KorisnikId, 80),
                (TestHelper.AdminEmail, "Administrator", IdStatistike, 999, 80),
                ("nepoznat@optishape.ba", "Trener", IdStatistike, TestHelper.KorisnikId, 80),
                (TestHelper.DrugiTrenerEmail, "Trener", IdStatistike, TestHelper.KorisnikId, 80),
                (TestHelper.TrenerEmail, "Trener", IdStatistike, TestHelper.KorisnikId, 81),
                (TestHelper.AdminEmail, "Administrator", IdStatistike, TestHelper.KorisnikBezVisineId, 80),
            };

            var rezultati = new List<string>();
            foreach (var s in scenariji)
            {
                using var db = TestHelper.NovaBaza();
                TestHelper.DodajKorisnike(db);
                db.StatistikeNapretka.Add(NovaStatistika(TestHelper.KorisnikId));
                db.SaveChanges();
                db.ChangeTracker.Clear();

                using var k = new StatistikeNapretkaController(db, TestHelper.MockUserManager().Object);
                TestHelper.PrijaviKorisnika(k, s.Email, s.Uloga);
                var stat = NovaStatistika(s.IdKorisnika, s.Tezina);

                var r = await PozoviVerziju(k, verzija, s.Id, stat);
                rezultati.Add($"{r.GetType().Name}|{stat.Bmi}|{k.ModelState.ErrorCount}");
            }
            return rezultati;
        }

        internal static Task<IActionResult> PozoviVerziju(StatistikeNapretkaController k, string? verzija, int id, StatistikeNapretka s)
            => verzija switch
            {
                null => k.Edit(id, s),
                "Edit1" => k.Edit1(id, s),
                "Edit2" => k.Edit2(id, s),
                "Edit3" => k.Edit3(id, s),
                "Edit4" => k.Edit4(id, s),
                "EditRefaktorisano" => k.EditRefaktorisano(id, s),
                _ => throw new ArgumentException(verzija)
            };

        private static DbContextOptions<ApplicationDbContext> Opcije(string naziv)
            => new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(naziv).Options;

        /// <summary>Kontekst nad istom InMemory bazom koji simulira konkurentnu izmjenu pri snimanju.</summary>
        private sealed class KonfliktnaBaza : ApplicationDbContext
        {
            public KonfliktnaBaza(string naziv) : base(Opcije(naziv)) { }

            public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
                => throw new DbUpdateConcurrencyException("Simulirana konkurentna izmjena.");
        }
    }
}
