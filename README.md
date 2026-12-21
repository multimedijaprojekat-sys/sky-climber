# Sky Climber – 2D platformska igra (Unity)

**Endless režim** – nema kraja: cilj je skupiti što više poena.
**Skor = 1 poen po metru penjanja + 5 poena za svaku uhvaćenu muvu.**
Prva 3 nivoa su ručno napravljena (statične, pokretne i platforme koje padaju, šiljci, testere),
a iznad njih se nivo pravi beskonačno dok se penješ – što više, to teže.
Na svakoj zastavici (kontrolnoj tački) nebo menja boju (dan → zalazak → sumrak → noć → ...).
Pad ispod zastavice vraća igrača na nju (gubi se život). Kad nestane života – kraj igre.
Traka sa desne strane pokazuje koliko je ostalo do sledeće zastavice.
Posle drugog nivoa povremeno prelete muve s jedne strane ekrana na drugu; desni klik na muvu = nestane i dobija se **+5** poena.

## Kontrole

| Taster | Akcija |
|---|---|
| **A** | kretanje levo |
| **D** | kretanje desno |
| **SPACE** | skok |
| **Desni klik miša** | uhvati muvu (+5 poena) |
| **R** | nova igra |

## Verzija Unity-ja

**Unity 6000.6.11f1** (svi članovi tima moraju imati ISTU verziju, instaliranu preko Unity Hub-a).

## Pokretanje

1. Otvori projekat u Unity Hub-u (*Add → Add project from disk* → izaberi folder projekta).
2. Otvori scenu `Assets/Scenes/SkyClimber.unity` i pritisni **Play**.
   - Ako scena ne postoji, napravi se automatski pri otvaranju projekta, ili ručno: meni **Sky Climber → Build Level**.

## Struktura

```
Assets/SkyClimber/Scripts/   – igra (PlayerController, MovingPlatform, FallingPlatform,
                               Hazard, Rotator, Checkpoint, CameraFollow, GameManager, Fly, FlySpawner,
                               FrogSoundSynth, LevelPieces, EndlessLevelGenerator)
Assets/SkyClimber/Editor/    – LevelBuilder (pravi ceo nivo jednim klikom)
Assets/SkyClimber/Art/       – generisani sprajtovi i fizički materijal
Assets/Scenes/SkyClimber.unity – glavna scena
```

Ručno napravljena 3 nivoa (sa 3 zastavice), zatim beskonačni deo (`EndlessLevelGenerator`):
1. statične platforme,
2. pokretne platforme, šiljci i platforme koje padaju,
3. pokretne testere,
4. ∞ – nasumično generisane platforme i prepreke, zastavica na svakih 8 platformi.

Parametri se menjaju u Inspector-u: *Player* (brzina, skok, zvuk), *GameManager* (životi),
*EndlessLevelGenerator* (težina, razmak zastavica), *FlySpawner* (muve).

---

## Rad u timu (Git + GitHub)

Projekat je pripremljen za Git: `.gitignore` izbacuje `Library/`, `Temp/`, `Logs/`, `UserSettings/`
(Unity ih sam pravi na svakom računaru), a slike/zvuk idu preko **Git LFS**.

### Prvi put – vlasnik projekta (jednom)
1. Na [github.com](https://github.com) napravi novi **prazan** repozitorijum (npr. `sky-climber`), bez README-a.
2. U folderu projekta:
   ```
   git remote add origin https://github.com/multimedijaprojekat-sys/.../sky-climber.git
   git push -u origin main
   ```
3. Na GitHub-u: *Settings → Collaborators → Add people* i dodaj članove tima.

### Ostali članovi tima (na svom računaru)
```
git lfs install
git clone https://github.com/multimedijaprojekat-sys/.../sky-climber.git
```
Zatim u Unity Hub-u: *Add → Add project from disk* → izaberi kloniran folder (prvo otvaranje traje duže).

### Svakodnevni rad
```
git pull                      # pre početka rada – preuzmi tuđe izmene
git add -A
git commit -m "Opis izmene"
git push                      # pošalji svoje izmene
```

### Pravila da ne bude konflikata
- **Ne menjajte istu scenu u isto vreme.** Dogovorite se ko radi na `SkyClimber.unity`;
  ostali rade na skriptama ili u svojoj kopiji scene (npr. `Scenes/Test_Ime.unity`).
- Uvek **sačuvaj scenu (Ctrl+S)** i **zatvori Play mode** pre commit-a.
- Uvek uradi `git pull` pre nego što počneš da radiš.
- Uvek commit-uj i `.meta` fajlove zajedno sa fajlovima.
- Alternativa bez komandne linije: **GitHub Desktop** (desktop.github.com).
