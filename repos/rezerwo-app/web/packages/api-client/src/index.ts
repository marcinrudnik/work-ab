export type Room = { id: string; name: string; office: string; capacity: number; equipment: string[] | null; hourlyRateMinor: number };
export type Availability = { startsAt: string; endsAt: string };
export type Office = { id: string; code: string; name: string; timeZone: string };
export type Booking = { id: string; roomId: string; roomName: string; office: string; startsAt: string; endsAt: string; title: string; attendees: number; status: "confirmed" | "cancelled" };
export type BookingInput = { roomId: string; startsAt: string; endsAt: string; title: string; attendees: number };

export const sampleRooms: Room[] = [
  { id: "wisla", name: "Wisła", office: "Warszawa", capacity: 12, equipment: ["projektor", "wideokonferencja", "tablica"], hourlyRateMinor: 12000 },
  { id: "odra", name: "Odra", office: "Warszawa", capacity: 8, equipment: ["wideokonferencja", "tablica"], hourlyRateMinor: 8000 },
  { id: "warta", name: "Warta", office: "Warszawa", capacity: 6, equipment: ["tablica"], hourlyRateMinor: 6000 },
  { id: "narew", name: "Narew", office: "Warszawa", capacity: 4, equipment: ["wideokonferencja"], hourlyRateMinor: 4000 },
  { id: "pilica", name: "Pilica", office: "Warszawa", capacity: 2, equipment: null, hourlyRateMinor: 2000 },
  { id: "tejo", name: "Tejo", office: "Lizbona", capacity: 10, equipment: ["projektor", "wideokonferencja"], hourlyRateMinor: 10000 },
  { id: "douro", name: "Douro", office: "Lizbona", capacity: 6, equipment: ["tablica"], hourlyRateMinor: 6000 },
  { id: "sado", name: "Sado", office: "Lizbona", capacity: 4, equipment: ["wideokonferencja"], hourlyRateMinor: 4000 },
];

export const sampleOffices: Office[] = [
  { id: "waw", code: "WAW", name: "Warszawa", timeZone: "Europe/Warsaw" },
  { id: "lis", code: "LIS", name: "Lizbona", timeZone: "Europe/Lisbon" },
];

export const sampleBookings: Booking[] = [
  { id: "booking-wisla-1", roomId: "wisla", roomName: "Wisła", office: "Warszawa", startsAt: "2026-11-23T09:00:00Z", endsAt: "2026-11-23T10:00:00Z", title: "Planowanie sprintu", attendees: 6, status: "confirmed" },
  { id: "booking-tejo-1", roomId: "tejo", roomName: "Tejo", office: "Lizbona", startsAt: "2026-11-23T13:00:00Z", endsAt: "2026-11-23T14:30:00Z", title: "Spotkanie zespołu", attendees: 4, status: "confirmed" },
  { id: "booking-narew-1", roomId: "narew", roomName: "Narew", office: "Warszawa", startsAt: "2026-11-24T11:00:00Z", endsAt: "2026-11-24T12:00:00Z", title: "Przegląd projektu", attendees: 3, status: "confirmed" },
  { id: "booking-douro-1", roomId: "douro", roomName: "Douro", office: "Lizbona", startsAt: "2026-11-25T10:00:00Z", endsAt: "2026-11-25T11:00:00Z", title: "Rozmowa z klientem", attendees: 2, status: "confirmed" },
];

export type ApiMode = "api" | "mock";
export const apiMode: ApiMode = process.env.NEXT_PUBLIC_API_MODE === "api" ? "api" : "mock";
const apiBaseUrl = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5078";

const officeNames: Record<number, string> = { 1: "Warszawa", 2: "Lizbona" };
const roomDetails: Record<string, Pick<Room, "name" | "office">> = {
  ...Object.fromEntries(sampleRooms.map((room) => [room.id, { name: room.name, office: room.office }])),
  "1": { name: "Wisła", office: "Warszawa" },
  "2": { name: "Odra", office: "Warszawa" },
  "3": { name: "Warta", office: "Warszawa" },
  "4": { name: "Narew", office: "Warszawa" },
  "5": { name: "Pilica", office: "Warszawa" },
  "6": { name: "Bzura", office: "Warszawa" },
  "7": { name: "Tejo", office: "Lizbona" },
  "8": { name: "Douro", office: "Lizbona" },
  "9": { name: "Sado", office: "Lizbona" },
};

