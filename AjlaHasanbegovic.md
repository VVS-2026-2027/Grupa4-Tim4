# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Ajla Hasanbegović
* **Broj indeksa:** 19417
* **Tim / Grupa:** Tim 4 Grupa 4
* **Analizirana metoda:** `StatistikeNapretkaController.Create()`

---

## 0. Proširenje metode

Metoda `StatistikeNapretkaController.Create()` je proširena kao metoda `Create1` dodavanjem provjere postojanja korisnika u bazi, validacije visine i težine, izračuna BMI vrijednosti i kategorizacije (`Pothranjenost`, `Normalna tjelesna masa`, `Povećana tjelesna masa`), te ugniježđene `foreach` petlje za ispis grešaka iz `ModelState` u konzolu. Time je ciklomatska kompleksnost povećana sa **6** na **9** ($V(G) \ge 7$), a metoda se uspješno kompajlira.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `17ca379`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 9 | 9 | Identično (predikatni čvorovi + 1) |
| **Broj linija koda (LOC)** | - | 51 (22 izvršnih) | - |
| **Indeks održavanja (MI)** | - | 48 | - |
| **Dubina nasljeđivanja / Coupling** | - | - / 31 | Class Coupling = 31 |

### 1.2. Kontrolni graf i IDE Code Metrics
- **Rukom nacrtan kontrolni graf (CFG):**

![Kontrolni graf (CFG) za Create1](dodatak_izvjestaju/ajla_hasanbegovic/Graf.jpg)

- **Screenshot IDE Code Metrics alata:**

![Code Metrics Results](dodatak_izvjestaju/ajla_hasanbegovic/Metrics.png)

- **Raspisane putanje u kontrolom grafu:**
  1. `1 -> 2 -> 3 -> 10 -> 12 -> 13 -> 14` (`korisnik == null` -> `ModelState` nevalidan -> petlja ispisa grešaka -> `SelectList` -> `View`)
  2. `1 -> 2 -> 4 -> 5 -> 10 -> 12 -> 13 -> 14` (`korisnik != null` -> `visinaMetri <= 0 || Tezina <= 0` -> greška -> petlja -> `SelectList` -> `View`)
  3. `1 -> 2 -> 4 -> 6 -> 7 -> 10 -> 11` (`visinaMetri > 0 && Tezina > 0`, `Bmi < 18.5` -> `Pothranjenost` -> `SaveChangesAsync` -> `RedirectToAction("Index")`)
  4. `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 11` (`visinaMetri > 0 && Tezina > 0`, `18.5 <= Bmi < 25.0` -> `Normalna tjelesna masa` -> `RedirectToAction("Index")`)
  5. `1 -> 2 -> 4 -> 6 -> 9 -> 10 -> 11` (`visinaMetri > 0 && Tezina > 0`, `Bmi >= 25.0` -> `Povećana tjelesna masa` -> `RedirectToAction("Index")`)
  6. `1 -> 2 -> 3 -> 10 -> 12 -> 13 -> 12 -> 13 -> 14` (više grešaka u `ModelState` -> više iteracija u ugniježđenoj `foreach` petlji -> `View`)

