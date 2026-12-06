// Calls to the Garden service (services/garden): the daily watering streak
import { GARDEN_URL } from "./config";
import type { AuthFetch } from "./http";

export interface StreakDay {
  date: string;      // yyyy-MM-dd
  watered: boolean;
}

export interface Streak {
  current: number;
  longest: number;
  wateredToday: boolean;
  atRisk: boolean;              // has a streak but not watered today
  totalDays: number;
  lastWateredDate: string | null;
  lastWateredAtUtc: string | null;
  week: StreakDay[];            // 7 days, the last one is today
}

export interface WateringResult {
  streak: Streak;
  firstTimeToday: boolean;
  milestoneReached: boolean;
}

export const gardenApi = (authFetch: AuthFetch) => ({
  streak: () => authFetch<Streak>(`${GARDEN_URL}/api/garden/streak`),

  recordWatering: () => authFetch<WateringResult>(`${GARDEN_URL}/api/garden/watering`, { method: "POST" }),
});
