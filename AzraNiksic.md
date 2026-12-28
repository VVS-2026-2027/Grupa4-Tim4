# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Azra Nikšić
* **Broj indeksa:** 19287
* **Tim / Grupa:** Tim 4 / Grupa 4
* **Analizirana metoda:** `PlacanjeController.CreateForUser(Placanje placanje)` (POST) – obračun i evidentiranje plaćanja članarine uz primjenu studentskog popusta

---

## 0. Proširenje metode

Originalna metoda imala je ciklomatsku kompleksnost **V(G) = 8**, čime je zadovoljavala minimalni zahtjev kompleksnosti definisan projektnim zadatkom.

Metoda je sadržavala `if` iskaze, dvije ugniježđene `foreach` petlje i ternarne operatore. Međutim, iznos članarine određivao se direktnim dodjeljivanjem fiksnih vrijednosti na osnovu studentskog statusa korisnika.

Kako bi metoda sadržavala i algoritam preračunavanja, izvršila sam proširenje postojeće logike obračuna članarine.

**Originalni dio koda:**

```csharp
placanje.Iznos = korisnik.StudentskiStatus ? 7.00 : 10.00;
```

**Prošireni dio koda:**

```csharp
double osnovnaCijena = 10.00;
double popust = 0.00;

if (korisnik.StudentskiStatus)
{
    popust = osnovnaCijena * 0.30;
}

placanje.Iznos = osnovnaCijena - popust;
```

Proširenjem metode uveden je obračun studentskog popusta u iznosu od 30% osnovne cijene članarine.

- Korisnik sa studentskim statusom plaća 10 − (10 × 0,30) = 7 KM.
- Korisnik bez studentskog statusa plaća 10 KM.

Ovim proširenjem zadržana je postojeća funkcionalnost metode. Ciklomatska kompleksnost ostala je nepromijenjena jer je prvi ternarni operator zamijenjen jednim `if` iskazom.

### Poređenje metrika prije i nakon proširenja

| Metrika | Prije proširenja | Nakon proširenja |
| :--- | :---: | :---: |
| Maintainability Index | 50 | 47 |
| Cyclomatic Complexity | 8 | 8 |
| Class Coupling | 24 | 29 |
| Lines of Source Code | 44 | 52 |
| Lines of Executable Code | 23 | 27 |

**Code Metrics prije proširenja:**

![Code Metrics originalna metoda](dodatak_izvjestaju/AzraNiksic/code_metrics_original.png)

Proširena metoda predstavlja početnu verziju za sve naredne faze projektnog zadatka.

---

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `2f1c0be5`

### 1.1. Poređenje ručnog proračuna i IDE alata

Ciklomatska kompleksnost predstavlja broj linearno nezavisnih putanja kroz kontrolni graf metode.

Ručni proračun izvršila sam identifikacijom svih tačaka odlučivanja unutar analizirane metode.

| Redni broj | Tačka odlučivanja | Doprinos kompleksnosti |
| :---: | :--- | :---: |
| 1 | `User.Identity?.Name` | 1 |
| 2 | `if (korisnik == null)` | 1 |
| 3 | `if (korisnik.StudentskiStatus)` | 1 |
| 4 | `if (ModelState.IsValid)` | 1 |
| 5 | `foreach (var entry in ModelState)` | 1 |
| 6 | `foreach (var error in entry.Value.Errors)` | 1 |
| 7 | `korisnik.StudentskiStatus ? 7.00 : 10.00` | 1 |
| | Početna vrijednost | 1 |
| | **Ukupno** | **8** |

Operator `?.` predstavlja tačku odlučivanja jer se svojstvu `Name` pristupa samo ukoliko objekat `Identity` nije jednak `null`.

Na osnovu broja tačaka odlučivanja dobijena je sljedeća vrijednost McCabe metrike:

**V(G) = 7 + 1 = 8**

Provjera preko kontrolnog grafa izvršena je primjenom formule:

**V(G) = E − N + 2P**

Gdje je:

- E = 27 – broj grana kontrolnog grafa
- N = 21 – broj čvorova kontrolnog grafa
- P = 1 – broj povezanih komponenti

**V(G) = 27 − 21 + 2 × 1 = 8**

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost V(G)** | 8 | 8 | Ručni proračun i rezultat IDE alata se podudaraju. |
| **Broj linija koda (LOC)** | - | 52 (source) / 27 (izvršnih) | Metoda sadrži 52 linije izvornog koda, od kojih je 27 izvršnih. |
| **Indeks održavanja (MI)** | - | 47 | Postoji prostor za poboljšanje održavanja koda. |
| **Class Coupling** | - | 29 | Metoda je povezana s većim brojem drugih tipova i komponenti aplikacije. |

