import { computed, ref, watch } from 'vue';

export type ThemeSetting = 'system' | 'light' | 'dark';

const STORAGE_KEY = 'tuba-web-theme';

function readStoredTheme(): ThemeSetting {
  const value = localStorage.getItem(STORAGE_KEY);
  return value === 'light' || value === 'dark' || value === 'system' ? value : 'system';
}

export const themeSetting = ref<ThemeSetting>(readStoredTheme());
export const systemPrefersDark = ref(window.matchMedia('(prefers-color-scheme: dark)').matches);

const media = window.matchMedia('(prefers-color-scheme: dark)');
media.addEventListener('change', (event) => {
  systemPrefersDark.value = event.matches;
});

export const isDarkTheme = computed(
  () => themeSetting.value === 'dark' || (themeSetting.value === 'system' && systemPrefersDark.value)
);

export function applyTheme(): void {
  const html = document.documentElement;
  html.classList.remove('theme-light', 'theme-dark');
  html.classList.add(isDarkTheme.value ? 'theme-dark' : 'theme-light');
  const meta = document.querySelector('meta[name="theme-color"]');
  if (meta) meta.setAttribute('content', isDarkTheme.value ? '#202020' : '#f3f3f3');
}

export function cycleTheme(): void {
  const order: ThemeSetting[] = ['system', 'light', 'dark'];
  const index = order.indexOf(themeSetting.value);
  themeSetting.value = order[(index + 1) % order.length];
}

watch(
  [themeSetting, systemPrefersDark],
  () => {
    localStorage.setItem(STORAGE_KEY, themeSetting.value);
    applyTheme();
  },
  { immediate: true }
);
