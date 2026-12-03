# Projekt kamery cyfrowej opartej na Raspberry Pi

Projekt zaliczeniowy – Frameworki programowania

## 1. Opis projektu

Lokalna kamera cyfrowa na Raspberry Pi z panelem webowym i opcjonalną aplikacją mobilną CamApp. Rozszerzenie zaliczeniowe jest aplikacją webową do zarządzania katalogiem zdjęć: pozwala zarejestrować istniejące zdjęcie, nadać mu tytuł i opis, oznaczyć je jako ulubione, przeglądać, wyszukiwać, edytować i usuwać wpisy. Oryginały zdjęć pozostają na dysku. Wpisy są przechowywane w SQLite. Nie wymaga chmury ani Internetu w trakcie działania (pierwsze pobranie pakietów NuGet wymaga dostępu do źródła pakietów).

**Główny zasób CRUD:** wpis katalogu zdjęć (`PhotoEntry`). Jeden wpis odpowiada jednemu istniejącemu plikowi JPG/JPEG/PNG/BMP. Dodawanie wpisu nie wykonuje nowego zdjęcia; zdjęcia nadal wykonuje się w dotychczasowym panelu kamery. Usunięcie wpisu nie usuwa oryginału. Fizyczne usunięcie zdjęcia w starej galerii pozostawia wpis z niedostępnym podglądem, który można usunąć ręcznie. Filmy i RAW pozostają w oryginalnej galerii.

### Funkcje urządzenia

- Podgląd obrazu na żywo na ekranie framebuffer/TFT i w panelu webowym.
- Fotografowanie (JPG, PNG, BMP oraz RAW/DNG) i nagrywanie wideo (AVI/MJPEG, MP4).
- Efekty obrazu, w tym VHS, GlitchPhoto, GlitchVideo i tryb RandomFrame.
- Sterowanie ekranem dotykowym, przyciskami GPIO oraz zdalnie przez sieć lokalną.
- Galeria plików, zapis ustawień, obsługa Wi-Fi/hotspotu oraz opcjonalne modele obudowy do druku 3D.
- Katalog metadanych zdjęć w SQLite i dodatkowy klient mobilny CamApp.

Aplikacja jest przeznaczona dla użytkownika własnej kamery, który chce sterować urządzeniem i porządkować zdjęcia bez korzystania z chmury.

### Organizacja repozytorium

| Katalog | Zawartość |
|---|---|
| [`pi-camera-master/`](pi-camera-master/) | Oprogramowanie urządzenia, panel webowy, REST API, SQLite, testy xUnit i modele STL |
| [`CamApp-master/`](CamApp-master/) | Aplikacja mobilna .NET MAUI |
| `START-TUTAJ.txt` | Instrukcja rozpoczęcia pracy |

## 2. Frameworki

| Kategoria | Nazwa / wersja | Rola i wykorzystane mechanizmy |
|---|---|---|
| A | ASP.NET Core 10.0 (.NET 10) | Aplikacja webowa, Minimal API, routing z parametrami, middleware, serializacja JSON, serwowanie plików statycznych i odpowiedzi HTTP |
| B | Bootstrap 5.3.6 | Lokalny arkusz CSS, navbar, kontener, siatka responsywna, karty, formularze, komunikaty, spinner i przyciski |
| C | xUnit 2.9.3 | Testy integracyjne HTTP z ASP.NET Core TestHost 10.0.0 i izolowanymi bazami SQLite |
| dodatkowe | Microsoft.Data.Sqlite 10.0.0 | Trwałość danych, zapytania parametryzowane |
| dodatkowe | .NET MAUI (wersja zgodna z CamApp.csproj) | Dotychczasowy klient mobilny, skrót do katalogu webowego w przeglądarce |

Proponowany zestaw do zatwierdzenia to ASP.NET Core + Bootstrap + xUnit. ASP.NET Core realizuje zarówno routing webowy, jak i API, dlatego nie trzeba liczyć MAUI jako frameworka A. Wybór ASP.NET Core zamiast Next.js zachowuje C# i istniejące API urządzenia. Bootstrap zamiast pisania całego CSS od podstaw daje gotowe elementy responsywne; w porównaniu z Tailwind zawiera też gotowe style komponentów. xUnit zamiast Playwright umożliwia testowanie rzeczywistych żądań HTTP i SQLite bez kamery; Playwright byłby lepszym dodatkiem do testów całego interfejsu w przeglądarce. SQLite zamiast zewnętrznego serwera baz danych działa lokalnie i nie wymaga dodatkowej usługi.

## 3. Wymagania