### 1.2. Kontrolni graf i IDE Code Metrics

* **Kontrolni graf (CFG):** 21 čvor i 27 grana. Pravougaonici predstavljaju naredbe, zeleni rombovi predstavljaju tačke odlučivanja, žuti rombovi predstavljaju provjere u petljama, dok ovalni čvorovi označavaju početak i kraj metode.

![Kontrolni graf](dodatak_izvjestaju/AzraNiksic/kontrolni_graf.png)

* **Screenshot IDE Code Metrics alata nakon proširenja:**

![Code Metrics prije optimizacije](dodatak_izvjestaju/AzraNiksic/code_metrics_prije.png)

* **Raspisane putanje u kontrolnom grafu (osnovni skup nezavisnih putanja, V(G) = 8):**

1. **P1 – Korisnik nije pronađen u bazi**

   `1 → 2 → 3 → 5 → 6 → 7 → 21`

2. **P2 – Identitet korisnika ne postoji i korisnik nije pronađen**

   `1 → 2 → 4 → 5 → 6 → 7 → 21`

3. **P3 – Korisnik sa studentskim statusom, uspješno plaćanje**

   `1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 11 → 12 → 13 → 21`

4. **P4 – Korisnik bez studentskog statusa, uspješno plaćanje**

   `1 → 2 → 3 → 5 → 6 → 8 → 9 → 11 → 12 → 13 → 21`

5. **P5 – Korisnik sa studentskim statusom, nevalidan model sa jednom greškom**

   `1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 11 → 12 → 14 → 15 → 16 → 15 → 14 → 17 → 18 → 20 → 21`

6. **P6 – Korisnik bez studentskog statusa, nevalidan model sa jednom greškom**

   `1 → 2 → 3 → 5 → 6 → 8 → 9 → 11 → 12 → 14 → 15 → 16 → 15 → 14 → 17 → 19 → 20 → 21`

7. **P7 – Vanjska petlja ima dvije iteracije, prvi unos nema grešku, a drugi ima jednu grešku**

   `1 → 2 → 3 → 5 → 6 → 8 → 9 → 11 → 12 → 14 → 15 → 14 → 15 → 16 → 15 → 14 → 17 → 19 → 20 → 21`

8. **P8 – Unutrašnja petlja ima dvije iteracije zbog dvije greške na istom polju**

   `1 → 2 → 3 → 5 → 6 → 8 → 9 → 11 → 12 → 14 → 15 → 16 → 15 → 16 → 15 → 14 → 17 → 19 → 20 → 21`

Kod putanje P2 pretpostavlja se da u testnoj bazi ne postoji korisnik čija je email adresa jednaka null. Kod putanja P5–P8 greške se odnose na polja koja ostaju u kolekciji ModelState nakon uklanjanja polja Iznos.

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):**

Ciklomatska kompleksnost od 8 ukazuje na postojanje osam linearno nezavisnih putanja kroz kontrolni graf metode, pri čemu se rezultati ručnog proračuna i Code Metrics alata u potpunosti podudaraju. Indeks održavanja od 47 i Class Coupling od 29 ukazuju na prostor za poboljšanje strukture metode koja istovremeno obavlja pristup bazi podataka, obračun članarine, provjeru validnosti modela i obradu grešaka. Izdvajanjem pojedinačnih odgovornosti u pomoćne metode i eliminacijom ponovljenog određivanja iznosa članarine moguće je poboljšati čitljivost, održavanje i testabilnost koda.

---
## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `b639922`

White-box testiranje izvršila sam nad metodom `PlacanjeController.CreateForUser(Placanje placanje)` koristeći MSTest framework i Entity Framework Core InMemory bazu podataka.

Implementirala sam ukupno 10 unit testova koji se nalaze u fajlu `OptiShapeTestsAzra/Projekat2/CreateForUserWhiteBoxTests.cs`.

Za svaki test kreira se zasebna InMemory baza podataka, čime je osigurana međusobna nezavisnost testova. Za simulaciju prijavljenog korisnika korišteni su `ClaimsIdentity` i `ClaimsPrincipal`, dok je za rad sa privremenim podacima implementirana pomoćna klasa `TestTempDataProvider`.

Iznad svakog unit testa nalazi se komentar koji opisuje korištenu white-box tehniku i specifičan slučaj koji se testira.

