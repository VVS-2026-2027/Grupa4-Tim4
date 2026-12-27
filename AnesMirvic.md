# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** [Anes Mirvić]
* **Broj indeksa:** [18984]
* **Tim / Grupa:** [Tim 4 / Grupa 4]
* **Analizirana metoda:** `StatistikeNapretkaController.Edit(int id, StatistikeNapretka statistikeNapretka)` (POST) – izmjena statistike napretka uz provjeru prava pristupa i izračun BMI

---

## 0. Proširenje metode

Metoda nije proširivana: ručno izračunata ciklomatska kompleksnost originalne metode je **V(G) = 12** (≥ 7). Metoda sadrži `if` iskaze (provjera ID-a, postojanja korisnika, uloge trenera i vlasništva, visine, validnosti modela), `try/catch` za konkurentnu izmjenu, dvije ugniježđene `foreach` petlje (ispis grešaka modela) i algoritam preračunavanja **BMI = težina / (visina u m)²**, zaokružen na 2 decimale.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `[UPIŠI HASH commita sa Edit1]`

### 1.1. Poređenje ručnog proračuna i IDE alata

Ručni proračun (tačke odlučivanja): `if (id != …)` (1), `if (korisnik == null)` (2), `if (IsInRole("Trener"))` (3), `trener == null` (4), `|| IdTrenera != …` (5), `if (visinaMetri > 0)` (6), `if (ModelState.IsValid)` (7), `catch` (8), `if (!Exists)` (9), vanjski `foreach` (10), unutrašnji `foreach` (11) → **V(G) = 11 + 1 = 12**. Provjera preko grafa: **V(G) = E − N + 2 = 31 − 21 + 2 = 12**.

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `12` | `12` | Nema razlike: ručni proračun i Code Metrics daju istu vrijednost (operator `?.` VS ovdje ne broji kao zasebnu odluku). |
| **Broj linija koda (LOC)** | - | `72` (source) / `31` (izvršnih) | - |
| **Indeks održavanja (MI)** | - | `44` | Najniži MI od svih akcija u kontroleru (prosjek klase je 55). |
| **Dubina nasljeđivanja / Coupling** | - | DIT `3` (klasa) / Class Coupling `36` | Metoda zavisi od 36 klasa. |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Kontrolni graf (CFG):** 21 čvor (N1–N20 + KRAJ), 31 grana. Romboidi su odluke, žuti romboidi petlje.
  ![Kontrolni graf](dodatak_izvjestaju/AnesMirvic/kontrolni_graf.png)
* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics - prije](dodatak_izvjestaju/AnesMirvic/code_metrics_prije.png)
* **Raspisane putanje u kontrolnom grafu (osnovni skup nezavisnih putanja, V(G) = 12):**
  1. **P1 (ID se ne poklapa):** `N1 → N2 → KRAJ`
  2. **P2 (korisnik ne postoji, 1 greška):** `N1 → N3 → N4 → N12 → N17 → N18 → N19 → N18 → N17 → N20 → KRAJ`
  3. **P3 (prijavljeni trener nije u bazi):** `N1 → N3 → N5 → N6 → N8 → KRAJ`
  4. **P4 (trener tuđeg korisnika):** `N1 → N3 → N5 → N6 → N7 → N8 → KRAJ`
  5. **P5 (trener svog korisnika, uspješno snimanje):** `N1 → N3 → N5 → N6 → N7 → N9 → N10 → N12 → N13 → KRAJ`
  6. **P6 (administrator, uspješno snimanje):** `N1 → N3 → N5 → N9 → N10 → N12 → N13 → KRAJ`
  7. **P7 (visina korisnika 0):** `N1 → N3 → N5 → N9 → N11 → N12 → N17 → N18 → N19 → N18 → N17 → N20 → KRAJ`
  8. **P8 (konkurentna izmjena, zapis obrisan):** `… → N12 → N13 → N14 → N15 → KRAJ`
  9. **P9 (konkurentna izmjena, zapis postoji):** `… → N12 → N13 → N14 → N16 → KRAJ` (izuzetak se prosljeđuje)
  10. **P10 (vanjska petlja više iteracija):** `… → N17 → N18 → N19 → N18 → N17 → N18 → N19 → N18 → N17 → N20 → KRAJ`
  11. **P11 (unutrašnja petlja 0 i 2 iteracije):** `… → N17 → N18 → N17` (ključ bez greške) i `… → N18 → N19 → N18 → N19 → N18` (dvije greške na istom ključu)
  12. **P12 (vanjska petlja 0 iteracija):** `N12 → N17 → N20` – **neizvodljiva**: grana F na N12 (`ModelState.IsValid == false`) znači da `ModelState` sadrži bar jedan unos (grešku ili nevalidiran unos), pa vanjska petlja uvijek ima bar jednu iteraciju.

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** `[V(G) = 12 svrstava metodu u umjereno složene (preporučena granica je 10), jer jedna metoda istovremeno radi provjeru prava pristupa, izračun BMI, snimanje u bazu, obradu konkurentne izmjene i ispis grešaka. Indeks održavanja (MI = 44, najniži u kontroleru) i coupling (36) pokazuju da je metoda vezana za mnogo klasa (DbContext, ModelState, SelectList, ClaimsPrincipal), a dio logike (izračun BMI, provjera visine, punjenje padajućeg menija) je dupliciran i u metodi Create. Za potpuno testiranje potrebno je najmanje 11 izvodljivih nezavisnih putanja, što pokazuje da bi izdvajanje odgovornosti u manje metode olakšalo održavanje i testiranje.]`

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `[UPIŠI HASH]`