- SDK .NET 10 (sprawdź `dotnet --version`), dostęp do NuGet podczas `restore`.
- Tryb katalogowy działa bez GPIO, framebuffer i kamery; docelowy tryb sprzętowy wymaga zależności Raspberry Pi opisanych w [instrukcji Raspberry Pi](pi-camera-master/docs/RASPBERRY_PI_SETUP.md).
- Do kompilacji CamApp potrzebne są odpowiednie workloady .NET MAUI i SDK platformy, zgodnie z jej plikiem projektu. Nie jest ona wymagana do demonstracji webowej.

## 4. Instalacja i uruchomienie

Po rozpakowaniu, z głównego katalogu repozytorium przejdź do backendu:

```bash
cd pi-camera-master
dotnet restore pi-camera.slnx
dotnet build pi-camera.slnx -c Release
```

### Tryb demonstracyjny na komputerze (Linux/macOS)

```bash
mkdir -p demo-media
# Skopiuj dowolne własne zdjęcie JPG/PNG/BMP do demo-media.
bash scripts/run-catalog.sh
```

Otwórz `http://127.0.0.1:5000/catalog`. Tryb jest ograniczony do katalogu, nie symuluje wykonywania zdjęć ani innych funkcji sprzętowych. W tym trybie nie uruchamia się logowanie sprzętowego panelu; domyślnie nasłuchuje tylko na localhost. Nie wystawiaj trybu demonstracyjnego na publiczny adres.

### Windows PowerShell

W katalogu `pi-camera-master`:

```powershell
New-Item -ItemType Directory -Force demo-media | Out-Null
# Skopiuj zdjęcie do demo-media.
$media = (Resolve-Path demo-media).Path
Set-Location pi-camera
dotnet run -c Release -- --catalog-only "--out=$media" --api-url=http://127.0.0.1:5000
```

### Wersja produkcyjna katalogu

Z katalogu `pi-camera-master`:

```bash
dotnet publish pi-camera/pi-camera.csproj -c Release -o artifacts/publish
mkdir -p demo-media
MEDIA="$PWD/demo-media"
cd artifacts/publish
dotnet pi-camera.dll --catalog-only --out="$MEDIA" --api-url=http://127.0.0.1:5000
```

Kompilacja i publikacja wymagają rzeczywistego wykonania tych poleceń; nie zostały potwierdzone w środowisku przygotowania tej paczki.

### Urządzenie Raspberry Pi

Użyj dotychczasowej konfiguracji uruchomienia kamery (patrz [instrukcja Raspberry Pi](pi-camera-master/docs/RASPBERRY_PI_SETUP.md)). Nowy katalog pojawi się pod `/catalog` i przyciskiem „Photo catalog”. W CamApp w galerii pojawi się przycisk „Katalog” otwierający panel w przeglądarce. Jeśli hasło webowe jest włączone, zaloguj się w tej przeglądarce przed użyciem katalogu.

Hasło hotspotu nie ma już wbudowanej wartości. Ustaw własne przed włączeniem hotspotu. W katalogu `pi-camera-master` skopiuj `.env.example` do `.env`, uzupełnij lokalnie i nie dodawaj go do Git. Skrypt demonstracyjny ładuje `.env` jako zaufany plik powłoki; w trybie urządzenia użyj np. systemd `EnvironmentFile=` z bezwzględną ścieżką do prywatnego pliku lub wyeksportuj zmienne przed uruchomieniem. Wartości zawierające spacje w pliku powłoki należy ująć w cudzysłów. Dla usługi systemd ogranicz prawa do pliku, np. `chmod 600 .env`.

| Zmienna | Znaczenie |
|---|---|
| `CEGLA_HOTSPOT_PASSWORD` | Własne hasło WPA (8–63 znaków), konieczne przy włączaniu hotspotu. Starsza opcja `--hotspot-pass=` nadal działa, ale lepiej używać środowiska. |
| `CEGLA_CATALOG_DB` | Opcjonalna ścieżka do bazy; gdy pusta, `catalog.sqlite` powstaje w katalogu zdjęć (`--out=`). |

### Aplikacja mobilna CamApp

CamApp umożliwia wykrywanie kamer w sieci lokalnej, ręczne podawanie adresu IP, sterowanie kamerą, przeglądanie galerii i pobieranie zdjęć. Przycisk **Katalog** otwiera panel webowy aktualnie wybranej kamery w przeglądarce telefonu. Do uruchomienia wystarczy połączenie telefonu i Raspberry Pi z tą samą siecią lokalną lub hotspotem kamery.

Kompilacja aplikacji na Androida wymaga SDK .NET 10, workloadu MAUI oraz narzędzi Android SDK i Java. Z głównego katalogu repozytorium:

