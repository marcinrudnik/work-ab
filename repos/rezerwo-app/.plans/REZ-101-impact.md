# REZ-101: Mapa wpływu

Reguła licznika: poniedziałek 06:00 czasu lokalnego biura do kolejnego poniedziałku 06:00, wyłącznie. Licz czas rozpoczęcia rezerwacji potwierdzonych. Pole tylko na `GET /rooms`: `weekly_booking_count`, na typie `Room` zwracanym przez listę.

Fakt widać w pliku. Wniosek łączy fakty i nie jest osobnym symbolem.

## rezerwo-app

- `RoomsController.cs`, `RoomsController.List`. Fakt. `GET /rooms` zwraca `IEnumerable<Room>` i nie liczy tygodnia. Konstrukcja `new Room(...)` i ten typ zwracany są w `List`. Skutek. `weekly_booking_count` powstaje tutaj, na `Room` z listy. Nie dodawaj pola do innych tras.

## rezerwo-e2e

- `api-rooms.spec.ts`. Fakt. Dla każdego elementu `GET /rooms` test wymaga dokładnie kluczy `capacity`, `equipment`, `hourly_rate_minor`, `id`, `is_active`, `name`, `office_id`. Skutek. Dopisanie `weekly_booking_count` łamie to porównanie, gdy test działa.
- `playwright.config.ts`. Fakt. Projekt `api`, który uruchamia `api-rooms.spec.ts`, jest w konfiguracji tylko przy ustawionym `REZERWO_API_URL`. Wniosek. Bez tej zmiennej dokładne klucze nie są sprawdzane. To nie znaczy, że kontrakt jest zgodny z nowym polem.

## rezerwo-reports

- `raport_tygodniowy.py`, `_week_bounds`. Fakt. Początek to poniedziałek o `time.min`. Koniec to kolejny poniedziałek o `time.min`. Każda granica jest osobno na UTC. Skutek. Raport liczy tydzień od północy, nie od 06:00. Liczba może różnić się od `weekly_booking_count`. Nie musi różnić się zawsze.

Poza tymi trzema miejscami mapa nie przypisuje skutku.