Testovi su u fajlu `OptiShapeTestsAnes/Projekat2/EditWhiteBoxTests.cs` (MSTest, EF Core InMemory baza, Moq za `UserManager`). Iznad svakog testa je komentar sa white box tehnikom i slučajem. Izmjerena pokrivenost metode `Edit` (coverlet): **100 % linija/iskaza** i **95,45 % grana (21/22)**. Jedina nepokrivena grana je `null` grana operatora `?.` u `User.Identity?.Name`, koja je **neizvodljiva**: do te linije se dolazi samo ako `User.IsInRole("Trener")` vrati `true`, a to je moguće samo kada prijavljeni korisnik ima identitet (`Identity != null`).

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | / | Svi testovi zajedno (TC-01 do TC-10) izvršavaju svaki iskaz, uključujući `throw;` (100 % linija) |
| **Branch (Decision) coverage** | Da | Sve odluke D1–D8 pokrivene u T i F; neizvodljiva je samo `null` grana od `User.Identity?.Name` (21/22 grane). | `Edit_IdSeNePoklapa_VracaNotFound`, `Edit_KorisnikNePostoji_VracaFormuSaJednomGreskom`, `Edit_TrenerSvogKorisnika_RacunaBmiISnima`, `Edit_Administrator_RacunaBmiPremaVisini`, `Edit_VisinaKorisnikaNula_VracaFormuSaGreskomVisine`, `Edit_ZapisObrisanUMedjuvremenu_VracaNotFound`, `Edit_KonkurentnaIzmjenaPostojecegZapisa_BacaIzuzetak` |
| **Condition coverage** | Da | Složeni uslov `trener == null \|\| korisnik.IdTrenera != trener.IdKorisnika`: svaki atomski uslov je bar jednom T i bar jednom F. | `Edit_TrenerNijeUBazi_VracaForbid`, `Edit_TrenerTudjegKorisnika_VracaForbid`, `Edit_TrenerSvogKorisnika_RacunaBmiISnima` |
| **MCDC coverage** | Da | Za `A \|\| B` dovoljna su 3 slučaja: (A=T) → Forbid; (A=F, B=T) → Forbid; (A=F, B=F) → nastavak. Par 1–3 pokazuje nezavisni uticaj A, par 2–3 nezavisni uticaj B. | Ista 3 testa kao kod Condition coverage |
| **Loop coverage** | Da | Vanjska petlja: 1 i 3 iteracije (0 iteracija je neizvodljivo, vidi P12). Unutrašnja petlja: 0, 1 i 2 iteracije. | `Edit_KorisnikNePostoji_VracaFormuSaJednomGreskom`, `Edit_VisinaKorisnikaNula_VracaFormuSaGreskomVisine`, `Edit_ViseGresakaUModelu_PetljeProlazeKrozSveGreske` |
| **Data flow coverage** | Da | Def-use parovi: `korisnik` (def N3 → use N5, N7, N9), `visinaMetri` (def N9 → c-use N10, p-use N9), `statistikeNapretka.Bmi` (def N10 → use pri snimanju/u testu), `trener` (def N6 → p-use N6, N7). | `Edit_Administrator_RacunaBmiPremaVisini` (2 slučaja), `Edit_TrenerSvogKorisnika_RacunaBmiISnima`, `Edit_TrenerTudjegKorisnika_VracaForbid`, `Edit_VisinaKorisnikaNula_VracaFormuSaGreskomVisine` |
| **Path coverage** | Da (Basis Path) | Iscrpno testiranje svih putanja nije moguće zbog petlji, pa je pokriven osnovni skup nezavisnih putanja P1–P11 (P12 je neizvodljiva). | Svi testovi TC-01 do TC-10 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `Edit_IdSeNePoklapa_VracaNotFound` | `id = 99`, `IdZapisa = 1` | `NotFoundResult` | P1: `N1 → N2` |
| **TC-02** | `Edit_KorisnikNePostoji_VracaFormuSaJednomGreskom` | Administrator, `IdKorisnika = 999` | `ViewResult`, 1 greška "Korisnik nije pronađen." | P2: `N3(T) → N4 → N12(F) → petlje 1×1` |
| **TC-03** | `Edit_TrenerNijeUBazi_VracaForbid` | Uloga Trener, email kojeg nema u tabeli Korisnik | `ForbidResult` | P3, MC/DC A=T: `N5 → N6(T) → N8` |
| **TC-04** | `Edit_TrenerTudjegKorisnika_VracaForbid` | Trener 2, korisnik trenera 1 | `ForbidResult` | P4, MC/DC A=F, B=T: `N6(F) → N7(T) → N8` |
| **TC-05** | `Edit_TrenerSvogKorisnika_RacunaBmiISnima` | Trener 1, korisnik trenera 1, težina 81, visina 180 | `RedirectToAction`, BMI = 25.00 snimljen u bazi | P5, MC/DC A=F, B=F: `N7(F) → N9(T) → N10 → N12(T) → N13` |
| **TC-06** | `Edit_Administrator_RacunaBmiPremaVisini` (DataRow ×2) | Admin; 72 kg / 180 cm i 60 kg / 165 cm | `RedirectToAction`, BMI 22.22 i 22.04, poruka uspjeha | P6: `N5(F) → N9(T) → N10 → N12(T) → N13`; data flow `visinaMetri` |
| **TC-07** | `Edit_VisinaKorisnikaNula_VracaFormuSaGreskomVisine` | Admin, korisnik s visinom 0 | `ViewResult`, greška "Visina korisnika nije validna.", BMI ostaje 0 | P7: `N9(F) → N11 → N12(F) → petlje` |
| **TC-08** | `Edit_ViseGresakaUModelu_PetljeProlazeKrozSveGreske` | `Datum` bez greške, greška na `Tezina`, korisnik 999 (+1 greška na `IdKorisnika`) | `ViewResult`, 3 ključa, 3 greške | P10, P11: vanjska petlja 3×, unutrašnja 0×, 1×, 2× |
| **TC-09** | `Edit_ZapisObrisanUMedjuvremenu_VracaNotFound` | `IdZapisa = 50` koji ne postoji u bazi | `DbUpdateConcurrencyException` → `NotFoundResult` | P8: `N13 → N14(T) → N15` |
| **TC-10** | `Edit_KonkurentnaIzmjenaPostojecegZapisa_BacaIzuzetak` | Postojeći zapis, kontekst koji pri snimanju baca `DbUpdateConcurrencyException` | Izuzetak `DbUpdateConcurrencyException` se prosljeđuje | P9: `N13 → N14(F) → N16` |
| **TC-11** | `SveVerzije_IstiRezultatKaoOriginal` (DataRow ×4) | 6 scenarija nad `Edit2`, `Edit3`, `Edit4`, `EditRefaktorisano` | Isti tip rezultata, BMI i broj grešaka kao original | Regresija nakon code tuninga i refaktoringa |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  ![Test Runner i Code Coverage](dodatak_izvjestaju/AnesMirvic/testovi_i_pokrivenost.png)