Izmjerena pokrivenost analizirane metode iznosi **100% linija koda i 100% grana**.

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje | Testni slučajevi |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | Izvršeni su svi izvršni iskazi metode, uključujući obračun popusta, spremanje podataka i obradu grešaka. | TC-01 – TC-10 |
| **Branch (Decision) coverage** | Da | Pokrivene su obje grane svih odluka, uključujući ternarni operator i uslove petlji. | TC-01 – TC-08 |
| **Condition coverage** | Da | Provjerene su obje moguće vrijednosti pojedinačnih logičkih uslova. | TC-01 – TC-08 |
| **Multiple condition coverage** | Ne | Metoda ne sadrži složene logičke uslove povezane operatorima AND i OR. | / |
| **Modified Condition/Decision Coverage (MC/DC)** | Ne kao zasebna tehnika | Odluke sadrže pojedinačne uslove, pa se njihova nezavisnost provjerava postojećim testovima grananja. | / |
| **Basis path testing** | Da | Testirano je svih osam nezavisnih putanja definisanih kontrolnim grafom. | TC-01 – TC-08 |
| **Loop testing** | Da | Testirane su ugniježđene foreach petlje sa različitim brojem unosa i grešaka. | TC-05 – TC-08 |
| **Data flow testing** | Da | Provjeren je tok podataka od određivanja iznosa članarine i studentskog statusa do spremanja u bazu. | TC-03, TC-04, TC-09, TC-10 |
| **Complete path coverage** | Ne | Zbog ugniježđenih petlji i promjenjivog broja grešaka nije praktično testirati sve moguće putanje. | / |

### 2.2. Dizajnirani testni slučajevi

| ID | Naziv unit testa | Ulazni podaci / Preduslovi | Očekivani rezultat | Status |
| :---: | :--- | :--- | :--- | :---: |
| TC-01 | `CreateForUser_KorisnikNePostoji_VracaNotFound` | Prijavljeni korisnik ne postoji u bazi. | Metoda vraća NotFound i ne sprema plaćanje. | PASS |
| TC-02 | `CreateForUser_IdentitetNull_VracaNotFound` | Identitet korisnika je null. | Metoda vraća NotFound i ne sprema plaćanje. | PASS |
| TC-03 | `CreateForUser_Student_IznosSedam` | Korisnik ima studentski status i validan model. | Obračunava se iznos od 7 KM, primjenjuje popust i sprema plaćanje. | PASS |
| TC-04 | `CreateForUser_NijeStudent_IznosDeset` | Korisnik nema studentski status i model je validan. | Sprema se plaćanje u iznosu od 10 KM bez popusta. | PASS |
| TC-05 | `CreateForUser_StudentNevalidanModel_VracaView` | Student ima jednu validacijsku grešku. | Vraća se View sa iznosom od 7 KM bez spremanja plaćanja. | PASS |
| TC-06 | `CreateForUser_NijeStudentNevalidanModel_VracaView` | Korisnik bez studentskog statusa ima jednu validacijsku grešku. | Vraća se View sa iznosom od 10 KM bez spremanja plaćanja. | PASS |
| TC-07 | `CreateForUser_ViseUnosa_VracaView` | ModelState sadrži dva unosa, od kojih jedan ima grešku. | Obrađuju se oba unosa, vraća se View i plaćanje se ne sprema. | PASS |
| TC-08 | `CreateForUser_DvijeGreskeNaIstomPolju_VracaView` | Jedno polje sadrži dvije validacijske greške. | Unutrašnja petlja izvršava se dva puta i vraća se View. | PASS |
| TC-09 | `CreateForUser_PogresanIznos_PostavljaIspravanIznos` | Korisnik bez studentskog statusa unosi iznos od 0,01 KM. | Uneseni iznos zamjenjuje se ispravnim iznosom od 10 KM. | PASS |
| TC-10 | `CreateForUser_GreskaIznosa_UklanjaGreskuISprema` | Student ima validacijsku grešku samo na polju Iznos. | Greška se uklanja i sprema se plaćanje u iznosu od 7 KM. | PASS |

### 2.3. Dokaz izvršavanja i pokrivenosti

Testovi su izvršeni korištenjem Visual Studio Test Explorera u Release konfiguraciji. Za dodatno mjerenje pokrivenosti linija i grana korišten je Coverlet alat sa generisanjem Cobertura XML izvještaja.

**Rezultati izvršavanja unit testova:**

| Parametar | Rezultat |
| :--- | :---: |
| Ukupan broj testova | 10 |
| Uspješno izvršeni testovi | 10 |
| Neuspješni testovi | 0 |
| Preskočeni testovi | 0 |
| Procenat uspješnosti | 100% |
| Vrijeme izvršavanja u Test Exploreru | 1,1 s |

**Screenshot Test Explorera:**

![Rezultati white-box testiranja](dodatak_izvjestaju/AzraNiksic/testovi.png)

**Rezultati pokrivenosti analizirane metode:**

| Metrika | Pokrivenost |
| :--- | :---: |
| Line Coverage | 100% |
| Branch Coverage | 100% |

