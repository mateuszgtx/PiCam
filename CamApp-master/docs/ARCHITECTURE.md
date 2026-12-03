# Architektura aplikacji mobilnej CamApp

`App.cs` tworzy `MainPage`, a `MauiProgram.cs` konfiguruje aplikację i logowanie diagnostyczne. `MainPage.cs` odpowiada za interfejs, połączenia i galerię. `Models.cs` definiuje `MediaItem`, a `PhotoDownloadService.cs` zapisuje zdjęcia. `MainActivity.cs` uruchamia MAUI na Androidzie, zaś manifest określa uprawnienia sieciowe.

## Nawigacja

Aplikacja nie używa Shell ani NavigationPage. Zmienia zawartość głównego widoku pomiędzy menu kamer, WebView, galerią i podglądem zdjęcia. Zgodnie z komentarzami kodu ogranicza to problemy fragmentów Androida (`NavigationRootManager`, `jumpToStart`). `GalleryPage.cs` i `PhotoViewerPage.cs` pozostają pustymi plikami zastępczymi.

## Przepływ

1. Po starcie ekran pozostaje aktywny; zapisane adresy są wczytywane z Preferences (`SavedCameraDevices`). Domyślny adres przy braku urządzeń to `http://192.168.4.1:5000`.
2. Skanowanie sprawdza typowe adresy i podsieć `/24`, kolejno testując port 5000. Ręczne dodanie adresu uzupełnia `http://` i usuwa końcowy ukośnik.
3. Po sprawdzeniu portu aplikacja ustawia bieżący URL, ładuje WebView, opcjonalnie zapisuje adres i uruchamia monitor połączenia.
4. Monitor sprawdza port co trzy sekundy; po dwóch nieudanych próbach wraca do menu.
5. Galeria pobiera `GET /api/photos` i pokazuje obrazy oraz filmy w dwóch kolumnach. Zdjęcia otwiera wewnętrzny podgląd, filmy systemowy Launcher.
6. Przycisk Katalog otwiera adres `/catalog` w przeglądarce telefonu. SQLite znajduje się na serwerze kamery, nie w CamApp.

## Android

Test portu korzysta z `Java.Net.Socket` ze stałym timeoutem; lokalny IP pobierany jest przez `WifiManager`. Na pozostałych platformach używany jest DNS. Zapis zdjęć od API 29 wykorzystuje MediaStore i `IS_PENDING`, starsze wersje zapisują plik w Pictures i rejestrują go w MediaStore. Adresy urządzeń zapisują się jako tablica JSON w Preferences. Połączenie HTTP nie jest szyfrowane; jest przeznaczone do zaufanej sieci lokalnej.

[Pełna wcześniejsza dokumentacja (EN)](ARCHITECTURE_EN.md)