```bash
cd CamApp-master
dotnet restore CamApp/CamApp.csproj
dotnet build CamApp/CamApp.csproj -f net10.0-android -c Debug
dotnet publish CamApp/CamApp.csproj -f net10.0-android -c Release
```

Szczegóły: [kompilacja Android](CamApp-master/docs/ANDROID_BUILD.md). Kompilacja i działanie na Androidzie wymagają weryfikacji.

### Architektura i baza danych

```mermaid
flowchart TD
  M[CamApp / telefon] --> W[Panel webowy Bootstrap]
  W --> A[ASP.NET Core / REST API na Raspberry Pi]
  A --> S[(SQLite – metadane)]
  A --> F[Pliki zdjęć i filmów]
  A --> K[Obsługa kamery i urządzeń]
  T[xUnit – testy integracyjne] --> A
```

Baza `catalog.sqlite` domyślnie znajduje się w katalogu `--out=` na Raspberry Pi. Przechowuje identyfikator wpisu, nazwę pliku, tytuł, opis, oznaczenie ulubionych i datę utworzenia. Obraz pozostaje osobnym plikiem. W trybie demonstracyjnym baza jest tworzona lokalnie na komputerze.

## 5. Ekrany i scenariusz prezentacji

| Ścieżka | Ekran |
|---|---|
| `/catalog` | Lista zdjęć, wyszukiwanie i filtr ulubionych |
| `/catalog/new` | Wybór zdjęcia z pamięci i formularz dodawania |
| `/catalog/photos/{id}` | Dynamiczny widok szczegółów, podgląd, edycja i usunięcie |

Komponenty współdzielone: nawigacja, komunikaty, wskaźnik ładowania, szablon kart i wspólny formularz dodawania/edycji. Interfejs używa REST API, blokuje błędne dane, pokazuje komunikaty i pyta o potwierdzenie usunięcia. W prezentacji: dodaj wpis, spróbuj pustego tytułu, zapisz, zmień opis, zaznacz ulubione, odfiltruj listę, usuń wpis, uruchom testy. Uruchom ponownie aplikację z zachowanym wpisem, aby pokazać trwałość danych.

## 6. API REST

Wszystkie endpointy katalogu są pod `/api/catalog`. Stare endpointy `/api/photos`, `/api/capture` itd. pozostają bez zmian. W trybie sprzętowym nowe API podlega istniejącemu opcjonalnemu middleware logowania.

| Metoda | Ścieżka | Wynik |
|---|---|---|
| GET | `/api/catalog/files` | 200: lista dostępnych plików źródłowych |
| GET | `/api/catalog/photos?q=tekst&favorite=true` | 200: lista wpisów, oba filtry opcjonalne |
| GET | `/api/catalog/photos/{id}` | 200: jeden wpis; 404: brak |
| GET | `/api/catalog/photos/{id}/image` | 200: obraz; 404: brak wpisu lub pliku |
| POST | `/api/catalog/photos` | 201: utworzony wpis; 400: walidacja; 409: duplikat pliku |
| PUT | `/api/catalog/photos/{id}` | 200: aktualizacja; 400: walidacja; 404: brak |
| DELETE | `/api/catalog/photos/{id}` | 204: usunięty wpis; 404: brak |

Przykład (plik `sample.jpg` musi istnieć w katalogu `--out=`):

```bash
curl -i -X POST http://127.0.0.1:5000/api/catalog/photos \
  -H 'Content-Type: application/json' \
  -d '{"fileName":"sample.jpg","title":"Spacer","description":"Próba kamery","favorite":true}'
```

Przykładowa oczekiwana odpowiedź: `201 Created`, `Location: /api/catalog/photos/1`:

```json
{"id":1,"fileName":"sample.jpg","title":"Spacer","description":"Próba kamery","favorite":true,"createdUtc":"2026-12-03T10:00:00.0000000Z"}
```

PUT zmienia tytuł, opis i ulubione, nie zmienia nazwy pliku. Tytuł po obcięciu białych znaków musi mieć 1–100 znaków, opis maksymalnie 500. Błędy walidacji mają status 400 i pole `errors`, np. `{"errors":{"title":["Tytuł musi mieć od 1 do 100 znaków."]}}` (pozostałe pola ProblemDetails pominięto). Przykładowe odpowiedzi są ilustracją kontraktu, nie logiem rzeczywistego wykonania.

## 7. Testy

```bash
dotnet test pi-camera.Tests/pi-camera.Tests.csproj -c Release
```

