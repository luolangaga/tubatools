import { computed, ref } from 'vue';

const STORAGE_KEY = 'tuba-web-favorites';

function readFavorites(): string[] {
  try {
    const raw = JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]');
    return Array.isArray(raw) ? raw.filter((item) => typeof item === 'string') : [];
  } catch {
    return [];
  }
}

export const favoriteIds = ref<string[]>(readFavorites());

function persist(): void {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(favoriteIds.value));
}

export const favoriteCount = computed(() => favoriteIds.value.length);

export function isFavorite(id: string): boolean {
  return favoriteIds.value.includes(id);
}

export function toggleFavorite(id: string): boolean {
  if (favoriteIds.value.includes(id)) {
    favoriteIds.value = favoriteIds.value.filter((item) => item !== id);
    persist();
    return false;
  }
  favoriteIds.value = [...favoriteIds.value, id];
  persist();
  return true;
}

export function clearFavorites(): void {
  favoriteIds.value = [];
  persist();
}