**Screenshot Code Coverage rezultata:**

![Pokrivenost koda](dodatak_izvjestaju/AzraNiksic/pokrivenost.png)

Rezultati pokrivenosti odnose se na POST metodu `CreateForUser(Placanje placanje)`. GET metoda istog naziva nije bila predmet testiranja.

### 2.4. Diskusija rezultata

Svih deset implementiranih unit testova uspješno je izvršeno, pri čemu je ostvarena potpuna pokrivenost linija i grana analizirane metode. Testiranjem su obuhvaćeni uspješni i neuspješni scenariji plaćanja, obračun studentskog popusta, nepostojeći korisnici i različiti slučajevi validacijskih grešaka. Ostvarena pokrivenost potvrđuje izvršavanje svih mjerenih grana metode, ali ne garantuje odsustvo svih mogućih grešaka u aplikaciji.

---
## 3. Code Tuning

**Git commit hash sa implementiranim optimizacijama:** `5c04c0e`

Nad metodom `PlacanjeController.CreateForUser(Placanje placanje)` primijenila sam tri različite tehnike optimizacije koda. Optimizacije su primjenjivane iterativno, pri čemu svaka naredna verzija metode sadrži prethodno implementirane optimizacije.

Originalna metoda je sačuvana radi poređenja rezultata i analize utjecaja pojedinačnih tehnika optimizacije na performanse i kvalitet koda.

Implementirane su sljedeće verzije metode:

- `CreateForUser(Placanje placanje)` – početna verzija metode.
- `CreateForUser1(Placanje placanje)` – uklanjanje nepotrebnog praćenja entiteta.
- `CreateForUser2(Placanje placanje)` – projekcija potrebnih atributa iz baze podataka.
- `CreateForUser3(Placanje placanje)` – eliminacija redundantnog određivanja iznosa članarine.

Optimizovanim metodama dodan je atribut `[NonAction]` kako ne bi bile izložene kao dodatne MVC akcije.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja (5000 iteracija × 3 kruga)

#### Tehnika 1 – Uklanjanje nepotrebnog praćenja entiteta (AsNoTracking)

Entity Framework Core podrazumijevano prati promjene nad dohvaćenim entitetima. Budući da se podaci o korisniku unutar analizirane metode koriste isključivo za čitanje, dodala sam metodu `AsNoTracking()` kako bih smanjila troškove praćenja entiteta i količinu alocirane memorije.

**Prije optimizacije:**

```csharp
var korisnik = await _context.Korisnik
    .FirstOrDefaultAsync(k => k.Email == email);
```

**Nakon optimizacije – CreateForUser1:**

```csharp
var korisnik = await _context.Korisnik
    .AsNoTracking()
    .FirstOrDefaultAsync(k => k.Email == email);
```

Ovom izmjenom eliminisano je nepotrebno praćenje promjena nad objektom korisnika, dok je zadržana postojeća funkcionalnost metode.

#### Tehnika 2 – Projekcija podataka i eliminacija nepotrebnog dohvatanja atributa

U prethodnoj verziji metode dohvaćan je kompletan objekat korisnika, iako su za izvršavanje metode potrebni samo identifikator korisnika i informacija o studentskom statusu.

Korištenjem LINQ metode `Select()` ograničila sam rezultat upita na potrebne atribute.

**Prije optimizacije:**

```csharp
var korisnik = await _context.Korisnik
    .AsNoTracking()
    .FirstOrDefaultAsync(k => k.Email == email);
```

**Nakon optimizacije – CreateForUser2:**

```csharp
var korisnik = await _context.Korisnik
    .AsNoTracking()
    .Where(k => k.Email == email)
    .Select(k => new
    {
        k.IdKorisnika,
        k.StudentskiStatus
    })
    .FirstOrDefaultAsync();
```

Cilj ove optimizacije bio je smanjiti količinu podataka potrebnih za izvršavanje metode i izbjeći materijalizaciju kompletnog objekta korisnika.

#### Tehnika 3 – Eliminacija redundantnog određivanja vrijednosti

U prethodnim verzijama metode iznos članarine ponovo se određivao korištenjem ternarnog operatora prilikom prikazivanja nevalidnog modela, iako je njegova vrijednost već bila izračunata i pohranjena u atributu `placanje.Iznos`.

**Prije optimizacije:**

```csharp
ViewBag.IsStudent = korisnik.StudentskiStatus;
ViewBag.Amount = korisnik.StudentskiStatus ? 7.00 : 10.00;
```

**Nakon optimizacije – CreateForUser3:**

```csharp
ViewBag.IsStudent = korisnik.StudentskiStatus;
ViewBag.Amount = placanje.Iznos;
```

