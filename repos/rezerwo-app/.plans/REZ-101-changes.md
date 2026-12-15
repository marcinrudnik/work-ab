# REZ-101: Lista zmian w plikach

Ścieżki są podane względem katalogu głównego klonu warsztatowego.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomsController.cs`

Wstrzyknij `TimeProvider` do `RoomsController`. Pobierz strefę czasową biura przez projekcję `RoomRow`. Wyznacz lokalny dzień przez `FinanceWeek.LocalDay(now, zone)` (`DateOnly`). Lokalne granice tygodnia, czyli poniedziałek 06:00 i +7 dni, wyznacz przez `FinanceWeek.Bounds(day, zone)`. Jeśli lokalne `now` jest wcześniejsze niż `start`, użyj `Bounds(day.AddDays(-7), zone)`. Każdą granicę przelicz na UTC osobno przez `TimeZoneInfo.ConvertTimeToUtc(local, zone)` i dopiero te wartości porównuj z `starts_at_utc`. Zaktualizuj istniejący typ odpowiedzi `Room` zwracany przez `List`.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomModels.cs`

Dodaj `weekly_booking_count` do `Room`. Nie zmieniaj typów używanych przez pozostałe trasy.

## Dodaj `repos/rezerwo-app/api/tests/Rezerwo.Api.Tests/WeeklyRoomCountTests.cs`

Użyj stałego zegara dla Warszawy i Lizbony. Sprawdź obie granice tygodnia (poniedziałek 06:00 czasu lokalnego włącznie, następny poniedziałek 06:00 wyłącznie), zegar ustawiony na poniedziałek przed 06:00, anulowane rezerwacje, liczniki zerowe i oba filtry sal.
