# Architektura kamery Raspberry Pi

Kod `pi-camera` wykorzystuje statyczną klasę `Program` podzieloną na pliki `partial`. Moduły współdzielą stan urządzenia, ale mają odrębne zadania.

## Przepływ działania

1. `Program.Main` odczytuje argumenty i tworzy katalog wyjściowy.
2. W trybie sprzętowym inicjalizuje wyświetlacz, podgląd kamery, opcjonalne wejścia dotykowe i GPIO oraz serwer HTTP.
3. `CameraPreviewService` odczytuje strumień MJPEG z `rpicam-vid`, dekoduje klatki do RGB i emituje zdarzenie `FrameReady`.
4. Program zapisuje ostatnią klatkę w pamięci, rysuje podgląd i interfejs na framebufferze.
5. Podczas nagrywania klatki trafiają do tymczasowego pliku `*.rawmjpeg`. Po nagraniu `ffmpeg` konwertuje go na AVI/MJPEG albo MP4.
6. W trybie Full HQ podgląd jest chwilowo zatrzymywany, a zdjęcie wykonuje `rpicam-still`.
7. Panel Bootstrap komunikuje się z API katalogu; metadane zapisuje SQLite. Oryginały pozostają osobnymi plikami.

## Moduły

| Plik | Odpowiedzialność |
|---|---|
| `Program.cs` | Uruchomienie, argumenty, usługi i pętla aplikacji |
| `Program.Api.cs` | Serwer ASP.NET Core, pliki statyczne, endpointy kamery i katalogu |
| `Program.Auth.cs` | Opcjonalne logowanie, sesje i haszowanie haseł z solą |
| `Program.PersistentSettings.cs` | Odczyt i zapis ustawień JSON (`~/.config/pi-camera/settings.json`) |
| `Program.HardwareReset.cs` | Fizyczna procedura odzyskiwania dostępu |
| `Program.Stream.cs` | Transmisja obrazu za pomocą ffmpeg |
| `Program.Capture.cs` | Zdjęcia Full HQ i z podglądu, RAW/DNG, JPG/PNG/BMP |
| `Program.Video.cs` | Nagrywanie, konwersja, segmenty RandomFrame |
| `Program.ImageProcessing.cs` | Pikselizacja, kwantyzacja, palety, korekcja tonów i RGB |
| `Program.Display.cs` | Podgląd, pasek stanu, zakładki, galeria, komunikaty |
| `Program.Input.cs` | Klawiatura, dotyk i GPIO |
| `Program.Network.cs` | Wi-Fi, hotspot, adres IP, stan baterii |
| `Program.Glitch.cs` | Losowanie efektów i przywracanie poprzednich ustawień |
| `Program.Catalog.cs` | Routing katalogu i tryb demonstracyjny |
| `Services/PhotoCatalog.cs` | Model danych, walidacja i SQLite |
| `Services/CatalogEndpoints.cs` | Operacje REST, odpowiedzi HTTP |
| `wwwroot/catalog/` | Interfejs Bootstrap oraz JavaScript |

## Usługi sprzętowe

- `CameraPreviewService` rozpoznaje znaczniki JPEG i dekoduje klatki przez ImageSharp.
- `FramebufferDisplay` zapisuje RGB565 do framebufferu i rysuje elementy interfejsu.
- `GpioShutterService` odczytuje przyciski InputPullUp, filtruje drgania styków i udostępnia stan przycisku.
- `TouchInputService` skaluje współrzędne zdarzeń Linuksa do rozmiaru ekranu.
- `ImageLoader` wczytuje obrazy do buforów RGB.

## Współbieżność

| Blokada | Chroniony zasób |
|---|---|
| `_lastPreviewLock` | Ostatnia klatka podglądu |
| `_settingsLock` | Ustawienia |
| `_displayLock` | Rysowanie do framebufferu |
| `_previewRecordLock` | Stan nagrywania i plik |

## Zależności i sprzęt

`rpicam-vid` oraz `rpicam-still` obsługują kamerę; `ffmpeg` konwertuje wideo i łączy segmenty; `nmcli` zarządza Wi-Fi; `hostname -I` odczytuje IP. Urządzenia `/dev/fb0`, `/dev/input/eventX` i GPIO zapewniają lokalny interfejs. Stan baterii można pobierać z `/sys/class/power_supply`. Modele obudowy: [STL](../../README.md#11-obudowa-i-dokumentacja-techniczna).

Tryb `--catalog-only` pomija inicjalizację sprzętu i służy wyłącznie do prezentacji katalogu na komputerze. Testy xUnit wykorzystują TestServer i osobne bazy tymczasowe. Szczegóły: [dokumentacja zaliczeniowa](PROJEKT_ZALICZENIOWY.md).

[Pełna wcześniejsza dokumentacja (EN)](ARCHITECTURE_EN.md)