Ponovnom upotrebom već izračunate vrijednosti uklonjena je dodatna tačka odlučivanja, smanjena ciklomatska kompleksnost i eliminisana mogućnost nedosljednosti između obračunatog i prikazanog iznosa članarine.

#### Metodologija mjerenja performansi

Mjerenje performansi implementirala sam u fajlu `OptiShapeTestsAzra/Projekat2/CreateForUserBenchmark.cs`, unutar metode `Benchmark_CreateForUser()`.

Za mjerenje vremena izvršavanja korištena je klasa `Stopwatch` iz biblioteke `System.Diagnostics`, dok je za mjerenje alocirane memorije korištena metoda `GC.GetTotalAllocatedBytes(true)`.

Mjerenja su izvršena u Release konfiguraciji uz korištenje Entity Framework Core InMemory baze podataka.

| Parametar | Vrijednost |
| :--- | :---: |
| Konfiguracija | Release |
| Framework | .NET 8.0 |
| Baza podataka | EF Core InMemory |
| Broj verzija metode | 4 |
| Broj iteracija po krugu | 5000 |
| Broj krugova | 3 |
| Broj scenarija | 2 |
| Broj poziva za zagrijavanje po verziji i scenariju | 100 |
| Ukupan broj mjerenih poziva | 120000 |
| Jedinica vremena | ms |
| Jedinica alocirane memorije | KB |

Prije početka mjerenja izvršila sam zagrijavanje svih verzija metode kroz 100 poziva po verziji i scenariju. Redoslijed izvršavanja metoda rotiran je između krugova radi smanjenja utjecaja redoslijeda na rezultate mjerenja.

Prije mjerenja svake verzije u pojedinačnom krugu izvršeno je eksplicitno pokretanje Garbage Collectora. Priprema ulaznih podataka, provjera ispravnosti rezultata i uklanjanje testnih zapisa iz baze izvršavani su izvan mjerenog dijela koda.

Mjerenja su obuhvatila dva scenarija za korisnika sa studentskim statusom:

- **Validan model** – uspješan obračun članarine, evidentiranje plaćanja u bazi podataka i preusmjeravanje korisnika.
- **Nevalidan model** – obrada validacijske greške i ponovno prikazivanje forme za plaćanje.

Drugi scenario uključen je zbog toga što se treća tehnika optimizacije izvršava isključivo prilikom obrade nevalidnog modela.

Tokom mjerenja provjeravana je ispravnost obračunatog iznosa članarine, primjena studentskog popusta i odgovarajući tip povratnog rezultata metode.

#### Rezultati mjerenja – validan model

**Vrijeme izvršavanja (ms):**

| Verzija metode | Krug 1 | Krug 2 | Krug 3 | Prosjek |
| :--- | ---: | ---: | ---: | ---: |
| Original | 917,60 | 165,69 | 135,26 | **406,18** |
| CreateForUser1 | 634,18 | 100,41 | 88,28 | **274,29** |
| CreateForUser2 | 625,68 | 148,33 | 136,39 | **303,47** |
| CreateForUser3 | 275,94 | 143,90 | 133,51 | **184,45** |

**Alocirana memorija (KB):**

| Verzija metode | Krug 1 | Krug 2 | Krug 3 | Prosjek |
| :--- | ---: | ---: | ---: | ---: |
| Original | 67819,70 | 67540,42 | 67540,42 | **67633,51** |
| CreateForUser1 | 56915,84 | 56681,47 | 56681,47 | **56759,59** |
| CreateForUser2 | 72773,86 | 72540,42 | 72540,42 | **72618,23** |
| CreateForUser3 | 72658,78 | 72540,42 | 72540,42 | **72579,88** |

#### Rezultati mjerenja – nevalidan model

**Vrijeme izvršavanja (ms):**

| Verzija metode | Krug 1 | Krug 2 | Krug 3 | Prosjek |
| :--- | ---: | ---: | ---: | ---: |
| Original | 63,40 | 57,12 | 61,22 | **60,58** |
| CreateForUser1 | 56,95 | 52,54 | 51,13 | **53,54** |
| CreateForUser2 | 89,09 | 86,77 | 94,97 | **90,27** |
| CreateForUser3 | 89,42 | 85,29 | 88,27 | **87,66** |

**Alocirana memorija (KB):**

| Verzija metode | Krug 1 | Krug 2 | Krug 3 | Prosjek |
| :--- | ---: | ---: | ---: | ---: |
| Original | 39884,17 | 39884,17 | 39884,17 | **39884,17** |
| CreateForUser1 | 35899,80 | 35899,80 | 35899,80 | **35899,80** |
| CreateForUser2 | 51759,17 | 51759,17 | 51759,17 | **51759,17** |
| CreateForUser3 | 51759,17 | 51759,17 | 51759,17 | **51759,17** |

