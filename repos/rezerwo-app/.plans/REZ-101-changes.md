# REZ-101: Zatwierdzona lista zmian

1. `RoomsController.cs`, metoda `List`. Pobierz strefę czasową biura razem z danymi sal. Oblicz granice raz dla każdego wybranego biura. Nie traktuj `FinanceWeek.LocalDay` jako `DateTime` w UTC. Metoda zwraca `DateOnly`. Nie używaj `FollowingMidnightUtc` jako końca tygodnia. Przelicz poniedziałek 06:00 i kolejny poniedziałek 06:00 na UTC osobno. Zgrupuj liczby potwierdzonych rezerwacji według sali. Przekaż czas UTC do SQLite w tym samym formacie co `BookingService`. Ustaw `weekly_booking_count` tylko w `Room` zwracanym przez `List`.
2. `RoomModels.cs`. Dodaj licznik tylko do odpowiedzi z publicznej listy sal. Nie zmieniaj `RoomRequest`. Nie zmieniaj kształtu odpowiedzi `Availability`.
3. `WeeklyRoomCountTests.cs`. Przetestuj kryteria akceptacji z planu. Sprawdź osobne UTC obu granic. Sprawdź, że nowego pola nie ma poza `GET /rooms`. Po starcie `ApiFactory` przygotuj rezerwacje przez `Db`. Użyj identyfikatorów sal z `SqliteExtensions`.

Nie zmieniaj innych plików. Nie zmieniaj innych zachowań API.
