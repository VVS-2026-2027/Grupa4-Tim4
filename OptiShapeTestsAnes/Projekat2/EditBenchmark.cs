using System.Diagnostics;
using OptiShape.Controllers;
using OptiShape.Models;
using OptiShapeTestsAnes.Helpers;

namespace OptiShapeTestsAnes.Projekat2
{
    /// <summary>
    /// VVS Projektni zadatak II - mjerenje vremena i alocirane memorije za Edit1..Edit4 i EditRefaktorisano.
    /// Pokretanje: Test Explorer -> desni klik na Edit_MjerenjePerformansi -> Run.
    /// Rezultati: Test Explorer -> klik na test -> "Open additional output for this result"
    /// (i fajl benchmark_edit.txt u izlaznom folderu testova).
    /// </summary>
    [TestClass]
    public class EditBenchmark
    {
        private const int Zagrijavanje = 500;
        private const int BrojKrugova = 3;
        private const int BrojIteracija = 5000;

        public TestContext TestContext { get; set; } = null!;

        [TestMethod]
        [TestCategory("Benchmark")]
        [DoNotParallelize]
        public async Task Edit_MjerenjePerformansi()
        {
            var verzije = new[] { "Edit1", "Edit2", "Edit3", "Edit4", "EditRefaktorisano" };
            var izvjestaj = new List<string>
            {
                $"Broj iteracija: {BrojIteracija} x {BrojKrugova} kruga, prosjek (svaka iteracija = 3 scenarija: trener-uspjeh, admin-uspjeh, nevalidna visina)",
                "Verzija | Ukupno (ms) | ms/iter | KB/iter"
            };

            using var baza = TestHelper.NovaBaza();
            TestHelper.DodajKorisnike(baza);
            baza.StatistikeNapretka.Add(new StatistikeNapretka
            {
                IdZapisa = 1, Datum = new DateTime(2026, 12, 1), Tezina = 80, KalorijskiUnos = 2200, IdKorisnika = TestHelper.KorisnikId
            });
            baza.SaveChanges();
            baza.ChangeTracker.Clear();

            var stariIzlaz = Console.Out;
            Console.SetOut(TextWriter.Null); // ispis grešaka se odbacuje, ne usporava test runner
            var vrijeme = verzije.ToDictionary(v => v, _ => 0.0);
            var memorija = verzije.ToDictionary(v => v, _ => 0.0);
            try
            {
                // Zagrijavanje SVIH verzija prije mjerenja (JIT, EF keš upita) da prva verzija ne bude u nepovoljnom položaju
                foreach (var verzija in verzije)
                    await Izvrsi(baza, verzija, Zagrijavanje);

                // Više krugova, u svakom krugu se mjere sve verzije -> prosjek po krugovima
                for (var krug = 0; krug < BrojKrugova; krug++)
                {
                    foreach (var verzija in verzije)
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                        GC.Collect();

                        var memorijaPrije = GC.GetTotalAllocatedBytes(true);
                        var stoperica = Stopwatch.StartNew();
                        await Izvrsi(baza, verzija, BrojIteracija);
                        stoperica.Stop();

                        vrijeme[verzija] += stoperica.Elapsed.TotalMilliseconds / BrojKrugova;
                        memorija[verzija] += (GC.GetTotalAllocatedBytes(true) - memorijaPrije) / (double)BrojKrugova;
                    }
                }
            }
            finally
            {
                Console.SetOut(stariIzlaz);
            }

            foreach (var verzija in verzije)
            {
                izvjestaj.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0} | {1:F1} | {2:F4} | {3:F2}",
                    verzija, vrijeme[verzija], vrijeme[verzija] / BrojIteracija, memorija[verzija] / 1024.0 / BrojIteracija));
            }

            foreach (var red in izvjestaj)
                TestContext.WriteLine(red);
            File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "benchmark_edit.txt"), izvjestaj);

            Assert.AreEqual(verzije.Length + 2, izvjestaj.Count);
        }

        private static async Task Izvrsi(OptiShape.Data.ApplicationDbContext baza, string verzija, int n)
        {
            for (var i = 0; i < n; i++)
            {
                await Scenarij(baza, verzija, TestHelper.TrenerEmail, "Trener", TestHelper.KorisnikId);
                await Scenarij(baza, verzija, TestHelper.AdminEmail, "Administrator", TestHelper.KorisnikId);
                await Scenarij(baza, verzija, TestHelper.AdminEmail, "Administrator", TestHelper.KorisnikBezVisineId);
            }
        }

        private static async Task Scenarij(OptiShape.Data.ApplicationDbContext baza, string verzija, string email, string uloga, int idKorisnika)
        {
            using var kontroler = new StatistikeNapretkaController(baza, TestHelper.MockUserManager().Object);
            TestHelper.PrijaviKorisnika(kontroler, email, uloga);
            var statistika = new StatistikeNapretka
            {
                IdZapisa = 1, Datum = new DateTime(2026, 12, 1), Tezina = 80, KalorijskiUnos = 2200, IdKorisnika = idKorisnika
            };

            await EditWhiteBoxTests.PozoviVerziju(kontroler, verzija, 1, statistika);
            baza.ChangeTracker.Clear();
        }
    }
}