Prikazane prosječne vrijednosti predstavljaju aritmetičku sredinu tri kruga od po 5000 izvršavanja. Vrijeme i alocirana memorija odnose se na ukupno 5000 izvršavanja unutar jednog kruga.

**Dokaz izvršenih mjerenja:**

![Benchmark rezultati prvi dio](dodatak_izvjestaju/AzraNiksic/benchmark1.png)

![Benchmark rezultati drugi dio](dodatak_izvjestaju/AzraNiksic/benchmark2.png)

#### Poređenje Code Metrics rezultata prije i nakon optimizacija

Nakon implementacije svake tehnike optimizacije izvršila sam analizu kvaliteta koda korištenjem Visual Studio Code Metrics alata.

| Metrika | Original | CreateForUser1 | CreateForUser2 | CreateForUser3 |
| :--- | :---: | :---: | :---: | :---: |
| Maintainability Index | 47 | 49 | 48 | 48 |
| Cyclomatic Complexity | 8 | 8 | 8 | 7 |
| Class Coupling | 29 | 25 | 26 | 26 |
| Lines of Source Code | 52 | 53 | 59 | 59 |
| Lines of Executable Code | 27 | 24 | 25 | 25 |

**Screenshot Code Metrics alata nakon optimizacija:**

![Code Metrics tuning](dodatak_izvjestaju/AzraNiksic/code_metrics_tuning.png)

### 3.2. Diskusija rezultata

#### Prva optimizacija – AsNoTracking

Primjenom prve tehnike optimizacije ostvareno je poboljšanje vremena izvršavanja i smanjenje alocirane memorije u oba analizirana scenarija.

Kod validnog modela prosječno vrijeme izvršavanja smanjeno je sa 406,18 ms na 274,29 ms, što predstavlja smanjenje od približno 32,47%. Alocirana memorija smanjena je sa 67633,51 KB na 56759,59 KB, odnosno za približno 16,08%.

Kod nevalidnog modela vrijeme izvršavanja smanjeno je za približno 11,62%, dok je alocirana memorija smanjena za približno 9,99%.

Indeks održavanja povećan je sa 47 na 49, ciklomatska kompleksnost ostala je 8, dok je Class Coupling smanjen sa 29 na 25. Ova tehnika ostvarila je najmanju potrošnju memorije u oba scenarija i najveći indeks održavanja među analiziranim verzijama.

#### Druga optimizacija – projekcija podataka

Primjena projekcije podataka dovela je do povećanja vremena izvršavanja i alocirane memorije u odnosu na prethodnu verziju metode u oba analizirana scenarija.

Kod validnog modela prosječno vrijeme izvršavanja iznosilo je 303,47 ms, dok je alocirana memorija iznosila 72618,23 KB. Kod nevalidnog modela zabilježeno je prosječno vrijeme izvršavanja od 90,27 ms i alocirana memorija od 51759,17 KB.

Jedan od mogućih razloga za ovakve rezultate jeste korištenje InMemory baze podataka, kod koje prednosti smanjenja količine podataka prenesenih iz relacijske baze ne dolaze do izražaja, dok obrada dodatne LINQ projekcije može uvesti dodatne troškove.

Ciklomatska kompleksnost ostala je 8, dok je indeks održavanja smanjen sa 49 na 48 u odnosu na prethodnu verziju. Broj linija izvornog koda povećan je sa 53 na 59 zbog složenije strukture LINQ upita.

#### Treća optimizacija – eliminacija redundantnog određivanja iznosa

Treća verzija metode ostvarila je najniže prosječno vrijeme izvršavanja kod validnog modela, koje iznosi 184,45 ms. Međutim, budući da se izmijenjeni dio koda izvršava isključivo kod nevalidnog modela, ovo smanjenje vremena ne može se direktno pripisati trećoj optimizaciji.

Kod nevalidnog modela vrijeme izvršavanja smanjeno je sa 90,27 ms na 87,66 ms, što predstavlja smanjenje od približno 2,89% u odnosu na prethodnu verziju. Alocirana memorija ostala je nepromijenjena i iznosi 51759,17 KB.

Uklanjanjem ternarnog operatora eliminisana je jedna tačka odlučivanja, čime je ciklomatska kompleksnost smanjena sa 8 na 7. Indeks održavanja ostao je 48, dok je broj izvršnih linija koda ostao 25.

#### Poređenje početne i završne verzije metode

