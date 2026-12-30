import { reactive, computed } from 'vue';
import zh from './Strings/zh-CN/Resources';
import en from './Strings/en-US/Resources';
import thanksZh from './Strings/zh-CN/Thanks';
import thanksEn from './Strings/en-US/Thanks';
import compZh from '../components/Strings/zh-CN/Resources';
import compEn from '../components/Strings/en-US/Resources';
import { projectStats } from './services/projectStats';

export type SiteLocale = 'zh-CN' | 'en-US';
type Messages = Record<string, string>;

const STORAGE_KEY = 'site-locale';

const messages: Record<SiteLocale, Messages> = {
  'zh-CN': { ...(compZh as Messages), ...(thanksZh as Messages), ...(zh as Messages) },
  'en-US': { ...(compEn as Messages), ...(thanksEn as Messages), ...(en as Messages) }
};

function detectInitialLocale(): SiteLocale {
  try {
    const saved = localStorage.getItem(STORAGE_KEY);
    if (saved === 'zh-CN' || saved === 'en-US') return saved;
  } catch {
    /* ignore */
  }
  return typeof navigator !== 'undefined' && navigator.language?.toLowerCase().startsWith('zh')
    ? 'zh-CN'
    : 'en-US';
}

// 使用 reactive 对象确保读取 locale 的任何模板 / computed / 函数都会建立响应式依赖
const state = reactive({ locale: detectInitialLocale() });

function interpolate(text: string, values?: Record<string, string | number | boolean | null | undefined>): string {
  if (!values) return text;
  return text.replace(/\{(\w+)\}/g, (_, key: string) =>
    values[key] !== undefined && values[key] !== null ? String(values[key]) : `{${key}}`
  );
}

export function t(key: string, values?: Record<string, string | number | boolean | null | undefined>): string {
  const loc = state.locale;
  const dict = messages[loc] || messages['zh-CN'];
  const raw = dict[key] ?? messages['zh-CN'][key] ?? key;
  if (!raw.includes('{')) return raw;
  // 默认注入动态项目统计（读取 reactive 属性，stats 刷新或切换语言时自动重算）；
  // 调用方显式传入的 values 优先级更高。
  const merged: Record<string, string | number | boolean | null | undefined> = {
    version: projectStats.version,
    totalTools: projectStats.totalTools,
    bundledTools: projectStats.bundledTools,
    builtinTools: projectStats.builtinTools,
    ...values
  };
  return interpolate(raw, merged);
}

export function setLocale(locale: SiteLocale) {
  state.locale = locale;
  try {
    localStorage.setItem(STORAGE_KEY, locale);
  } catch {
    /* ignore */
  }
  if (typeof document !== 'undefined') {
    document.documentElement.lang = locale;
  }
}

export function toggleLocale() {
  setLocale(state.locale === 'zh-CN' ? 'en-US' : 'zh-CN');
}

if (typeof document !== 'undefined') {
  document.documentElement.lang = state.locale;
}

export const reactiveI18n = {
  get locale(): SiteLocale {
    return state.locale;
  },
  t
};

export function useSiteI18n() {
  return {
    locale: computed(() => state.locale),
    isZh: computed(() => state.locale === 'zh-CN'),
    t,
    setLocale,
    toggleLocale
  };
}
