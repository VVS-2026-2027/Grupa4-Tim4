using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OptiShape.Models;

namespace OptiShapeTestsAzra.Projekat2
{
    public partial class CreateForUserWhiteBoxTests
    {
        [TestMethod]
        [DoNotParallelize]
        [TestCategory("Benchmark")]
        public async Task Benchmark_CreateForUser()
        {
            const int brojIteracija = 5000;
            const int brojKrugova = 3;

            DodajKorisnika(true);
            _context.ChangeTracker.Clear();

            var metode = new Dictionary<string,
                Func<Placanje, Task<IActionResult>>>
            {
                { "Original", _controller.CreateForUser },
                { "Tuning1", _controller.CreateForUser1 },
                { "Tuning2", _controller.CreateForUser2 },
                { "Tuning3", _controller.CreateForUser3 }
            };

            var rezultati = new List<string>();
            var izlaz = Console.Out;

            try
            {
                Console.SetOut(TextWriter.Null);

                foreach (bool validan in new[] { true, false })
                {
                    rezultati.Add("");
                    rezultati.Add(validan
                        ? "VALIDAN MODEL"
                        : "NEVALIDAN MODEL");

                    var vremena = metode.Keys.ToDictionary(
                        x => x, x => 0.0);

                    var memorija = metode.Keys.ToDictionary(
                        x => x, x => 0.0);

                    // Zagrijavanje metoda
                    foreach (var metoda in metode)
                    {
                        for (int i = 0; i < 100; i++)
                        {
                            await IzvrsiMjerenje(
                                metoda.Value, validan);
                        }
                    }

                    for (int krug = 0; krug < brojKrugova; krug++)
                    {
                        var redoslijed = metode
                            .Skip(krug)
                            .Concat(metode.Take(krug));

                        foreach (var metoda in redoslijed)
                        {
                            GC.Collect();
                            GC.WaitForPendingFinalizers();
                            GC.Collect();

                            double vrijeme = 0;
                            long alocirano = 0;

                            for (int i = 0; i < brojIteracija; i++)
                            {
                                var rezultat = await IzvrsiMjerenje(
                                    metoda.Value, validan);

                                vrijeme += rezultat.vrijeme;
                                alocirano += rezultat.memorija;
                            }

                            double memorijaKB = alocirano / 1024.0;

                            vremena[metoda.Key] += vrijeme;
                            memorija[metoda.Key] += memorijaKB;

                            rezultati.Add(
                                $"{metoda.Key,-10} | " +
                                $"Krug {krug + 1} | " +
                                $"{vrijeme:F2} ms | " +
                                $"{memorijaKB:F2} KB");
                        }
                    }

                    rezultati.Add("");
                    rezultati.Add("PROSJECNI REZULTATI");

                    foreach (var naziv in metode.Keys)
                    {
                        rezultati.Add(
                            $"{naziv,-10} | " +
                            $"{vremena[naziv] / brojKrugova:F2} ms | " +
                            $"{memorija[naziv] / brojKrugova:F2} KB");
                    }
                }
            }
            finally
            {
                Console.SetOut(izlaz);
            }

            foreach (var red in rezultati)
            {
                Console.WriteLine(red);
            }
        }

        private async Task<(double vrijeme, long memorija)>
            IzvrsiMjerenje(
                Func<Placanje, Task<IActionResult>> metoda,
                bool validan)
        {
            _context.ChangeTracker.Clear();
            _controller.ModelState.Clear();

            var placanje = KreirajPlacanje();

            if (!validan)
            {
                _controller.ModelState.AddModelError(
                    "DatumPlacanja", "Neispravan datum");
            }

            var stopwatch = new Stopwatch();

            long prije = GC.GetTotalAllocatedBytes(true);

            stopwatch.Start();

            var rezultat = await metoda(placanje);

            stopwatch.Stop();

            long poslije = GC.GetTotalAllocatedBytes(true);

            Assert.AreEqual(7.00, placanje.Iznos, 0.001);
            Assert.IsTrue(placanje.PopustPrimijenjen);

            if (validan)
            {
                Assert.IsInstanceOfType<RedirectToActionResult>(
                    rezultat);

                _context.Placanje.Remove(placanje);
                await _context.SaveChangesAsync();
            }
            else
            {
                Assert.IsInstanceOfType<ViewResult>(rezultat);

                Assert.AreEqual(
                    7.00,
                    (double)_controller.ViewBag.Amount,
                    0.001);
            }

            return (
                stopwatch.Elapsed.TotalMilliseconds,
                poslije - prije
            );
        }
    }
}