---
## 3. Code Tuning

**Git commit hash (nakon code tuninga):** `[UPIŠI HASH]`

Sve verzije su u `Controllers/StatistikeNapretkaController.cs` i označene sa `[NonAction]` (nisu web akcije). Originalna akcija `Edit` nije mijenjana. Mjerenje radi test `OptiShapeTestsAnes/Projekat2/EditBenchmark.cs`: zagrijavanje svih verzija (500 iteracija), zatim **3 kruga × 5000 iteracija** po verziji, a u svakoj iteraciji se izvrše 3 scenarija (trener – uspjeh, administrator – uspjeh, nevalidna visina). Vrijeme se mjeri sa `Stopwatch`, a memorija sa `GC.GetTotalAllocatedBytes(true)`. Prikazan je prosjek krugova.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja (5000 iteracija × 3 kruga)

| Verzija metode | Primijenjena tehnika code tuninga | Vrijeme (`ms/iter`) | Ukupno vrijeme (`ms`) | Alocirana memorija (`KB/iter`) | McCabe ($V(G)$) ručno / VS | Maintainability Index (MI) | LOC |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **`Edit1()`** | Baseline (kopija originalne metode) | `0.3256` | `1627.8` | `101.45` | `12` / `12` | `45` | `76` |
| **`Edit2()`** | **T1 – Minimizacija posla unutar petlje:** skupa I/O operacija `Console.WriteLine` izbačena iz ugniježđene petlje; poruke se skupljaju u `StringBuilder` i ispisuju jednim pozivom | `0.3499` | `1749.3` | `101.83` | `12` / `12` | `44` | `72` |
| **`Edit3()`** | **T2 – Smanjenje obima učitanih podataka:** `AsNoTracking()` + projekcija `Select(...)` samo na kolone koje se koriste (`IdTrenera`, `Visina`, `IdKorisnika`) | `0.3420` | `1710.1` | `106.18` | `12` / `12` | `43` | `78` |
| **`Edit4()`** | **T3 – Spajanje upita (jamming):** korisnik i prijavljeni trener dohvataju se jednim upitom; uloga se provjerava jednom i pamti u varijabli | `0.3232` | `1616.1` | `100.05` | `15` / `15` | `41` | `80` |