### 1.3. Diskusija kvaliteta koda
**Kratka analiza (maksimalno 3 rečenice):** Metoda `Create1` ima ciklomatsku kompleksnost **9** i indeks održavanja **48** zbog kombinacije validacije korisnika, uslova za izračun BMI kategorije i ugniježđene `foreach` petlje za logovanje grešaka. Zbog toga su njena čitljivost i održivost smanjene, a za potpuno testiranje svih grana potrebno je više specifičnih testnih slučajeva. Izdvajanjem pojedinih cjelina u pomoćne metode moguće je značajno smanjiti kompleksnost i poboljšati indeks održavanja.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `bbd2ede`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | Da | / | `Create1_KorisnikNePostoji_VracaViewSaGreskom`, `Create1_ValidanUnos_BmiPothranjenost`, `Create1_ValidanUnos_BmiNormalan`, `Create1_ValidanUnos_BmiPovecanaMasa` |
| **Branch (Decision) coverage** | Da | / | `Create1_KorisnikNePostoji_VracaViewSaGreskom`, `Create1_NevalidnaVisina_VracaViewSaGreskom`, `Create1_ValidanUnos_BmiPothranjenost`, `Create1_ValidanUnos_BmiNormalan`, `Create1_ValidanUnos_BmiPovecanaMasa` |
| **Condition coverage** | Da | / | `Create1_NevalidnaVisina_VracaViewSaGreskom`, `Create1_NevalidnaTezina_VracaViewSaGreskom`, `Create1_ValidanUnos_BmiPothranjenost` |
| **MCDC coverage** | Da | / | `Create1_NevalidnaVisina_VracaViewSaGreskom` (`F && T`), `Create1_NevalidnaTezina_VracaViewSaGreskom` (`T && F`), `Create1_ValidanUnos_BmiPothranjenost` (`T && T`) |
| **Loop coverage** | Da | / | `Create1_KorisnikNePostoji_VracaViewSaGreskom` (1 greška), `Create1_ViseGresakaUModelState_VracaView` (više iteracija) |
| **Data flow coverage** | Da | / | `Create1_ValidanUnos_BmiPothranjenost` (definicija i upotreba `visinaMetri` i `Bmi`) |
| **Path coverage** | Ne | Prevelik/promjenjiv broj puteva zbog ugniježđene `foreach` petlje nad `ModelState` | / |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `Create1_KorisnikNePostoji_VracaViewSaGreskom` | `IdKorisnika = 999, Tezina = 70` | Vraća `ViewResult`, `ModelState` nevalidan, greška za `IdKorisnika` | `1 -> 2 -> 3 -> 10 -> 12 -> 13 -> 14` |
| **TC-02** | `Create1_NevalidnaVisina_VracaViewSaGreskom` | `IdKorisnika = 1, Visina = 0, Tezina = 70` | Vraća `ViewResult`, `ModelState` nevalidan | `1 -> 2 -> 4 -> 5 -> 10 -> 12 -> 13 -> 14` (`F && T`) |
| **TC-03** | `Create1_NevalidnaTezina_VracaViewSaGreskom` | `IdKorisnika = 2, Visina = 180, Tezina = 0` | Vraća `ViewResult`, `ModelState` nevalidan | `1 -> 2 -> 4 -> 5 -> 10 -> 12 -> 13 -> 14` (`T && F`) |
| **TC-04** | `Create1_ValidanUnos_BmiPothranjenost` | `IdKorisnika = 3, Visina = 180, Tezina = 55` | `RedirectToAction("Index")`, `Bmi = 16.98`, `Pothranjenost` | `1 -> 2 -> 4 -> 6 -> 7 -> 10 -> 11` |
| **TC-05** | `Create1_ValidanUnos_BmiNormalan` | `IdKorisnika = 4, Visina = 180, Tezina = 75` | `RedirectToAction("Index")`, `Bmi = 23.15`, `Normalna tjelesna masa` | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 11` |
| **TC-06** | `Create1_ValidanUnos_BmiPovecanaMasa` | `IdKorisnika = 5, Visina = 180, Tezina = 90` | `RedirectToAction("Index")`, `Bmi = 27.78`, `Povećana tjelesna masa` | `1 -> 2 -> 4 -> 6 -> 9 -> 10 -> 11` |
| **TC-07** | `Create1_ViseGresakaUModelState_VracaView` | `IdKorisnika = 999` + dodatne greške (`Datum`, `Tezina`) | Vraća `ViewResult`, `ModelState.ErrorCount >= 3` | `1 -> 2 -> 3 -> 10 -> 12 -> 13 -> 12 -> 13 -> 14` |

### 2.3. Dokaz izvršavanja i pokrivenosti
**Screenshot Test Runner-a i Code Coverage alata:**

![Rezultati unit testova u Test Exploreru](dodatak_izvjestaju/ajla_hasanbegovic/Testovi.png)

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` (`200` iteracija uz prethodni *warm-up* poziv nad EF Core InMemory bazom)

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `17ca379` | Početno stanje metode `Create1` | `265.00 ms` (prosjek `1.3250 ms`) | `/` | 9 | 48 |
| **1. `AsNoTracking` + uklanjanje `foreach`** | `d4c2107` | Dodan `AsNoTracking()` pri čitanju korisnika i uklonjena suvišna `foreach` petlja | `337.04 ms` (prosjek `1.6852 ms`) | `/` | 7 | 50 |
| **2. Projekcija samo kolone `Visina`** | `d4c2107` | Umjesto cijelog entiteta `Korisnik` upitom se dohvaća samo `Visina` | `250.25 ms` (prosjek `1.2512 ms`) | `/` | 7 | 50 |
| **3. Lokalne varijable i `switch` izraz** | `d4c2107` | Korištene lokalne varijable (`tezina`, `bmi`) i `switch` izraz za kategoriju | `383.00 ms` (prosjek `1.9150 ms`) | `/` | 5 | 50 |

