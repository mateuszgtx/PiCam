# Konfiguracja kamery na Raspberry Pi

Instrukcja uruchomienia `pi-camera` w Raspberry Pi OS.

## 1. Przygotowanie systemu

Zaktualizuj system i zainstaluj narzędzia:

```bash
sudo apt update
sudo apt install -y rpicam-apps ffmpeg network-manager
```

Sprawdź dostępność narzędzi kamery:

```bash
rpicam-vid --version
rpicam-still --version
```

Sprawdź kamerę poza aplikacją:

```bash
rpicam-still -o test.jpg
```

## 2. Wyświetlacz framebuffer

Domyślna ścieżka framebuffer:

```text
/dev/fb0
```

Sprawdź, czy istnieje:

```bash
ls -l /dev/fb0
```

Jeśli wyświetlacz używa innego urządzenia, podaj jego ścieżkę:

```bash
--fb=/dev/fb1
```

## 3. Ekran dotykowy

Znajdź urządzenie wejściowe:

```bash
ls -l /dev/input/
cat /proc/bus/input/devices
```

Uruchom aplikację z wybranym urządzeniem:

```bash
--touch=/dev/input/event0
```

Jeśli osie są odwrócone, użyj:

```bash
--invert-x=true
--invert-y=true
```

Domyślna wartość `invertY` to `true`.

## 4. Przyciski GPIO

Główny przycisk migawki:

```bash
--gpio-pin=17
```

Dodatkowe przyciski:

```bash
--button-tab-pin=27
--button-mode-pin=22
--button-prev-pin=5
--button-next-pin=6
--button-gallery-pin=13
--button-video-pin=19
```

Przyciski działają jako `InputPullUp`; najprostsze połączenie:

```text
GPIO ---- button ---- GND
```

## 5. Kompilacja i publikacja

Z katalogu projektu:

```bash
cd pi-camera-master/pi-camera
dotnet restore
dotnet publish -c Release -r linux-arm64 --self-contained true -o ./publish
```

Dla 32-bitowego Raspberry Pi OS użyj `linux-arm` zamiast `linux-arm64`:

```bash
dotnet publish -c Release -r linux-arm --self-contained true -o ./publish
```

Skopiuj opublikowane pliki do `/opt/pi-camera`:

```bash
sudo mkdir -p /opt/pi-camera
sudo cp -r ./publish/* /opt/pi-camera/
sudo chmod +x /opt/pi-camera/pi-camera
```

## 6. Pierwsze ręczne uruchomienie

```bash
sudo /opt/pi-camera/pi-camera \
  --fb=/dev/fb0 \
  --width=480 \
  --height=320 \
  --out=/home/admin/Pictures/PiCamera \
  --api=true \
  --api-url=http://0.0.0.0:5000
```

Po poprawnym uruchomieniu interfejs `CEGŁA` pojawi się na wyświetlaczu, a panel webowy będzie dostępny pod adresem:

```text
http://<RASPBERRY_PI_IP>:5000
```

Sprawdź adres IP Raspberry Pi:

```bash
hostname -I
```

## 7. Usługa systemd

Utwórz jednostkę systemd:

```bash
sudo nano /etc/systemd/system/pi-camera.service
```

Wklej:

```ini
[Unit]
Description=Pi Camera
After=network-online.target
Wants=network-online.target

[Service]
Type=simple
User=root
WorkingDirectory=/opt/pi-camera
ExecStart=/opt/pi-camera/pi-camera --fb=/dev/fb0 --width=480 --height=320 --out=/home/admin/Pictures/PiCamera --api=true --api-url=http://0.0.0.0:5000
Restart=on-failure
RestartSec=3

[Install]
WantedBy=multi-user.target
```

Włącz i uruchom usługę:

```bash
sudo systemctl daemon-reload
sudo systemctl enable pi-camera
sudo systemctl start pi-camera
```

Wyświetl logi:

```bash
sudo journalctl -u pi-camera -f
```

## 8. Wi-Fi i hotspot

Aplikacja steruje Wi-Fi przez `nmcli`. Sprawdź stan NetworkManager:

```bash
nmcli radio wifi
nmcli connection show
```

Ustawienia hotspotu:

```text
SSID: PiCamera
Hasło: wartość CEGLA_HOTSPOT_PASSWORD (ustaw własne hasło)
```

Można zmienić nazwę sieci parametrem startowym. Hasło najlepiej ustawić w zmiennej środowiskowej.

```bash
--hotspot-ssid=MyCamera
# Hasło: CEGLA_HOTSPOT_PASSWORD w środowisku usługi
```

## 9. Stan baterii

Aplikacja próbuje odczytać stan baterii z:

1. pliku wskazanego przez `--battery-file`,
2. `/sys/class/power_supply/*/capacity`,
3. polecenia wskazanego przez `--battery-command`.

Przykład z plikiem:

```bash
--battery-file=/tmp/battery_percent
```

Przykład z poleceniem:

```bash
--battery-command="cat /sys/class/power_supply/BAT0/capacity"
```

Wartość może być liczbą, np. `74`, albo procentem `74%`.

## 10. Obudowa do druku 3D

Modele obudowy są w [`../stl`](../stl). Podstawowe informacje o modelach i ustawieniach druku zawiera [`../../README.md#11-obudowa-i-dokumentacja-techniczna`](../../README.md#11-obudowa-i-dokumentacja-techniczna).

## 11. Rozwiązywanie problemów

### Podgląd kamery się nie uruchamia

Sprawdź `rpicam-vid` bezpośrednio:

```bash
rpicam-vid --codec mjpeg -t 3000 --width 480 --height 320 --nopreview -o test.mjpg
```

### Nie działa fotografowanie Full HQ

Sprawdź `rpicam-still` bezpośrednio:

```bash
rpicam-still --nopreview --immediate -o test.jpg
```

### Konwersja wideo kończy się błędem

Sprawdź `ffmpeg`:

```bash
ffmpeg -version
```

Po błędzie konwersji plik `*.rawmjpeg` zwykle pozostaje w katalogu wyjściowym do diagnostyki.

### Problemy z uprawnieniami

Do wstępnych testów użyj `sudo`. W konfiguracji produkcyjnej ustaw odpowiednie grupy i reguły `udev` dla framebuffer, wejść i GPIO.

### Panel webowy niedostępny

Sprawdź parametry uruchomienia:

```bash
--api=true --api-url=http://0.0.0.0:5000
```

Następnie sprawdź adres IP Raspberry Pi i zaporę sieciową:

```bash
hostname -I
sudo ss -ltnp | grep 5000
```

## 12. Katalog zdjęć

Katalog jest dostępny pod `/catalog`. Baza SQLite powstaje w katalogu zdjęć albo pod ścieżką ustawioną przez `CEGLA_CATALOG_DB`. Ustaw prywatny plik środowiskowy dla usługi, np. przez `EnvironmentFile=` w sekcji `[Service]`; nie dodawaj go do Git. Szczegóły: [dokumentacja projektu](PROJEKT_ZALICZENIOWY.md).

[Wcześniejsza wersja angielska](RASPBERRY_PI_SETUP_EN.md)