9 testów integracyjnych: POST/GET/lista, PUT, DELETE, pusty tytuł (400), próba wyjścia poza katalog (400), brak zasobu (404), trwałość SQLite po otwarciu nowej instancji, duplikat (409) i filtry, pobranie obrazu. Każdy test używa własnego katalogu tymczasowego i TestServer, bez rzeczywistej kamery. Testy nie zastępują ręcznego sprawdzenia formularzy oraz sprzętu. **Status:** napisane, ale nie uruchomione — w środowisku przygotowania paczki brak SDK .NET i dostępu do NuGet.

## 8. Bezpieczeństwo i audyt

- Walidacja po stronie JS i niezależnie po stronie API; zapytania SQL parametryzowane.
- Katalog akceptuje tylko nazwy istniejących plików graficznych w katalogu zdjęć, odrzuca ścieżki z separatorami, dowiązania i wygenerowane miniatury. Dane użytkownika są wstawiane do DOM przez `textContent`.
- Hasło hotspotu przeniesione do konfiguracji środowiskowej. `.env` i lokalne pliki SQLite ignorowane przez Git. Nie publikuj plików ustawień zawierających hashe lub adresy streamingu. Wcześniejsze archiwum zawierało domyślne hasło hotspotu; jeśli było używane, zmień je. Historia Git nie została udostępniona — zweryfikuj ją osobno.
- Panel sprzętowy ma istniejące opcjonalne logowanie. Ustaw silne hasło, stosuj zaufaną sieć lokalną; zwykły HTTP nie szyfruje ruchu. Nie udostępniaj portu 5000 w Internecie.

Audyt NuGet:

```bash
bash scripts/audit.sh
```

lub w PowerShell:

```powershell
dotnet restore pi-camera.slnx -p:NuGetAudit=true
dotnet package list --project pi-camera/pi-camera.csproj --vulnerable --include-transitive
dotnet package list --project pi-camera.Tests/pi-camera.Tests.csproj --vulnerable --include-transitive
```

**Wynik audytu: niewykonany.** Przed oddaniem wstaw tutaj rzeczywisty wynik i opis aktualizacji zależności. Szczególnie sprawdź zależności odziedziczone z pierwotnego projektu. Lokalny Bootstrap zawiera licencję MIT w [pliku licencji Bootstrap](pi-camera-master/pi-camera/wwwroot/vendor/LICENSE-bootstrap.txt).

## 9. Zrzuty ekranu i repozytorium

Zrzuty ekranu do uzupełnienia po uruchomieniu: katalog na komputerze, formularz szczegółów oraz katalog na telefonie.

Projekt jest przeznaczony do oddania w trzech etapach oznaczonych tagami Git: `czesc-1` (API i baza danych), `czesc-2` (interfejs), `czesc-3` (testy i bezpieczeństwo). Zestaw frameworków wymaga zatwierdzenia przez prowadzącego.

## 10. Struktura kodu

- `pi-camera-master/pi-camera/Services/PhotoCatalog.cs`: model, walidacja, schemat SQLite, zapytania SQL.
- `pi-camera-master/pi-camera/Services/CatalogEndpoints.cs`: routing REST i kody statusu HTTP.
- `pi-camera-master/pi-camera/Program.Catalog.cs`: rejestracja stron i tryb bez sprzętu.
- `pi-camera-master/pi-camera/wwwroot/catalog/`: interfejs, formularze, komponenty Bootstrap i żądania `fetch`.
- `pi-camera-master/pi-camera.Tests/CatalogTests.cs`: izolowane scenariusze HTTP.

Kod rozszerzenia przygotowano z pomocą ChatGPT na podstawie dostarczonych archiwów. Kompilacja .NET, testy na urządzeniu i audyt NuGet pozostają do weryfikacji.


---

## 11. Obudowa i dokumentacja techniczna

Modele obudowy do druku 3D znajdują się w [katalogu STL](pi-camera-master/stl/). Obejmują przednią i tylną część obudowy, środkową ramę, mocowanie kamery, osłonę wyświetlacza i przyciski. Sugerowane parametry początkowe druku: PLA lub PETG, warstwa 0,2 mm, wypełnienie 20–30%, dysza 0,4 mm. Przed wydrukiem całości należy sprawdzić dopasowanie elementów do posiadanego sprzętu.

- [Instrukcja uruchomienia Raspberry Pi](pi-camera-master/docs/RASPBERRY_PI_SETUP.md)
- [Architektura kamery](pi-camera-master/docs/ARCHITECTURE.md)
- [API sprzętowe](pi-camera-master/docs/API.md)
- [Architektura CamApp](CamApp-master/docs/ARCHITECTURE.md)
- [Zgodność API CamApp](CamApp-master/docs/API_COMPATIBILITY.md)