> Napomena: vrijednosti u tabeli su izmjerene pokretanjem testa `Edit_MjerenjePerformansi` u Visual Studiju (Test Explorer, Debug build). Rezultat za `EditRefaktorisano`: `1600.5 ms`, `0.3201 ms/iter`, `96.90 KB/iter`.
> ![Benchmark](dodatak_izvjestaju/AnesMirvic/benchmark.png)

### 3.2. Diskusija rezultata

* **T1 (`Edit2`)** je u ovom mjerenju bila **sporija za oko 7 %** (0.3256 → 0.3499 ms/iter), uz praktično istu memoriju (+0.4 %). U testu se ispis preusmjerava u `TextWriter.Null`, pa je `Console.WriteLine` gotovo besplatan, a `StringBuilder` dodaje vlastiti posao (alokaciju i spajanje). Ušteda od ove tehnike vidljiva je tek kada ispis ide na stvarnu konzolu ili u log fajl i kada model ima mnogo grešaka. V(G) se nije promijenio (12), jer su petlje ostale.
* **T2 (`Edit3`)** je u testnom okruženju također **sporija** (0.3420 ms/iter, +5 %) i troši najviše memorije (106.18 KB/iter, +4.7 %). Testovi koriste EF Core **InMemory** bazu, gdje nema mrežnog prenosa ni SQL-a, pa projekcija u anonimni tip samo dodaje posao. Na pravom SQL Serveru ista tehnika šalje manje kolona i preskače praćenje entiteta (*change tracking*), što je razlog zašto je zadržana. Ovo pokazuje da efekat code tuninga zavisi od okruženja i da se mora mjeriti, a ne pretpostavljati.
* **T3 (`Edit4`)** je jedina tuning verzija koja je **brža od originala** (0.3232 ms/iter, −0.7 %) i troši manje memorije (100.05 KB/iter, −1.4 %), jer se za trenera umjesto 2 upita radi samo 1. Cijena je **veća ciklomatska kompleksnost (12 → 15)**, jer novi uslovi (`jeTrener ? … : null`, `||` i `&&` u upitu) dodaju tačke odlučivanja.
* **Utjecaj na McCabe i MI:** tehnike T1 i T2 ne mijenjaju strukturu odluka (V(G) = 12), dok T3 povećava V(G) na 15 i snižava MI sa 45 na 41 (najniži od svih verzija). Kod je brži, ali teži za čitanje, što je klasičan kompromis code tuninga i razlog za fazu 4 (refaktoring).

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[UPIŠI HASH]`

Refaktoring polazi od `Edit4()` (zadržava spojeni upit i `AsNoTracking`). Rezultat je metoda `EditRefaktorisano()` sa pomoćnim metodama u istom kontroleru. Test `SveVerzije_IstiRezultatKaoOriginal` potvrđuje da je ponašanje ostalo isto.

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu | Utjecaj na metrike glavne metode |
| :---: | :--- | :--- | :--- | :--- |
| **1.** | **Extract Method** | Metoda je preduga / radi više stvari (Long Method) | Izdvojene metode `DohvatiKorisnikaITreneraAsync`, `PostaviBmiIliGresku`, `SnimiIzmjenuAsync`, `ZabiljeziGreskeModela`, `PopuniPadajuciMeniKorisnikaAsync` i `IzracunajBmi`. | V(G) ↓ (odluke za visinu, catch/if i petlje prelaze u pomoćne metode), LOC ↓, MI ↑ |
| **2.** | **Decompose Conditional** | Složen uslovni izraz (Complex Conditional) | Uslov `trener == null \|\| korisnik.IdTrenera != trener.IdKorisnika` zamijenjen metodom `SmijeUredjivati(korisnik, trener, jeTrener)`, čije ime objašnjava pravilo. | V(G) −1 (`\|\|` prelazi u `SmijeUredjivati`), MI ↑ |
| **3.** | **Replace Nested Conditional with Guard Clauses** | Duboko ugniježđeni if/else blokovi | U `PostaviBmiIliGresku` umjesto `if/else` unutar `else` koriste se rane `return` provjere (korisnik ne postoji → visina nevalidna → računaj BMI). | Uklanja ugniježđeni `else`; manja dubina ugnježđivanja, MI ↑ |
| **4.** | **Replace Magic Literal (konstante)** | Magični stringovi / ponovljeni literali | Uvedene konstante `UlogaTrener`, `KljucKorisnik`, `PorukaKorisnikNijePronadjen`, `PorukaNevalidnaVisina` i `PorukaIzmjenaUspjesna`. | V(G) bez promjene; manje ponovljenih literala (Halstead volumen ↓), MI ↑ |
| **5.** | **Replace Loop with Pipeline (LINQ)** | Petlja koja se može zamijeniti deklarativnim izrazom | Dvije ugniježđene `foreach` petlje zamijenjene jednim `SelectMany(...)` izrazom i `string.Join`. | V(G) −2 (dvije `foreach` odluke nestaju), LOC ↓ |
| **6.** | **Replace Anonymous Type with Named Type (record)** | Loše imenovani / neimenovani podaci | Anonimni tip iz upita zamijenjen tipom `record OsobaPodaci(IdKorisnika, Email, IdTrenera, Visina)`. | V(G) bez promjene; čitljivost i tipizacija |
| **7.** | **Exception filter umjesto if/else + throw** | Komplikovana obrada izuzetaka | `catch (DbUpdateConcurrencyException) when (!StatistikeNapretkaExists(...))`: izuzetak se automatski prosljeđuje kada zapis postoji, bez `else throw;`. | V(G) −1 (nestaje `if/else` u `catch`), LOC ↓ |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

Ručno: `EditRefaktorisano` ima odluke `if (id != …)`, `if (korisnik != null && !SmijeUredjivati(...))` (if + &&) i `if (ModelState.IsValid)` → **V(G) = 4 + 1 = 5**.

| Metrika (Code Metrics) | Poslije Code Tuninga (`Edit4`) | Poslije Refaktoringa (`EditRefaktorisano`) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `15` ručno / `15` VS | `5` ručno / `5` VS | **`-10`** |
| **Broj linija koda (LOC)** | `80` | `21` | **`-59`** |
| **Indeks održavanja (MI)** | `41` | `60` | **`+19`** |
| **Class Coupling** | `36` | `12` | **`-24`** |
| **Vrijeme / memorija (benchmark)** | `0.3232 ms`, `100.05 KB` | `0.3201 ms`, `96.90 KB` | −1 % vremena, −3 % memorije |

 **Screenshot finalnog stanja Code Metrics alata:**
  ![Code Metrics - poslije](dodatak_izvjestaju/AnesMirvic/code_metrics_poslije.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** `[Refaktoring je smanjio ciklomatsku kompleksnost glavne metode sa 15 (Edit4) na 5, jer je svaka odgovornost (dohvat podataka, pravilo pristupa, izračun BMI, snimanje, ispis grešaka, padajući meni) izdvojena u kratku metodu s jasnim imenom, pa je MI porastao sa 41 na 60, LOC pao sa 80 na 21, a coupling sa 36 na 12 (sve izdvojene metode imaju V(G) ≤ 6 i MI ≥ 60). Performanse postignute code tuningom su zadržane i čak poboljšane: EditRefaktorisano je najbrža (0.3201 ms/iter) i najštedljivija (96.90 KB/iter) verzija, jer je zadržan spojeni upit iz T3, a petlje su zamijenjene LINQ izrazom. Ista white box regresija (TC-11) prolazi za sve verzije, što dokazuje da tuning i refaktoring nisu promijenili ponašanje metode.]`
