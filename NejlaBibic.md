# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** [Nejla Bibić]
* **Broj indeksa:** [19068]
* **Tim / Grupa:** [Tim 4/ grupa 4]
* **Analizirana metoda:** `UserController.Profile()` 


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

U slučaju da je kompleksnost odabrane metode manja od 7, potrebno je proširiti i obrazložiti na koji je način to urađeno. Metoda mora da se kompajlira. 

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** `[292bbbc]`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `[32]` | `[32]` | `[Identično (31 tačka odluke + 1)]` |
| **Broj linija koda (LOC)** | - | `[121]` | - |
| **Indeks održavanja (MI)** | - | `[33]` | - |
| **Dubina nasljeđivanja / Coupling** | - | `[3 (klasa) / 14 (metoda)]` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):**
  ![Kontrolni graf](dodatak_izvjestaju/nejla_bibic/cfg_profile.png)
* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics baseline](dodatak_izvjestaju/nejla_bibic/code_metrics_baseline.png)
* **Raspisane putanje u kontrolom grafu:**
  * **P1 (Korisnik nije prijavljen):** `1 -> 2 -> 3 -> 24`
  * **P2 (Prazno ime):** `1 -> 2 -> 4 -> 5 -> 24`
  * **P3 (Prazno prezime):** `1 -> 2 -> 4 -> 6 -> 7 -> 24`
  * **P4 (Neispravan format imena):** `1 -> 2 -> 4 -> 6 -> 8 -> 9 -> 24`
  * **P5 (Neispravan format prezimena):** `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 11 -> 24`
  * **P6 (Greška pri ažuriranju korisnika u bazi):** `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 13 -> 24`
  * **P7 (Uspješno ažuriranje bez promjene lozinke):** `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 23 -> 24`
  * **P8 (Neispravna validacija lozinke – prazno polje, dužina < 8 ili se ne poklapaju):** `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 16 -> 24`
  * **P9 (Lozinka ne prolazi score/pravila nakon petlje):** `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 17 -> (18 -> 17)* -> 19 -> 20 -> 24`
  * **P10 (ChangePasswordAsync vraća grešku – npr. PasswordMismatch):** `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 17 -> (18 -> 17)* -> 19 -> 21 -> 22 -> 24`
  * **P11 (Uspješno ažuriranje profila i lozinke):** `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 17 -> (18 -> 17)* -> 19 -> 21 -> 23 -> 24`
### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** `[Dobijena ciklomatska kompleksnost od 32 znatno premašuje preporučenu granicu (10), 
												što ukazuje na prevelik broj putanja izvršenja i otežano testiranje 
												metode. Nizak indeks održavanja (33) u kombinaciji sa 121 linijom koda 
												potvrđuje da metoda ima previše odgovornosti (validacija imena, 
												ažuriranje profila, validacija i provjera jačine lozinke). Zbog toga 
												je neophodno provesti white-box testiranje, code tuning i refaktoring 
												kako bi se poboljšala čitljivost i smanjila kompleksnost.]`

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `[34f2fda]`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | / | `Profile_UserIsNull_RedirectsToLogin`, `Profile_ValidNameNoPasswordChange_RedirectsToProfile`, `Profile_ValidPasswordChange_RedirectsToProfileWithSuccess` |
| **Branch (Decision) coverage** | Da | / | `Profile_EmptyFirstName_ReturnsViewWithError`, `Profile_EmptyLastName_ReturnsViewWithError`, `Profile_UpdateFails_ReturnsViewWithError`, `Profile_ShortNewPassword_ReturnsViewWithError`, `Profile_PasswordsDoNotMatch_ReturnsViewWithError`, `Profile_WrongCurrentPassword_ReturnsViewWithError` |
| **Condition coverage** | Da | / | `Profile_InvalidFirstNameFormat_ReturnsViewWithError`, `Profile_InvalidLastNameFormat_ReturnsViewWithError` |
| **MCDC coverage** | Da | / | `Profile_InvalidFirstNameFormat_ReturnsViewWithError`, `Profile_InvalidLastNameFormat_ReturnsViewWithError`, `Profile_MissingCurrentPassword_ReturnsViewWithError` |
| **Loop coverage** | Da | / | `Profile_WeakPasswordFailsLoopScore_ReturnsViewWithError`, `Profile_ValidPasswordChange_RedirectsToProfileWithSuccess` |
| **Data flow coverage** | Da | / | `Profile_WeakPasswordFailsLoopScore_ReturnsViewWithError` |
| **Path coverage** | Ne | Beskonačan broj puteva zbog `for` petlje nad dužinom lozinke | - |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `Profile_UserIsNull_RedirectsToLogin` | `user=null` | Redirect na `Login` | `1 -> 2 -> 3 -> 24` |
| **TC-02** | `Profile_EmptyFirstName_ReturnsViewWithError` | `firstName=""` | Greška: ime je obavezno | `1 -> 2 -> 4 -> 5 -> 24` |
| **TC-03** | `Profile_EmptyLastName_ReturnsViewWithError` | `lastName="   "` | Greška: prezime je obavezno | `1 -> 2 -> 4 -> 6 -> 7 -> 24` |
| **TC-04** | `Profile_InvalidFirstNameFormat_ReturnsViewWithError` | `firstName="Nejla123"` | Greška: format imena | `1 -> 2 -> 4 -> 6 -> 8 -> 9 -> 24` |
| **TC-05** | `Profile_InvalidLastNameFormat_ReturnsViewWithError` | `lastName="Bibic!"` | Greška: format prezimena | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 11 -> 24` |
| **TC-06** | `Profile_UpdateFails_ReturnsViewWithError` | `UpdateAsync=Failed` | Greška pri ažuriranju profila | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 13 -> 24` |
| **TC-07** | `Profile_ValidNameNoPasswordChange_RedirectsToProfile` | `firstName="Nejla"`, prazne lozinke | Redirect na `Profile`, Success | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 23 -> 24` |
| **TC-08** | `Profile_MissingCurrentPassword_ReturnsViewWithError` | `currentPassword=""`, `new="Nova123!"` | Greška: unesite trenutnu lozinku | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 16 -> 24` |
| **TC-09** | `Profile_ShortNewPassword_ReturnsViewWithError` | `newPassword="Ab1!"` | Greška: najmanje 8 znakova | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 16 -> 24` |
| **TC-10** | `Profile_PasswordsDoNotMatch_ReturnsViewWithError` | `new="Nova1234!"`, `confirm="Drugacija1!"` | Greška: lozinke se ne poklapaju | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 16 -> 24` |
| **TC-11** | `Profile_WeakPasswordFailsLoopScore_ReturnsViewWithError` | `new="samomalaslova"` | Greška: sigurnosni uslovi | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 17 -> (18 -> 17)* -> 19 -> 20 -> 24` |
| **TC-12** | `Profile_WrongCurrentPassword_ReturnsViewWithError` | `ChangePasswordAsync=PasswordMismatch` | Greška: trenutna lozinka nije ispravna | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 17 -> (18 -> 17)* -> 19 -> 21 -> 22 -> 24` |
| **TC-13** | `Profile_ValidPasswordChange_RedirectsToProfileWithSuccess` | `new="NovaLozinka123!"` | Redirect na `Profile`, Success | `1 -> 2 -> 4 -> 6 -> 8 -> 10 -> 12 -> 14 -> 15 -> 17 -> (18 -> 17)* -> 19 -> 21 -> 23 -> 24` |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  ![Test Runner i Code Coverage](dodatak_izvjestaju/nejla_bibic/test_coverage.png)

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch + GC.GetAllocatedBytesForCurrentThread() (100.000 iteracija, 100 warm-up iteracija)`

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe V(G) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `292bbbc` | Početno stanje metode | `1313,56 ms` | `425900,65 KB` | `32` | `[upiši iz VS]` |
| **1. Compiled Regex (`Profile1`)** | `[novi hash]` | Regex izdvojen u statički `RegexOptions.Compiled` i uklonjene duple `IsNullOrWhiteSpace` provjere. | `462,03 ms` | `145720,05 KB` | `[upiši iz VS]` | `[upiši iz VS]` |
| **2. Ručna petlja umjesto Regex-a (`Profile2`)** | `[novi hash]` | `Regex` zamijenjen ručnom `for` petljom sa ranim izlaskom (`char.IsLetter`). | `483,73 ms` | `138314,95 KB` | `[upiši iz VS]` | `[upiši iz VS]` |
| **3. Direktno indeksiranje + ASCII (`Profile3`)** | `[novi hash]` | Uvedene brze ASCII rasponske provjere u petlji za lozinku umjesto višestrukih `char.Is*` poziva. | `395,84 ms` | `154686,86 KB` | `[upiši iz VS]` | `[upiši iz VS]` |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
**Git commit hash sa implementiranim promjenama:** `[34f2fda]`
**Kratka analiza (maksimalno 4 rečenice):** Najveće ubrzanje postigla je verzija `Profile3` (395,84 ms, odnosno **3,32× brže** od baselinea), dok je najviše memorije uštedjela `Profile2` (**-67,5%**, tj. 138314,95 KB umjesto 425900,65 KB). Uklanjanjem `new Regex(...)` iz svakog poziva metode eliminisano je nepotrebno parsiranje i alokacija na heapu. Optimizacija je neznatno povećala broj uslova u petlji kod `Profile3`, što blago povećava McCabe kompleksnost na račun boljih performansi, pa će čitljivost biti poboljšana u narednoj fazi refaktoringa.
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