type ApiRoom = { id: number | string; office_id?: number; officeId?: number; name: string; capacity: number; equipment: string[] | null; hourly_rate_minor?: number; hourlyRateMinor?: number; is_active?: boolean; isActive?: boolean };
type ApiBooking = { id: number | string; room_id?: number; roomId?: number; title?: string; attendees_count?: number; attendeesCount?: number; starts_at_utc?: string; startsAtUtc?: string; ends_at_utc?: string; endsAtUtc?: string; status: "confirmed" | "cancelled" };

function mapRoom(raw: ApiRoom): Room {
  return { id: String(raw.id), name: raw.name, office: officeNames[raw.office_id ?? raw.officeId ?? 0] ?? String(raw.office_id ?? raw.officeId ?? ""), capacity: raw.capacity, equipment: raw.equipment, hourlyRateMinor: raw.hourly_rate_minor ?? raw.hourlyRateMinor ?? 0 };
}

function mapBooking(raw: ApiBooking): Booking {
  const roomId = String(raw.room_id ?? raw.roomId ?? "");
  const details = roomDetails[roomId];
  return { id: String(raw.id), roomId, roomName: details?.name ?? roomId, office: details?.office ?? "", startsAt: raw.starts_at_utc ?? raw.startsAtUtc ?? "", endsAt: raw.ends_at_utc ?? raw.endsAtUtc ?? "", title: raw.title ?? "", attendees: raw.attendees_count ?? raw.attendeesCount ?? 0, status: raw.status };
}

function mapAvailability(raw: { startsAtUtc?: string; endsAtUtc?: string; starts_at_utc?: string; ends_at_utc?: string }): Availability {
  const startsAt = raw.startsAtUtc ?? raw.starts_at_utc ?? "";
  const endsAt = raw.endsAtUtc ?? raw.ends_at_utc ?? "";
  return { startsAt, endsAt };
}

/** Times typed in the form are wall-clock times of the person booking. */
function localToUtc(date: string, time: string): string { return new Date(`${date}T${time}:00`).toISOString(); }

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${apiBaseUrl}${path}`, { ...init, headers: { "Content-Type": "application/json", "X-User-Id": process.env.NEXT_PUBLIC_USER_ID ?? "1", ...init?.headers } });
  if (!response.ok) throw new Error(`API request failed (${response.status})`);
  return response.json() as Promise<T>;
}

export async function getRooms(): Promise<Room[]> { return apiMode === "api" ? (await request<ApiRoom[]>("/rooms")).map(mapRoom) : sampleRooms; }
export async function getAvailability(roomId: string, date: string): Promise<Availability[]> {
  return apiMode === "api" ? (await request<Array<{ startsAtUtc?: string; endsAtUtc?: string; starts_at_utc?: string; ends_at_utc?: string }>>(`/rooms/${roomId}/availability?date=${encodeURIComponent(date)}`)).map(mapAvailability) : [{ startsAt: "09:00", endsAt: "10:00" }, { startsAt: "13:00", endsAt: "14:30" }];
}
export async function createBooking(input: BookingInput & { date?: string }): Promise<{ id: string }> {
  if (apiMode === "api") {
    const date = input.date ?? "1970-01-01";
    const raw = await request<ApiBooking>("/bookings", { method: "POST", body: JSON.stringify({ roomId: Number(input.roomId), title: input.title, attendeesCount: input.attendees, startsAtUtc: localToUtc(date, input.startsAt), endsAtUtc: localToUtc(date, input.endsAt) }) });
    return { id: String(raw.id) };
  }
  return { id: `booking-${input.roomId}-${input.date ?? "new"}` };
}
export async function getBookings(mine = false): Promise<Booking[]> { return apiMode === "api" ? (await request<ApiBooking[]>(`/bookings${mine ? "?mine=true" : ""}`)).map(mapBooking) : sampleBookings; }
export async function createRoom(input: { name: string; officeId: string; capacity: number }): Promise<Room> {
  if (apiMode === "api") {
    const raw = await request<{ id: number }>("/admin/rooms", { method: "POST", body: JSON.stringify({ ...input, officeId: Number(input.officeId) }) });
    return { id: String(raw.id), name: input.name, office: officeNames[Number(input.officeId)] ?? input.officeId, capacity: input.capacity, equipment: [], hourlyRateMinor: 0 };
  }
  return { id: `room-${Date.now()}`, name: input.name, office: officeNames[Number(input.officeId)] ?? input.officeId, capacity: input.capacity, equipment: [], hourlyRateMinor: 0 };
}
