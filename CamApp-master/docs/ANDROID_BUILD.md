# Kompilacja CamApp na Androida

Docelowy framework: `net10.0-android`. Przygotuj .NET 10 SDK, workload MAUI, Android SDK, narzędzia Java oraz emulator lub urządzenie z debugowaniem USB.

```bash
dotnet workload install maui
dotnet workload list
dotnet restore CamApp/CamApp.csproj
dotnet build CamApp/CamApp.csproj -f net10.0-android -c Debug
```

Uruchomienie na podłączonym urządzeniu:

```bash
adb devices
dotnet build CamApp/CamApp.csproj -f net10.0-android -t:Run
```

Pakiet Release:

```bash
dotnet publish CamApp/CamApp.csproj -f net10.0-android -c Release
```

Pliki APK/AAB zwykle powstają w `CamApp/bin/Release/net10.0-android/` lub podkatalogu `publish`. Instalacja gotowego APK: `adb install -r path/to/app.apk`.

## Identyfikacja i uprawnienia

W pliku projektu: `ApplicationTitle=CamApp`, `ApplicationId=com.companyname.camapp`, `ApplicationDisplayVersion=1.0`, `ApplicationVersion=6`. Etykieta manifestu: CEGŁA. Przed publiczną dystrybucją zmień identyfikator na unikalny.

Uprawnienia: `ACCESS_NETWORK_STATE`, `ACCESS_WIFI_STATE`, `INTERNET` oraz `WRITE_EXTERNAL_STORAGE` do API 28. Na Androidzie 10+ zapis zdjęć działa przez MediaStore. Manifest i konfiguracja sieci dopuszczają lokalny HTTP (`cleartextTrafficPermitted=true`). Używaj zaufanej sieci.

Do testowania wystarcza pakiet deweloperski. W dystrybucji publicznej użyj własnego klucza podpisu; nie zapisuj go ani hasła w repozytorium.

## Lista kontroli

Sprawdź uruchomienie bez zapisanych urządzeń, ręczne dodanie IP (z `http://` i bez), skanowanie przy dostępnej i wyłączonej kamerze, połączenie z hotspotem, WebView, galerię, katalog, podgląd, filmy, pobieranie, udostępnianie i reakcję na utratę połączenia.

[Pełna wcześniejsza dokumentacja (EN)](ANDROID_BUILD_EN.md)
