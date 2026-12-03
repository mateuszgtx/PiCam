# Rozwiązywanie problemów w CamApp

| Problem | Sprawdź |
|---|---|
| Kamera niewidoczna | Telefon i Raspberry Pi w tej samej sieci; wpisz ręcznie `http://192.168.4.1:5000` lub właściwe IP; sprawdź port 5000. |
| Wolne skanowanie | Porty sprawdzane są kolejno, celowo dla stabilności Androida. |
| Pusty WebView | Otwórz URL w przeglądarce; sprawdź usługę kamery i adres nasłuchiwania (w trybie sprzętowym `0.0.0.0`, nie tylko localhost). |
| Galeria się nie ładuje | Sprawdź `GET /api/photos`: tablica z `name`, `size`, `created`, `url` rozpoczynającym się od `/`. |
| Obraz lub film nie otwiera się | Sprawdź URL, typ MIME i rozszerzenie; MP4 zwykle zapewnia dobrą zgodność z Androidem. |
| Nie działa pobieranie lub udostępnianie | Sprawdź wolne miejsce, adres pliku, poprawność danych obrazu oraz dostępność aplikacji do udostępniania. |
| Powrót do menu kamer | Monitor po dwóch nieudanych kontrolach portu uznaje połączenie za zerwane; sprawdź Wi-Fi, hotspot lub restart urządzenia. |
| Katalog nie otwiera się | Zaktualizuj pi-camera, sprawdź `/catalog` w przeglądarce i zaloguj się, jeśli ochrona hasłem jest włączona. |

Na Androidzie 10+ zdjęcia zapisują się w `Pictures/CamApp` przez MediaStore. Starsze wersje korzystają z publicznego Pictures. Jeżeli nie działa kompilacja:

```bash
dotnet workload list
dotnet workload install maui
dotnet restore CamApp/CamApp.csproj
dotnet build CamApp/CamApp.csproj -f net10.0-android -c Debug
```

Interfejs jest po polsku; przy przyszłej lokalizacji warto przenieść napisy do plików zasobów.

[Pełna wcześniejsza dokumentacja (EN)](TROUBLESHOOTING_EN.md)
