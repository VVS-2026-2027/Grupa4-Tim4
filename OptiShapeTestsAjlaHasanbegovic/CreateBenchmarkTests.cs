using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using OptiShape.Controllers;
using OptiShape.Data;
using OptiShape.Models;
using Xunit;
using Xunit.Abstractions;

namespace OptiShapeTestsAjlaHasanbegovic
{
    public class CreateBenchmarkTests
    {
        private readonly ITestOutputHelper _output;

        public CreateBenchmarkTests(ITestOutputHelper output)
        {
            _output = output;
        }

        private static (StatistikeNapretkaController controller, ApplicationDbContext context) KreirajKontrolerSaPodacima()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            context.Korisnik.Add(new Korisnik
            {
                IdKorisnika = 1,
                Ime = "Test",
                Prezime = "Korisnik",
                Email = "test@test.com",
                Sifra = "123456",
                BrojTelefona = "061000000",
                Visina = 180,
                Tezina = 75
            });
            context.SaveChanges();

            var controller = new StatistikeNapretkaController(context, null!);
            var httpContext = new DefaultHttpContext();
            controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            return (controller, context);
        }

        [Fact]
        public async Task Benchmark_Create1_Do_Create4()
        {
            const int iteracije = 200;

            var varijante = new (string Naziv, Func<StatistikeNapretkaController, StatistikeNapretka, Task<IActionResult>> Metoda)[]
            {
                ("Create1 (Baseline)", (c, m) => c.Create1(m)),
                ("Create2 (AsNoTracking + bez foreach)", (c, m) => c.Create2(m)),
                ("Create3 (Projekcija Visina)", (c, m) => c.Create3(m)),
                ("Create4 (Lokalne varijable + switch)", (c, m) => c.Create4(m)),
            };

            foreach (var (naziv, metoda) in varijante)
            {
                var (controller, context) = KreirajKontrolerSaPodacima();

                // Warm-up (da se JIT kompajliranje ne računa u mjerenje)
                await metoda(controller, new StatistikeNapretka { IdKorisnika = 1, Tezina = 75, Datum = DateTime.Today });
                controller.ModelState.Clear();

                var sw = Stopwatch.StartNew();
                for (int i = 0; i < iteracije; i++)
                {
                    var model = new StatistikeNapretka { IdKorisnika = 1, Tezina = 75, Datum = DateTime.Today };
                    await metoda(controller, model);
                    controller.ModelState.Clear();
                }
                sw.Stop();

                _output.WriteLine($"{naziv}: {sw.Elapsed.TotalMilliseconds:F2} ms za {iteracije} iteracija (prosjek: {sw.Elapsed.TotalMilliseconds / iteracije:F4} ms)");
                context.Dispose();
            }
        }
    }
}