# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** [Almedin Šehić]
* **Broj indeksa:** [19162]
* **Tim / Grupa:** [Tim 4/ Grupa 4]
* **Analizirana metoda:** `HomeController.IzborTrenera()` 


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

U slučaju da je kompleksnost odabrane metode manja od 7, potrebno je proširiti i obrazložiti na koji je način to urađeno. Metoda mora da se kompajlira. 

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** `[b6989aa ]`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `[22]` | `[9]` | `[Razlika postoji ako se u IDE alatu analizira starija/kraća verzija metode. Za dostavljeni puni kod metode IzborTrenera(), ručni proračun daje 22 (početna vrijednost 1 + 21 tačka odlučivanja: if, foreach, `]` |
| **Broj linija koda (LOC)** | - | `[40]` | - |
| **Indeks održavanja (MI)** | - | `[51]` | - |
| **Dubina nasljeđivanja / Coupling** | - | `[0/25]` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 
  *(slika)*
* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics](slike/ss1.png)
* **Raspisane putanje u kontrolom grafu:**
  
Na osnovu nacrtanog kontrolnog grafa (CFG), identifikovane su sljedeće nezavisne putanje izvršenja na kojima se baziraju *white-box* unit testovi:
  1. **P1 (Prazan email):** `1 -> 2 -> KRAJ` (`userEmail` je `null` ili prazan string $\rightarrow$ redirect na Login).
  2. **P2 (Korisnik ne postoji u bazi):** `1 -> 3 -> 4 -> KRAJ` (`korisnik == null` $\rightarrow$ `NotFound()`).
  3. **P3 (Korisnik već ima dodijeljenog trenera):** `1 -> 3 -> 5 -> 6 -> KRAJ` (`IdTrenera != null` $\rightarrow$ redirect na Dashboard).
  4. **P4 (Korisnik je Administrator ili Trener):** `1 -> 3 -> 5 -> 7 -> 8 -> KRAJ` (`IsInRole("Administrator")` ili `IsInRole("Trener")` $\rightarrow$ redirect na Dashboard).
  5. **P5 (Korisnik nije definisao cilj):** `1 -> 3 -> 5 -> 7 -> 9 -> 10 -> KRAJ` (`Cilj` je prazan/whitespace $\rightarrow$ greška i redirect na Dashboard).
  6. **P6 (Nema Identity korisnika niti trenera u bazi):** `1 -> 3 -> 5 -> 7 -> 9 -> 11 -> 16 -> 23 -> 24 -> KRAJ` (obje petlje se ne izvršavaju $\rightarrow$ `trenerVMs.Count == 0`, greška i redirect na Dashboard).
  7. **P7 (Identity korisnik bez emaila):** `1 -> ... -> 11 -> 12 -> 11 -> ... -> 23 -> 24 -> KRAJ` (preskakanje korisnika zbog praznog emaila).
  8. **P8 (Identity korisnik nema rolu "Trener"):** `1 -> ... -> 11 -> 12 -> 13 -> 14 -> 13 -> 11 -> ... -> 23 -> 24 -> KRAJ`.
  9. **P9 (Identity korisnik ima rolu "Trener", ali je sam sebi trener):** `1 -> ... -> 11 -> 12 -> 13 -> 14 -> 15 -> 11 -> 16 -> 17 -> 16 -> ... -> 23 -> 24 -> KRAJ`.
  10. **P10 (Trener nema definisan cilj):** `1 -> ... -> 16 -> 17 -> 18 -> 16 -> ... -> 23 -> 24 -> KRAJ`.
  11. **P11 (Cilj trenera se ne poklapa sa ciljem korisnika):** `1 -> ... -> 16 -> 17 -> 18 -> 19 -> 16 -> ... -> 23 -> 24 -> KRAJ`.
  12. **P12 (Trener je popunio maksimalan broj korisnika >= 10):** `1 -> ... -> 16 -> 17 -> 18 -> 19 -> 20 -> 16 -> ... -> 23 -> 24 -> KRAJ`.
  13. **P13 (Uspješan pronalazak i prikaz dostupnog trenera):** `1 -> ... -> 11 -> 12 -> 13 -> 14 -> 15 -> 11 -> 16 -> 17 -> 18 -> 19 -> 20 -> 21 -> 22 -> 16 -> 23 -> 25 -> KRAJ` (vraća `View(trenerVMs)` sa sortiranim trenerima i izračunatom ocjenom).

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** `[Dobijene vrijednosti ukazuju da metoda IzborTrenera() ima umjereno nisku održivost (MI = 51) i visoku povezanost sa drugim klasama (Class Coupling = 25), što je rezultat velikog broja ugniježdenih petlji, provjera i direktnih upita prema bazi podataka (N+1 problem). Zbog visoke ciklomatske kompleksnosti i velikog broja tačaka odlučivanja, metoda je teška za testiranje jer zahtijeva veliki broj testnih slučajeva kako bi se pokrile sve nezavisne putanje izvršenja. Refaktoringom (izdvajanjem logike filtriranja i bodovanja u zasebne metode) i optimizacijom upita značajno bi se povećao indeks održavanja i smanjila složenost]`

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `[b6989aa]`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | / | Svi testovi zajedno (`IzborTrenera_UserEmailIsNull_RedirectsToLogin` do `IzborTrenera_DostupniTreneri_ReturnsSortedView`) |
| **Branch (Decision) coverage** | Da | / | `IzborTrenera_UserEmailIsNull_RedirectsToLogin`, `IzborTrenera_KorisnikNotFound_ReturnsNotFound`, `IzborTrenera_KorisnikVecImaTrenera_RedirectsToDashboard`, `IzborTrenera_KorisnikNemaCilj_SetsErrorAndRedirectsToDashboard`, `IzborTrenera_SviTreneriFiltrirani_RedirectsToDashboard`, `IzborTrenera_DostupniTreneri_ReturnsSortedView` |
| **Condition coverage** | Da | / | `IzborTrenera_UserIsAdmin_RedirectsToDashboard`, `IzborTrenera_UserIsTrener_RedirectsToDashboard`, `IzborTrenera_KorisnikNemaCilj_SetsErrorAndRedirectsToDashboard` |
| **MCDC coverage** | Da | Primijenjeno na složeni uslov `User.IsInRole("Administrator") \|\| User.IsInRole("Trener")`, gdje svaki atomski uslov nezavisno mijenja ishod odluke. | `IzborTrenera_UserIsAdmin_RedirectsToDashboard`, `IzborTrenera_UserIsTrener_RedirectsToDashboard`, `IzborTrenera_KorisnikNemaCilj_SetsErrorAndRedirectsToDashboard` |
| **Loop coverage** | Da | Testirano 0 iteracija, 1 iteracija i više iteracija za obje `foreach` petlje. | `IzborTrenera_NemaKorisnikaNiTrenera_SetsErrorAndRedirects`, `IzborTrenera_DostupniTreneri_ReturnsSortedView`, `IzborTrenera_SviTreneriFiltrirani_RedirectsToDashboard` |
| **Data flow coverage** | Da | Praćene definicije i upotrebe (def-use parovi) za varijable `treneriEmails`, `trenerVMs`, `brojKorisnika`, `slobodnaMjesta` i `ocjena`. | `IzborTrenera_SviTreneriFiltrirani_RedirectsToDashboard`, `IzborTrenera_DostupniTreneri_ReturnsSortedView` |
| **Path coverage** | Da (Basis Path) | Puno iscrpno testiranje svih putanja nije praktično zbog petlji, pa je primijenjeno testiranje osnovnih nezavisnih putanja (P1–P13) iz kontrolnog grafa. | Svi napisani unit testovi (`TC-01` do `TC-09`) |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `IzborTrenera_UserEmailIsNull_RedirectsToLogin` | `email = null` (korisnik nije prijavljen) | `RedirectToActionResult("Login", "Account")` | P1: `1 -> 2 -> KRAJ` |
| **TC-02** | `IzborTrenera_KorisnikNotFound_ReturnsNotFound` | `email = "nepostoji@test.com"` (nema ga u bazi) | `NotFoundResult` (HTTP 404) | P2: `1 -> 3 -> 4 -> KRAJ` |
| **TC-03** | `IzborTrenera_KorisnikVecImaTrenera_RedirectsToDashboard` | `email = "k@test.com"`, `IdTrenera = 2` | `RedirectToActionResult("Dashboard")` | P3: `1 -> 3 -> 5 -> 6 -> KRAJ` |
| **TC-04** | `IzborTrenera_UserIsAdmin_RedirectsToDashboard` | `email = "admin@test.com"`, `isAdmin = true`, `isTrener = false` | `RedirectToActionResult("Dashboard")` | P4 (MCDC A=T, B=F): `1 -> 3 -> 5 -> 7 -> 8 -> KRAJ` |
| **TC-05** | `IzborTrenera_UserIsTrener_RedirectsToDashboard` | `email = "trener@test.com"`, `isAdmin = false`, `isTrener = true` | `RedirectToActionResult("Dashboard")` | P4 (MCDC A=F, B=T): `1 -> 3 -> 5 -> 7 -> 8 -> KRAJ` |
| **TC-06** | `IzborTrenera_KorisnikNemaCilj_SetsErrorAndRedirectsToDashboard` | `email = "k@test.com"`, `Cilj = ""`, `isAdmin = false`, `isTrener = false` | `TempData["Error"] = "Prvo morate definisati svoj cilj."`, `RedirectToActionResult("Dashboard")` | P5 (MCDC A=F, B=F): `1 -> 3 -> 5 -> 7 -> 9 -> 10 -> KRAJ` |
| **TC-07** | `IzborTrenera_NemaKorisnikaNiTrenera_SetsErrorAndRedirects` | `email = "k@test.com"`, `Cilj = "Snaga"`, prazna lista korisnika/trenera | `TempData["Error"] = "Trenutno nema dostupnih trenera za vaš cilj."`, `RedirectToActionResult("Dashboard")` | P6 (0 iteracija petlji): `1 -> 3 -> 5 -> 7 -> 9 -> 11 -> 16 -> 23 -> 24 -> KRAJ` |
| **TC-08** | `IzborTrenera_SviTreneriFiltrirani_RedirectsToDashboard` | Identity korisnici bez emaila, bez role `"Trener"`, trener = sam korisnik, prazan cilj, različit cilj, pun kapacitet (10) | `RedirectToActionResult("Dashboard")` (svi treneri preskočeni `continue` naredbom) | P7, P8, P9, P10, P11, P12: `1 -> ... -> 11 -> 12 -> 13 -> 14 -> 15 -> 11 -> 16 -> 17 -> 18 -> 19 -> 20 -> 16 -> 23 -> 24 -> KRAJ` |
| **TC-09** | `IzborTrenera_DostupniTreneri_ReturnsSortedView` | 2 validna trenera: Marko (0 klijenata, cilj `"mršavljenje"`) i Ana (8 klijenata, cilj `"Mršavljenje"`) | `ViewResult` sa sortiranom listom `[Marko, Ana]` (sve grane proračuna ocjene izvršene) | P13: `1 -> ... -> 11 -> 12 -> 13 -> 14 -> 15 -> 11 -> 16 -> 17 -> 18 -> 19 -> 20 -> 21 -> 22 -> 16 -> 23 -> 25 -> KRAJ` |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  ![Test Runner i Code Coverage](slike/ss2.png)

---
## 3. Code Tuning

**Git commit hash (nakon code tuninga):** `[unijeti hash]`

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja (1000 iteracija)

| Verzija metode | Primijenjena tehnika code tuninga | Vrijeme (`ms/iter`) | Ukupno vrijeme (`ms`) | Alocirana memorija (`KB/iter`) | McCabe ($V(G)$) | Maintainability Index (MI) | LOC |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **`IzborTrenera1()`** | Baseline (početna verzija) | `4.5514` | `4551.4` | `286.52` | `9` | `51` | `40` |
| **`IzborTrenera2()`** | Eliminacija mrtvog koda (Dead Code Elimination) | `2.5895` | `2589.5` | `286.11` | `17` | `43` | `64` |
| **`IzborTrenera3()`** | Eliminacija N+1 upita (`GroupBy` projekcija u `Dictionary`) | `1.3943` | `1394.3` | `123.19` | `17` | `40` | `70` |
| **`IzborTrenera4()`** | `AsNoTracking()` + `HashSet<string>` + pred-alokacija liste | `1.2956` | `1295.6` | `131.43` | `17` | `40` | `74` |

### 3.2. Diskusija rezultata

U poređenju sa početnom verzijom (`IzborTrenera1()`), primjena tri iterativne tehnike code tuninga smanjila je prosječno vrijeme izvršavanja po iteraciji sa **4.5514 ms** na **1.2956 ms** (ubrzanje od **3.51×**, odnosno smanjenje vremena za **71.5%**).

* **Eliminacija mrtvog koda (`IzborTrenera2`)** uklonila je nekorišteni izračun varijable `ocjena` unutar petlje, čime je vrijeme izvršavanja gotovo prepolovljeno (sa `4.5514 ms` na `2.5895 ms`), dok je alocirana memorija ostala praktično nepromijenjena (`286.11 KB/iter`). U odnosu na punu ne-optimizovanu metodu `IzborTrenera()` ($V(G) = 23$, MI = `37`, LOC = `120`), ciklomatska kompleksnost je pala na **17**, a indeks održavanja porastao na **43**.
* **Eliminacija N+1 upita (`IzborTrenera3`)** donijela je najveći skok u efikasnosti memorije i brzine: zamjenom pojedinačnog `CountAsync` upita u petlji jednim grupisanim upitom u `Dictionary<int, int>`, vrijeme je spušteno na `1.3943 ms/iter`, a alocirana memorija je smanjena za **57%** (sa `286.11 KB` na `123.19 KB/iter`).
* **Dodatne optimizacije (`IzborTrenera4`)** korištenjem `AsNoTracking()`, `HashSet<string>` i pred-alokacijom kapaciteta liste dodatno su ubrzale metodu na konačnih **`1.2956 ms/iter`**, uz minimalan porast memorije (`131.43 KB/iter`) usljed kreiranja `HashSet` strukture za brže pretraživanje.
* **Utjecaj na McCabe ($V(G)$) i MI:** U poređenju sa punom referentnom metodom `IzborTrenera()` ($V(G) = 23$, MI = `37`), tuning je smanjio kompleksnost na $V(G) = 17$ i podigao MI na `40`. Blagi pad MI sa `43` (verzija 2) na `40` (verzije 3 i 4) očekivan je kompromis jer uvođenje `GroupBy` projekcija, `AsNoTracking()` i `HashSet` struktura blago povećava broj linija koda (`64` → `74`), zbog čega slijedi **Faza 4 (Refaktoring)** da bi se poboljšala čitljivost i dodatno podigao indeks održavanja.
---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[unijeti hash]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | **Extract Method** | Preduga metoda (Long Method) | Logika dohvatanja trenera, prebrojavanja klijenata i sortiranja izdvojena u zasebne metode (`DohvatiEmailoveTreneraAsync`, `DohvatiKandidateTreneraAsync`, `DohvatiBrojKlijenataPoTreneruAsync`, `KreirajSortiranuListuTrenera`). |
| **2.** | **Replace Magic Literal** | Magični brojevi i stringovi (Magic Numbers / Strings) | Uvedene konstante `MaksimalanBrojKorisnika`, `UlogaAdministrator`, `UlogaTrener`, `PorukaNemaCilj` i `PorukaNemaTrenera`. |
| **3.** | **Decompose Conditional** | Složeni uslovni izrazi (Complex Conditionals) | Provjera prava pristupa korisnika izdvojena u čitljivu pomoćnu metodu `KorisnikNemaPravoNaIzborTrenera(Korisnik)`. |
| **4.** | **Eliminate Duplicate Code** | Duplicirani kod (Duplicate Code) | Uklonjeno ponavljanje stringova za uloge i `TempData["Error"]` poruka na više mjesta u kontroleru. |
| **5.** | **Replace Loop with LINQ** | Zamjena petlje deklarativnim izrazom (Loop to LINQ) | `foreach` petlja za mapiranje i filtriranje `TrenerViewModel` objekata zamijenjena čistim LINQ upitom (`Select` → `Where` → `OrderBy` → `ThenBy` → `ToList`). |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `17` | `7` | **`-10`** |
| **Broj linija koda (LOC)** | `74` | `36` | **`-38`** |
| **Indeks održavanja (MI)** | `40` | `52` | **`+12`** |

 **Screenshot finalnog stanja Code Metrics alata:**
  `(slika)`

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** Primjenom pet refaktoring tehnika na optimizovanu metodu `IzborTrenera4()`, glavna metoda `IzborTreneraRefaktorisano()` postala je značajno kraća, čitljivija i modularnija jer je svaka odgovornost izdvojena u zasebnu pomoćnu metodu. Ciklomatska kompleksnost je smanjena sa `17` na `7` (**-58.8%**), a broj linija koda prepolovljen sa `74` na `36` (**-51.4%**). Kao rezultat, indeks održavanja (MI) porastao je sa `40` na `52` (**+12**), čime je olakšano buduće testiranje i održavanje koda bez gubitka performansi postignutih u fazi code tuninga.
```[cite: 6, 7]za 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `[broj]` | `[broj]` | `[npr. -4]` |
| **Broj linija koda (LOC)** | `[broj]` | `[broj]` | `[npr. -12]` |
| **Indeks održavanja (MI)** | `[broj]` | `[broj]` | `[npr. +15]` |

 **Screenshot finalnog stanja Code Metrics alata:**
  `(slika)`

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** `[Kako je refaktoring utjecao na čitljivost i metrike?]`
