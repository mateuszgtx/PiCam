# Zgodność CamApp z API kamery

CamApp nie jest serwerem; łączy się z `pi-camera` przez lokalny HTTP. Typowy adres: `http://192.168.4.1:5000`. Można podać inny adres ręcznie. WebView wyświetla główną stronę serwera (`GET /`).

## Galeria

```http
GET /api/photos
```

Oczekiwana odpowiedź (przykład):

```json
[
  {"name":"IMG_20260101_120000000.jpg","size":123456,"created":"2026-01-01T12:00:00","url":"/api/photos/IMG_20260101_120000000.jpg"}
]
```

Pole `url` musi zaczynać się od `/`, ponieważ klient dokleja je do adresu bazowego. Serwer powinien zwracać odpowiedni Content-Type obrazu lub filmu. Obrazy: `.jpg`, `.jpeg`, `.png`, `.bmp`. Filmy: `.mp4`, `.avi`, `.mjpeg`, `.rawmjpeg`.

Pobieranie na Androidzie 10+ zapisuje zdjęcia przez MediaStore do `Pictures/CamApp`; starsze systemy korzystają z publicznego folderu Pictures, a pozostałe platformy z katalogu danych aplikacji. Udostępnianie wykorzystuje plik tymczasowy w pamięci podręcznej i systemowe menu.

Nowy przycisk Katalog otwiera `/catalog` w przeglądarce. Operacje CRUD wykonuje panel webowy, nie natywny ekran MAUI. Wymaga to nowej wersji backendu. Uwierzytelnienie przeglądarki jest niezależne.

[Pełna wcześniejsza dokumentacja (EN)](API_COMPATIBILITY_EN.md)