| Metrika | Prije code tuninga | Nakon code tuninga | Promjena |
| :--- | ---: | ---: | ---: |
| Maintainability Index | 47 | 48 | +1 |
| Cyclomatic Complexity | 8 | 7 | -1 |
| Class Coupling | 29 | 26 | -3 |
| Lines of Source Code | 52 | 59 | +7 |
| Lines of Executable Code | 27 | 25 | -2 |
| Vrijeme – validan model (ms) | 406,18 | 184,45 | -221,73 |
| Memorija – validan model (KB) | 67633,51 | 72579,88 | +4946,37 |
| Vrijeme – nevalidan model (ms) | 60,58 | 87,66 | +27,08 |
| Memorija – nevalidan model (KB) | 39884,17 | 51759,17 | +11875,00 |

#### Ograničenja mjerenja

U prvom krugu mjerenja validnog modela zabilježena su znatno veća vremena izvršavanja u odnosu na naredne krugove. Na rezultate su mogli utjecati JIT kompilacija, dodatna inicijalizacija komponenti i trenutno opterećenje sistema, zbog čega prosječne vrijednosti treba interpretirati oprezno.

Mjerenje alocirane memorije korištenjem metode `GC.GetTotalAllocatedBytes(true)` obuhvata alokacije cijelog procesa tokom mjerenog intervala, pa dobijene vrijednosti predstavljaju približnu procjenu memorijskih alokacija analiziranih metoda.

Korištenje InMemory baze podataka također ograničava mogućnost direktnog prenošenja rezultata na produkcijsko okruženje sa stvarnom relacijskom bazom podataka.

#### Zaključak

Na osnovu izvršenih mjerenja zaključila sam da je prva tehnika optimizacije ostvarila najdosljednije poboljšanje performansi u oba analizirana scenarija, uz najmanju količinu alocirane memorije i najveći indeks održavanja.

Druga tehnika optimizacije pokazala je da smanjenje količine dohvaćenih podataka ne mora nužno rezultirati boljim performansama u svakom testnom okruženju.

Treća verzija metode ostvarila je najmanju ciklomatsku kompleksnost i eliminisala redundantno određivanje iznosa članarine. Ovu verziju odabrala sam kao polaznu osnovu za narednu fazu refaktoringa, s ciljem dodatnog poboljšanja čitljivosti, modularnosti i održavanja koda.

---
## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `140aee1f`

Refaktoring sam izvršila nad metodom `CreateForUser3(Placanje placanje)`, koja predstavlja posljednju verziju metode nakon primjene svih tehnika code tuninga.

Cilj refaktoringa bio je poboljšati čitljivost, modularnost i održavanje koda uz očuvanje postojeće funkcionalnosti metode.

Rezultat refaktoringa je metoda `CreateForUserRefaktorisano(Placanje placanje)` sa šest pomoćnih metoda unutar klase `PlacanjeController`.

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu | Utjecaj na metrike glavne metode |
| :---: | :--- | :--- | :--- | :--- |
| **1.** | **Extract Method** | Metoda je preduga i obavlja više različitih odgovornosti (Long Method) | Izdvojene su pomoćne metode za dohvatanje korisnika, pripremu plaćanja, obračun članarine, spremanje podataka i obradu grešaka. | V(G) ↓, LOC ↓, MI ↑ |
| **2.** | **Replace Magic Literal** | Magični brojevi i ponovljeni literali | Uvedene su konstante `OsnovnaCijenaClanarine`, `StopaStudentskogPopusta`, `PorukaKorisnikNePostoji` i `PorukaUspjesnogPlacanja`. | V(G) bez promjene, poboljšana čitljivost i održavanje. |
| **3.** | **Replace Conditional with Guard Clauses** | Pojednostavljivanje uslovne logike | Uveden je rani povratak za nevalidan model korištenjem `if (!ModelState.IsValid)`. | Jednostavniji kontrolni tok i manja dubina ugniježđivanja. |
| **4.** | **Replace Anonymous Type with Named Type** | Neimenovane strukture podataka | Anonimni tip zamijenjen je imenovanim tipom `record PodaciZaPlacanje`. | V(G) bez promjene, poboljšana čitljivost i tipizacija. |
| **5.** | **Replace Loop with Pipeline** | Petlje koje se mogu pojednostaviti deklarativnim izrazima | Dvije ugniježđene `foreach` petlje zamijenjene su LINQ metodom `SelectMany()` i jednom petljom unutar pomoćne metode. | V(G) glavne metode smanjen uklanjanjem dvije petlje, LOC ↓. |
| **6.** | **Replace String Literal with nameof** | Korištenje fiksnih tekstualnih vrijednosti | Izraz `ModelState.Remove("Iznos")` zamijenjen je izrazom `ModelState.Remove(nameof(Placanje.Iznos))`. | V(G) bez promjene, jednostavnije održavanje koda. |

