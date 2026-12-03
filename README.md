# Sky Climber – 2D platformska igra (Unity)

Igrač upravlja likom čiji je cilj da stigne što više, skačući i penjući se po platformama:
statične, pokretne (horizontalno/vertikalno) i platforme koje padaju, uz šiljke i testere.
Pad ispod kontrolne tačke vraća igrača na nju (gubi se život). Kad nestane života, igra počinje ispočetka.
Cilj je zlatna završna platforma na vrhu.

## Kontrole

| Taster | Akcija |
|---|---|
| **A** | kretanje levo |
| **D** | kretanje desno |
| **SPACE** | skok |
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
                               Hazard, Rotator, Checkpoint, FinishZone, CameraFollow, GameManager)
Assets/SkyClimber/Editor/    – LevelBuilder (pravi ceo nivo jednim klikom)
Assets/SkyClimber/Art/       – generisani sprajtovi i fizički materijal
Assets/Scenes/SkyClimber.unity – glavna scena
```

Nivo ima 4 dela i 3 kontrolne tačke:
1. statične platforme,
2. pokretne platforme, šiljci i platforme koje padaju,
3. pokretne testere,
4. finale sa svim preprekama i zlatnom platformom na vrhu.

Parametri (brzina, visina skoka, broj života…) se menjaju u Inspector-u na objektima *Player* i *GameManager*.

---

## Rad u timu (Git + GitHub)

Projekat je pripremljen za Git: `.gitignore` izbacuje `Library/`, `Temp/`, `Logs/`, `UserSettings/`
(Unity ih sam pravi na svakom računaru), a slike/zvuk idu preko **Git LFS**.

### Prvi put – vlasnik projekta (jednom)
1. Na [github.com](https://github.com) napravi novi **prazan** repozitorijum (npr. `sky-climber`), bez README-a.
2. U folderu projekta:
   ```
   git remote add origin https://github.com/KORISNIK/sky-climber.git
   git push -u origin main
   ```
3. Na GitHub-u: *Settings → Collaborators → Add people* i dodaj članove tima.

### Ostali članovi tima (na svom računaru)
```
git lfs install
git clone https://github.com/KORISNIK/sky-climber.git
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
