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