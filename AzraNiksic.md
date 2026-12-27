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