using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using OptiShape.Controllers;
using OptiShape.Data;
using OptiShape.Models;
using Xunit;

namespace OptiShapeTestsAjlaHasanbegovic
{
    public class Create1WhiteBoxTests
    {
        private static (StatistikeNapretkaController controller, ApplicationDbContext context) KreirajKontroler()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            var controller = new StatistikeNapretkaController(context, null!);

            var httpContext = new DefaultHttpContext();
            controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            return (controller, context);
        }

        // TC-01 | Branch / Statement / Loop (1 greška) | korisnik == null (True)
        [Fact]
        public async Task Create1_KorisnikNePostoji_VracaViewSaGreskom()
        {
            var (controller, _) = KreirajKontroler();
            var model = new StatistikeNapretka { IdKorisnika = 999, Tezina = 70, Datum = DateTime.Today };

            var result = await controller.Create1(model);

            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
            Assert.True(controller.ModelState.ContainsKey("IdKorisnika"));
        }

        // TC-02 | Condition / MCDC (visinaMetri > 0 je False, Tezina > 0 je True)
        [Fact]
        public async Task Create1_NevalidnaVisina_VracaViewSaGreskom()
        {
            var (controller, context) = KreirajKontroler();
            context.Korisnik.Add(new Korisnik { IdKorisnika = 1, Ime = "Ana", Prezime = "Anic", Email = "a@a.com", Sifra = "123456", BrojTelefona = "123", Visina = 0, Tezina = 70 });
            await context.SaveChangesAsync();

            var model = new StatistikeNapretka { IdKorisnika = 1, Tezina = 70, Datum = DateTime.Today };
            var result = await controller.Create1(model);

            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
        }

        // TC-03 | Condition / MCDC (visinaMetri > 0 je True, Tezina > 0 je False)
        [Fact]
        public async Task Create1_NevalidnaTezina_VracaViewSaGreskom()
        {
            var (controller, context) = KreirajKontroler();
            context.Korisnik.Add(new Korisnik { IdKorisnika = 2, Ime = "Marko", Prezime = "Maric", Email = "m@m.com", Sifra = "123456", BrojTelefona = "123", Visina = 180, Tezina = 70 });
            await context.SaveChangesAsync();

            var model = new StatistikeNapretka { IdKorisnika = 2, Tezina = 0, Datum = DateTime.Today };
            var result = await controller.Create1(model);

            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
        }

        // TC-04 | Condition / MCDC (T && T) + Branch (Bmi < 18.5) + Data Flow
        [Fact]
        public async Task Create1_ValidanUnos_BmiPothranjenost()
        {
            var (controller, context) = KreirajKontroler();
            context.Korisnik.Add(new Korisnik { IdKorisnika = 3, Ime = "Ivo", Prezime = "Ivic", Email = "i@i.com", Sifra = "123456", BrojTelefona = "123", Visina = 180, Tezina = 55 });
            await context.SaveChangesAsync();

            var model = new StatistikeNapretka { IdKorisnika = 3, Tezina = 55, Datum = DateTime.Today };
            var result = await controller.Create1(model);

            var redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal("Index", redirect.ActionName);
            Assert.Equal(16.98, model.Bmi);
            Assert.Equal("Pothranjenost", controller.TempData["BmiKategorija"]);
        }

        // TC-05 | Branch (18.5 <= Bmi < 25.0)
        [Fact]
        public async Task Create1_ValidanUnos_BmiNormalan()
        {
            var (controller, context) = KreirajKontroler();
            context.Korisnik.Add(new Korisnik { IdKorisnika = 4, Ime = "Sara", Prezime = "Saric", Email = "s@s.com", Sifra = "123456", BrojTelefona = "123", Visina = 180, Tezina = 75 });
            await context.SaveChangesAsync();

            var model = new StatistikeNapretka { IdKorisnika = 4, Tezina = 75, Datum = DateTime.Today };
            var result = await controller.Create1(model);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(23.15, model.Bmi);
            Assert.Equal("Normalna tjelesna masa", controller.TempData["BmiKategorija"]);
        }

        // TC-06 | Branch (Bmi >= 25.0)
        [Fact]
        public async Task Create1_ValidanUnos_BmiPovecanaMasa()
        {
            var (controller, context) = KreirajKontroler();
            context.Korisnik.Add(new Korisnik { IdKorisnika = 5, Ime = "Luka", Prezime = "Lukic", Email = "l@l.com", Sifra = "123456", BrojTelefona = "123", Visina = 180, Tezina = 90 });
            await context.SaveChangesAsync();

            var model = new StatistikeNapretka { IdKorisnika = 5, Tezina = 90, Datum = DateTime.Today };
            var result = await controller.Create1(model);

            Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(27.78, model.Bmi);
            Assert.Equal("Povećana tjelesna masa", controller.TempData["BmiKategorija"]);
        }

        // TC-07 | Loop coverage (više iteracija u ugniježđenoj foreach petlji)
        [Fact]
        public async Task Create1_ViseGresakaUModelState_VracaView()
        {
            var (controller, _) = KreirajKontroler();
            controller.ModelState.AddModelError("Datum", "Datum nije validan.");
            controller.ModelState.AddModelError("Tezina", "Težina nije validna.");
            var model = new StatistikeNapretka { IdKorisnika = 999, Tezina = 70, Datum = DateTime.Today };

            var result = await controller.Create1(model);

            Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ErrorCount >= 3);
        }
    }
}