#### Pregled izdvojenih pomoćnih metoda

| Naziv metode | Odgovornost |
| :--- | :--- |
| `DohvatiPodatkeZaPlacanjeAsync()` | Dohvatanje potrebnih podataka o prijavljenom korisniku. |
| `PripremiPlacanje()` | Postavljanje identifikatora korisnika, statusa popusta i iznosa članarine. |
| `IzracunajIznosClanarine()` | Obračun konačnog iznosa članarine na osnovu studentskog statusa. |
| `SacuvajPlacanjeAsync()` | Spremanje plaćanja u bazu podataka i preusmjeravanje korisnika. |
| `PrikaziNevalidnoPlacanje()` | Priprema podataka i prikaz forme u slučaju nevalidnog modela. |
| `EvidentirajGreskePlacanja()` | Obrada i evidentiranje validacijskih grešaka. |

#### Izgled glavne metode nakon refaktoringa

```csharp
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
```

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

Refaktorisana metoda sadrži dvije tačke odlučivanja:

1. `if (korisnik == null)` – provjera postojanja korisnika.
2. `if (!ModelState.IsValid)` – provjera validnosti modela.

Ručni proračun McCabe metrike:

**V(G) = broj tačaka odlučivanja + 1**

**V(G) = 2 + 1 = 3**

Dobijena vrijednost odgovara rezultatu Visual Studio Code Metrics alata.

| Metrika (Code Metrics) | Poslije Code Tuninga (`CreateForUser3`) | Poslije Refaktoringa (`CreateForUserRefaktorisano`) | Promjena (Δ) |
| :--- | :---: | :---: | :---: |
| Maintainability Index | 48 | 66 | +18 |
| Cyclomatic Complexity | 7 | 3 | -4 |
| Class Coupling | 26 | 7 | -19 |
| Lines of Source Code | 59 | 19 | -40 |
| Lines of Executable Code | 25 | 7 | -18 |

**Screenshot Code Metrics alata nakon refaktoringa:**

![Code Metrics nakon refaktoringa](dodatak_izvjestaju/AzraNiksic/code_metrics_poslije.png)

#### Analiza promjena metrika

- **Maintainability Index:** Povećan je sa 48 na 66, odnosno za 18 bodova, što ukazuje na poboljšanje održavanja glavne metode.
- **Cyclomatic Complexity:** Smanjena je sa 7 na 3, što predstavlja smanjenje od približno 57,14%. Dio odluka premješten je u pomoćne metode.
- **Class Coupling:** Smanjen je sa 26 na 7, odnosno za približno 73,08%. Smanjena je direktna zavisnost glavne metode od drugih tipova.
- **Lines of Source Code:** Broj linija izvornog koda smanjen je sa 59 na 19, odnosno za približno 67,80%.
- **Lines of Executable Code:** Broj izvršnih linija koda smanjen je sa 25 na 7, što predstavlja smanjenje od 72%.

Navedena poboljšanja odnose se na glavnu analiziranu metodu. Dio kompleksnosti i linija koda raspoređen je između pomoćnih metoda, zbog čega smanjenje metrika glavne metode ne podrazumijeva jednako smanjenje ukupne kompleksnosti kontrolera.

### 4.3. Zaključak o refaktoringu

Primjenom šest tehnika refaktoringa unaprijedila sam strukturu, čitljivost i mogućnost održavanja analizirane metode. Izdvajanjem pojedinačnih odgovornosti u pomoćne metode postignuta je jasnija organizacija poslovne logike i omogućeno jednostavnije buduće proširivanje funkcionalnosti.

Najznačajnija poboljšanja ostvarena su povećanjem indeksa održavanja sa 48 na 66 i smanjenjem ciklomatske kompleksnosti sa 7 na 3. Smanjen je i broj direktnih zavisnosti glavne metode od drugih tipova, kao i broj izvršnih linija koda.

#### Završno poređenje svih verzija metode

| Metrika | Original | Tuning 1 | Tuning 2 | Tuning 3 | Refaktoring |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Maintainability Index | 47 | 49 | 48 | 48 | **66** |
| Cyclomatic Complexity | 8 | 8 | 8 | 7 | **3** |
| Class Coupling | 29 | 25 | 26 | 26 | **7** |
| Lines of Source Code | 52 | 53 | 59 | 59 | **19** |
| Lines of Executable Code | 27 | 24 | 25 | 25 | **7** |

Poređenjem svih verzija može se zaključiti da je prva tehnika code tuninga ostvarila najdosljednije poboljšanje izmjerenih performansi, dok je refaktoring ostvario najveće poboljšanje statičkih metrika glavne metode.

---