**Screenshot benchmark mjerenja (`Stopwatch`):**

![Benchmark rezultati](dodatak_izvjestaju/ajla_hasanbegovic/benchmark.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
**Git commit hash sa implementiranim promjenama:** `d4c2107`
**Kratka analiza (maksimalno 4 rečenice):** Najbolje vrijeme izvršavanja postigla je metoda `Create3` (`250.25 ms`, prosječno `1.2512 ms` po pozivu), što predstavlja ubrzanje od `5.57%` u odnosu na baseline `Create1` zahvaljujući projekciji samo kolone `Visina`. Varijante `Create2` i `Create4` su u ovom mjerenju bile sporije zbog manjeg broja iteracija i normalnog jittera/rada garbage collectora kod InMemory baze. Uklanjanjem ugniježđene `foreach` petlje i zamjenom `if/else if` lanca sa `switch` izrazom ciklomatska kompleksnost je smanjena sa **9** na **5**, dok je indeks održavanja porastao sa **48** na **50**. Class Coupling je također smanjen sa **31** na **24–25**.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `[unijeti hash nakon refaktoringa]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `Replace Magic Number with Symbolic Constant` | Magični brojevi | Uvedene konstante `CentimetriUMetre`, `BmiPragPothranjenost` i `BmiPragNormalno` |
| **2.** | `Extract Method` | Preduga metoda / više odgovornosti | Izdvojene pomoćne metode `ValidirajIIzracunajBmi` i `PopuniKorisnikeZaView` |
| **3.** | `Replace Nested Conditional with Guard Clauses` | Duboko ugniježđivanje | Dodani rani povratci (`return View(...)`) kad korisnik ne postoji ili je `ModelState` nevalidan |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3 — `Create4`) | Poslije Refaktoringa (Faza 4 — `CreateRefactored`) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 5 | 4 | -1 |
| **Broj linija koda (LOC)** | 51 (21 izvršnih) | 32 (16 izvršnih) | -19 |
| **Indeks održavanja (MI)** | 50 | 54 | +4 |

**Pomoćne metode nakon refaktoringa:**
- `ValidirajIIzracunajBmi`: MI = **66**, $V(G)$ = **3**, LOC = **16** (6 izvršnih), Class Coupling = **3**
- `PopuniKorisnikeZaView`: MI = **74**, $V(G)$ = **1**, LOC = **8** (3 izvršne), Class Coupling = **15**

**Screenshot finalnog stanja Code Metrics alata:**

![Finalni Code Metrics Results](dodatak_izvjestaju/ajla_hasanbegovic/Metrics.png)

### 4.3. Zaključak o refaktoringu
**Kratka analiza (maksimalno 3 rečenice):** Refaktoringom je ciklomatska kompleksnost glavne metode smanjena sa **5** na **4**, broj linija koda (LOC) sa **51** na **32**, a indeks održavanja (MI) povećan sa **50** na **54** (uz smanjenje Class Couplinga sa **25** na **21**). Izdvojene pomoćne metode `ValidirajIIzracunajBmi` (MI = **66**) i `PopuniKorisnikeZaView` (MI = **74**) imaju visoke indekse održavanja i jasnu pojedinačnu odgovornost. Uvođenjem simboličkih konstanti i guard klauza kod je postao znatno čitljiviji i lakši za održavanje i buduće izmjene.