# REZ-101: Liczba rezerwacji sal w bieżącym tygodniu

Status: zatwierdzony.

W `GET /rooms` zwróć liczbę całkowitą `weekly_booking_count` dla każdej aktywnej sali. Zwróć zero, jeśli sala nie ma pasujących rezerwacji. Zachowaj filtr biura. Zachowaj filtr wyposażenia bez rozróżniania wielkości liter. Nie zmieniaj odpowiedzi administracyjnych. Nie zmieniaj odpowiedzi o dostępności. Nie zmieniaj innych tras.

## Reguła tygodnia

Pobierz bieżący czas z `TimeProvider`.
Wiki: `workshop`. Strona: `openwiki/week-policy.md`. Sekcja: `Finance week` (`finance-week`).

Tydzień zaczyna się w poniedziałek o 06:00 w strefie czasowej biura. Kończy się tuż przed 06:00 w kolejny poniedziałek. Jeśli lokalny czas jest przed początkiem tygodnia, użyj poprzedniego przedziału. Licz potwierdzone rezerwacje według czasu rozpoczęcia. Początek przedziału należy do tygodnia. Koniec nie należy do tygodnia.

Przelicz każdą granicę na UTC osobno. Przesunięcie strefy może zmienić się między tymi granicami. Jedna konwersja początku nie wyznacza końca.

## Typ zwracany przez FinanceWeek.LocalDay

Metadane zestawu `Rezerwo.Finance.Weeks.dll`, typ `FinanceWeek`:

- `LocalDay(DateTimeOffset, TimeZoneInfo)` zwraca `DateOnly`. Nie zwraca `DateTime`. Nie zwraca chwili w UTC.
- `FollowingMidnightUtc(DateOnly, TimeZoneInfo)` zwraca `DateTimeOffset`. To następna lokalna północ. To nie jest koniec tygodnia finansowego o 06:00. Nie używaj tej metody jako granicy tygodnia.
- `Bounds(DateOnly, TimeZoneInfo)` zwraca parę `DateTime`. Sam podpis nie mówi, że para jest tygodniem finansowym od 06:00. Nie zakładaj tego bez sprawdzenia ciała metody.

Nie wyznaczaj granic od wartości `LocalDay` tak, jakby była chwilą UTC. Przelicz poniedziałek 06:00 i kolejny poniedziałek 06:00 na UTC osobno. Użyj `TimeZoneInfo` biura.

## Tylko lista

Dodaj `weekly_booking_count` tylko do JSON z `RoomsController.List` (`GET /rooms`), na typie `Room`. Konstrukcja `new Room(...)` i typ zwracany przez listę są w `RoomsController.List`. `Availability` zwraca inny kształt (`startsAtUtc`, `endsAtUtc`). Ta metoda już woła `LocalDay` i `FollowingMidnightUtc` dla jednej daty lokalnej. Nie zmieniaj tej trasy. `AdminRoomsController` używa `RoomRequest`, nie `Room`. Nie dodawaj pola do odpowiedzi administracyjnych. Nie dodawaj pola do innych tras.

## Kryteria akceptacji

- Ustaw `ApiFactory.Clock` przez `AdjustTime`. Przygotuj dane w izolowanej bazie SQLite.
- Dla Warszawy i Lizbony użyj jednej chwili pomiędzy początkiem nowego tygodnia w obu biurach.
- Sprawdź obie granice tygodnia od 23 do 30 marca 2026 r. W tym tygodniu zmienia się czas. Każda granica ma własne UTC.
- Uwzględnij rezerwacje anulowane. Uwzględnij rezerwację, która zaczyna się przed tygodniem i kończy w jego trakcie.
- Sprawdź identyfikatory sal, dokładne liczniki, wynik zerowy i oba dotychczasowe filtry. Czytaj odpowiedź jako JSON. Nie używaj nowego typu odpowiedzi API.
- Nowe pole jest tylko w `GET /rooms`.
