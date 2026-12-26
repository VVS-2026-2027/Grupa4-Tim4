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

**Početni Git commit hash (baseline):** `[unijeti hash, npr. a1b2c3d]`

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

 **Git commit hash sa implementiranim testovima:** `[unijeti hash]`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `[Da/Ne]` | `[npr. /]` |  
| **Branch (Decision) coverage** | `[Da/Ne]` | `[npr. /]` |  |
| **Condition coverage** | `[Da/Ne]` | `[npr. Nema složenih uslova ili primijenjeno]` | |
| **MCDC coverage** | `[Da/Ne]` | `[npr. Nema složenih uslova ili primijenjeno]` | |
| **Loop coverage** | `[Da/Ne]` | `[npr. Nema petlji]` | |
| **Data flow coverage** | `[Da/Ne]` | `[npr. Nema složenih uslova ili primijenjeno]` | |
| **Path coverage** | `[Da/Ne]` | `[npr. Beskonačan broj puteva zbog petlje]` |  |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `NazivTesta_1` | `[ulaz]` | `[izlaz]` | `[npr. 1 -> 2 -> 4 -> 8]` |
| **TC-02** | `NazivTesta_2` | `[ulaz]` | `[izlaz]` | `[npr. 1 -> 2 -> 3 -> 5 -> 8]` |
| **TC-03** | `[...]` | `[...]` | `[...]` | `[...]` |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  `(slika)`

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `[npr. BenchmarkDotNet / Stopwatch (navesti broj iteracija)]`


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `[hash]` | Početno stanje metode | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **1. [Naziv tehnike 1]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **2. [Naziv tehnike 2]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **3. [Naziv tehnike 3]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `[unijeti hash]`
 **Kratka analiza (maksimalno 4 rečenice):** `[Prokomentarisati utjecaj tuninga na brzinu/memoriju i objasniti zašto je došlo do promjene McCabe metrike i Indeksa održavanja.]`

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[unijeti hash]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `[npr. Extract Method]` | `[npr. Stavka 4 - Preduga metoda]` | `[Izdvojen blok za validaciju u zasebnu metodu]` |
| **2.** | `[npr. Replace Magic Number]` | `[npr. Stavka 12 - Magični brojevi]` | `[Uvedene konstante za koeficijente]` |
| **3.** | `[...]` | `[...]` | `[...]` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `[broj]` | `[broj]` | `[npr. -4]` |
| **Broj linija koda (LOC)** | `[broj]` | `[broj]` | `[npr. -12]` |
| **Indeks održavanja (MI)** | `[broj]` | `[broj]` | `[npr. +15]` |

 **Screenshot finalnog stanja Code Metrics alata:**
  `(slika)`

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** `[Kako je refaktoring utjecao na čitljivost i metrike?]`
