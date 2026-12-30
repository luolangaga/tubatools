<template>
  <WinToolTipService />
  <WinTitleBar
    ref="titleBarRef"
    class="site-titlebar"
    :Title="t('app.name')"
    :IsPaneToggleButtonVisible="!isTopNavMode"
    TitleBarContentHorizontalAlignment="Stretch"
    :IconSource="appIconSource"
    @PaneToggleRequested="onTopBarToggle">
    <div ref="searchContainerRef" class="site-search-inline">
      <div class="site-search-field" :class="{ 'is-focused': searchFocused }">
        <span class="site-icon site-search-glyph" aria-hidden="true">&#xE721;</span>
        <input
          ref="searchInputRef"
          v-model="searchQuery"
          type="text"
          class="site-search-native-input"
          :placeholder="t('search.placeholder')"
          :aria-label="t('search.placeholder')"
          role="combobox"
          aria-autocomplete="list"
          :aria-expanded="searchPanelOpen"
          aria-controls="site-inline-search-list"
          :aria-activedescendant="searchActiveIndex >= 0 ? `tss-${searchActiveIndex}` : undefined"
          autocomplete="off"
          @focus="onSearchFocus"
          @input="onSearchInput"
          @keydown="onSearchKeydown" />
        <kbd v-if="!searchQuery" class="site-search-kbd" @click="openSearchModal">Ctrl K</kbd>
        <button
          v-else
          type="button"
          class="site-search-clear"
          :aria-label="t('rank.close')"
          @click="clearInlineSearch">
          <span class="site-icon" aria-hidden="true">&#xE711;</span>
        </button>
      </div>

      <Teleport to="body">
        <div
          v-if="searchPanelOpen"
          id="site-inline-search-list"
          ref="searchDropdownRef"
          class="site-search-dropdown"
          :style="searchDropdownStyle">
          <SiteSearchResults
            :items="inlineResults"
            :active-index="searchActiveIndex"
            :query="searchQuery"
            id-prefix="tss"
            @select="goSearchItem"
            @hover="idx => (searchActiveIndex = idx)" />
        </div>
      </Teleport>
    </div>

    <template #RightHeader>
      <button
        class="site-topbar-btn site-search-trigger-btn"
        type="button"
        :title="t('search.placeholder')"
        :aria-label="t('search.placeholder')"
        @click="openSearchModal">
        <span class="site-icon" aria-hidden="true">&#xE721;</span>
      </button>

      <button
        class="site-topbar-btn site-lang-toggle"
        type="button"
        :title="t('topbar.langSwitch')"
        :aria-label="t('topbar.langSwitch')"
        @click="toggleLocale">
        <span class="site-icon site-lang-globe" aria-hidden="true">&#xE774;</span>
        <span class="site-lang-label">{{ locale === 'zh-CN' ? 'EN' : '中' }}</span>
      </button>

      <button
        class="site-topbar-btn site-theme-toggle"
        type="button"
        :title="themeLabel"
        :aria-label="themeLabel"
        @click="cycleTheme">
        <span class="site-icon site-theme-glyph" aria-hidden="true">{{ themeGlyph }}</span>
      </button>
    </template>
  </WinTitleBar>

  <div class="site-app-content">
    <div class="site-nav-host">
      <WinNavigationView
        :SelectedItem="selectedNavigationItem"
        :PaneDisplayMode="navPosition"
        :MenuItems="navMenuItems"
        :FooterMenuItems="navFooterItems"
        v-model:IsPaneOpen="isPaneOpen"
        IsBackButtonVisible="Collapsed"
        :IsPaneToggleButtonVisible="false"
        :IsSettingsVisible="false"
        @ItemInvoked="onNavigationItemInvoked">
        <router-view v-slot="{ Component }">
          <Transition
            appear
            :enter-active-class="pageTransitionEnter"
            :leave-active-class="pageTransitionLeave">
            <div
              v-if="Component"
              :key="route.name"
              class="site-page-view active">
              <component :is="Component" />
            </div>
          </Transition>
        </router-view>
      </WinNavigationView>
    </div>
  </div>

  <SiteSearchModal :open="searchModalOpen" @close="searchModalOpen = false" />
</template>

<script setup>
import { ref, watch, provide, computed, onMounted, onBeforeUnmount, nextTick } from 'vue';
import WinTitleBar from '../components/WinTitleBar.vue';
import WinNavigationView from '../components/WinNavigationView.vue';
import WinToolTipService from '../components/WinToolTipService.vue';
import SiteSearchResults from './components/SiteSearchResults.vue';
import SiteSearchModal from './components/SiteSearchModal.vue';
import { useRoute, useRouter } from 'vue-router';
import { pageTags } from './router';
import { searchSite, preloadSearchIndex } from './search';
import { useSiteI18n } from './i18n';
import { findDocByPath } from './services/docsService';
import { ensureSiteStats } from './services/releaseService';
import logoUrl from '../assets/site/logo.png';
import {
  DefaultNavigationTransitionInfo,
  NavigationTrigger_BackNavigatingAway,
  NavigationTrigger_BackNavigatingTo,
  NavigationTrigger_NavigatingAway,
  NavigationTrigger_NavigatingTo,
  getNavigationTransitionInfoClassName
} from '../utils/navigationTransitionInfo';

const { t, locale, toggleLocale } = useSiteI18n();

const titleBarRef = ref(null);
const route = useRoute();
const router = useRouter();
const currentPage = computed(() => (typeof route.name === 'string' ? route.name : 'home'));
const navPosition = ref('Top');
const isTopNavMode = computed(() => navPosition.value === 'Top');
const isPaneOpen = ref(localStorage.getItem('winui-pane-open') === 'true');
const themeSetting = ref(readStoredSetting('winui-theme-setting', 'system', ['system', 'light', 'dark']));

const themeOrder = ['system', 'light', 'dark'];
const themeLabels = {
  system: 'topbar.themeSystem',
  light: 'topbar.themeLight',
  dark: 'topbar.themeDark'
};
const themeGlyphs = {
  system: '\uE9A6',
  light: '\uE706',
  dark: '\uE708'
};
const themeLabel = computed(() => t('topbar.themeTip', { mode: t(themeLabels[themeSetting.value]) }));
const themeGlyph = computed(() => themeGlyphs[themeSetting.value] ?? themeGlyphs.system);
const cycleTheme = () => {
  const index = themeOrder.indexOf(themeSetting.value);
  themeSetting.value = themeOrder[(index + 1) % themeOrder.length];
};

/* 克制的 WinUI 页面切换过渡 */
const navigationTransitionInfo = ref(DefaultNavigationTransitionInfo);
const pageTransitionEnter = ref(getNavigationTransitionInfoClassName(navigationTransitionInfo.value, NavigationTrigger_NavigatingTo));
const pageTransitionLeave = ref(getNavigationTransitionInfoClassName(navigationTransitionInfo.value, NavigationTrigger_NavigatingAway));

router.afterEach((to, from) => {
  const historyState = router.options.history.state;
  const isBack = historyState?.forward === from.fullPath;
  const NavigationTrigger = isBack ? NavigationTrigger_BackNavigatingTo : NavigationTrigger_NavigatingTo;
  const NavigationLeaveTrigger = isBack ? NavigationTrigger_BackNavigatingAway : NavigationTrigger_NavigatingAway;
  pageTransitionEnter.value = getNavigationTransitionInfoClassName(navigationTransitionInfo.value, NavigationTrigger);
  pageTransitionLeave.value = getNavigationTransitionInfoClassName(navigationTransitionInfo.value, NavigationLeaveTrigger);
});

/* 中英双语页面级 SEO（随路由与语言切换实时更新），文案与 Worker 首屏注入共用 */
import { pageSeoZh, pageSeoEn } from './seoData.mjs';

const siteName = '图吧工具箱CE';
const SITE_ORIGIN = 'https://tubawinui3.cn';

function setMeta(attr, name, content) {
  const selector = attr === 'meta'
    ? `meta[name="${name}"], meta[property="${name}"]`
    : `link[rel="${name}"]`;
  let el = document.head.querySelector(selector);
  if (!el) {
    el = document.createElement(attr === 'meta' ? 'meta' : 'link');
    if (attr === 'meta') {
      el.setAttribute(name.startsWith('og:') || name.startsWith('twitter:') ? 'property' : 'name', name);
    } else {
      el.setAttribute('rel', name);
    }
    document.head.appendChild(el);
  }
  el.setAttribute(attr === 'meta' ? 'content' : 'href', content);
}

function updateSeo(to) {
  const name = typeof to?.name === 'string' ? to.name : 'home';
  const isEn = locale.value === 'en-US';
  const seoMap = isEn ? pageSeoEn : pageSeoZh;
  let title = '';
  let description = '';
  let canonicalPath = to?.path || '/';
  const isNotFound = name === 'not-found';

  if (name === 'docs') {
    const cat = String(to?.params?.cat || '');
    const file = String(to?.params?.file || '');
    const doc = findDocByPath(cat, file);
    if (doc) {
      title = isEn ? `${doc.title} — Tuba Toolbox CE Docs` : `${doc.title} — 图吧工具箱CE文档`;
      description = doc.description || (isEn ? `Tuba Toolbox CE documentation: ${doc.title}` : `图吧工具箱CE文档：${doc.title}`);
    } else {
      title = isEn ? 'Docs Not Found — Tuba Toolbox CE' : '文档未找到 — 图吧工具箱CE';
      description = t('docs.notFoundDesc');
      canonicalPath = '/';
    }
  } else if (isNotFound) {
    title = isEn ? '404 Page Not Found — Tuba Toolbox CE' : '404 页面未找到 — 图吧工具箱CE';
    description = t('notfound.desc');
    canonicalPath = '/';
  } else {
    const pair = seoMap[name] || pageSeoZh[name] || pageSeoZh.home;
    title = pair[0];
    description = pair[1];
  }

  const canonicalUrl = `${SITE_ORIGIN}${canonicalPath === '/' ? '/' : canonicalPath}`;
  document.title = title;
  setMeta('meta', 'description', description);
  setMeta('meta', 'robots', isNotFound ? 'noindex, follow' : 'index, follow, max-image-preview:large');
  setMeta('meta', 'og:title', title);
  setMeta('meta', 'og:description', description);
  setMeta('meta', 'og:site_name', siteName);
  setMeta('meta', 'og:url', canonicalUrl);
  setMeta('meta', 'og:locale', isEn ? 'en_US' : 'zh_CN');
  setMeta('meta', 'twitter:title', title);
  setMeta('meta', 'twitter:description', description);
  setMeta('link', 'canonical', canonicalUrl);

  const prevLd = document.getElementById('seo-jsonld');
  if (name === 'mushroom') {
    const el = prevLd ?? document.createElement('script');
    el.id = 'seo-jsonld';
    el.type = 'application/ld+json';
    el.textContent = JSON.stringify({
      '@context': 'https://schema.org',
      '@type': 'WebApplication',
      name: '毒蘑菇测试 VolumeShader',
      url: `${SITE_ORIGIN}/mushroom`,
      applicationCategory: 'UtilitiesApplication',
      operatingSystem: 'Any',
      browserRequirements: 'WebGL',
      offers: { '@type': 'Offer', price: '0', priceCurrency: 'CNY' }
    });
    if (!prevLd) document.head.appendChild(el);
  } else if (prevLd) {
    prevLd.remove();
  }
}

watch([() => route.fullPath, locale], () => updateSeo(route), { immediate: true, flush: 'post' });

provide('themeSetting', themeSetting);
provide('navPosition', navPosition);

const appIconSource = { ImageSource: logoUrl };

const githubMarkSvg = 'data:image/svg+xml;utf8,' + encodeURIComponent(
  '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><path d="M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12"/></svg>'
);

const navMenuItems = computed(() => [
  { Tag: 'home', Icon: '\uE80F', Content: t('nav.home') },
  { Tag: 'download', Icon: '\uE896', Content: t('nav.download') },
  { Tag: 'features', Icon: '\uE91B', Content: t('nav.features') },
  { Tag: 'why', Icon: '\uE73E', Content: t('nav.why') },
  { Tag: 'docs', Icon: '\uE8A1', Content: t('nav.docs') },
  {
    Tag: 'lab',
    Icon: '\uE9D5',
    Content: t('nav.lab'),
    SelectsOnInvoked: false,
    MenuItems: [
      { Tag: 'ranking', Icon: '\uE9D2', Content: t('nav.ranking') },
      { Tag: 'latency', Icon: '\uE9D9', Content: t('nav.latency') },
      { Tag: 'telemetry', Icon: '\uE9D9', Content: t('nav.telemetry') },
      { Tag: 'mushroom', Icon: '\uE9F5', Content: t('nav.mushroom') }
    ]
  },
  { Tag: 'about', Icon: '\uE946', Content: t('nav.about') }
]);

const navFooterItems = computed(() => [
  { Tag: 'github', Icon: { ImageSource: githubMarkSvg }, Content: t('nav.github') }
]);

const findNavItem = tag => {
  for (const item of navMenuItems.value) {
    if (item.Tag === tag) return item;
    const child = item.MenuItems?.find(entry => entry.Tag === tag);
    if (child) return child;
  }
  return undefined;
};

const selectedNavigationItem = computed({
  get: () => {
    if (currentPage.value === 'sponsors' || currentPage.value === 'not-found') {
      return undefined;
    }
    if (currentPage.value === 'thanks') {
      return findNavItem('download') ?? navMenuItems.value[0];
    }
    return findNavItem(currentPage.value) ?? undefined;
  },
  set: item => {
    if (item?.Tag) navigate(item.Tag);
  }
});

const navigate = tag => {
  if (tag === 'telemetry') {
    window.open('https://stats.tubawinui3.cn/', '_blank', 'noopener,noreferrer');
    return;
  }
  if (!tag || tag === currentPage.value || !pageTags.has(tag)) return;
  if (tag === 'docs') {
    router.push('/guide/getting-started');
    return;
  }
  router.push({ name: tag });
};
provide('navigate', navigate);

const onNavigationItemInvoked = args => {
  const item = args?.InvokedItemContainer;
  if (!item || item.SelectsOnInvoked === false) return;
  if (item.Tag === 'github') {
    window.open(t('app.repository'), '_blank', 'noopener,noreferrer');
    return;
  }
  if (item.Tag) navigate(item.Tag);
};

const onTopBarToggle = () => {
  isPaneOpen.value = !isPaneOpen.value;
};

/* 顶栏内联搜索 + Ctrl+K 全局搜索弹窗 */
const searchQuery = ref('');
const searchFocused = ref(false);
const searchPanelOpen = ref(false);
const searchActiveIndex = ref(-1);
const searchModalOpen = ref(false);
const indexReadyTick = ref(0);
const searchContainerRef = ref(null);
const searchDropdownRef = ref(null);
const searchDropdownStyle = ref({ left: '0px', top: '56px', width: '380px' });

function updateSearchDropdownPosition() {
  const el = searchContainerRef.value;
  if (!el) return;
  const rect = el.getBoundingClientRect();
  const width = Math.min(400, Math.max(360, rect.width + 40), window.innerWidth - 24);
  let left = rect.right - width;
  left = Math.max(12, Math.min(left, window.innerWidth - width - 12));
  searchDropdownStyle.value = { left: `${Math.round(left)}px`, top: `${Math.round(rect.bottom + 6)}px`, width: `${Math.round(width)}px` };
}

watch(searchPanelOpen, open => {
  if (open) nextTick(updateSearchDropdownPosition);
});
const searchInputRef = ref(null);

const inlineResults = computed(() => {
  void indexReadyTick.value;
  return searchSite(searchQuery.value, 12);
});

function ensureSearchIndex() {
  preloadSearchIndex().then(() => { indexReadyTick.value += 1; });
}

function onSearchFocus() {
  searchFocused.value = true;
  searchPanelOpen.value = true;
  searchActiveIndex.value = -1;
  ensureSearchIndex();
}

function onSearchInput() {
  searchPanelOpen.value = true;
  searchActiveIndex.value = -1;
  ensureSearchIndex();
}

function clearInlineSearch() {
  searchQuery.value = '';
  searchActiveIndex.value = -1;
  searchInputRef.value?.focus();
}

function onSearchKeydown(e) {
  if (e.key === 'ArrowDown') {
    e.preventDefault();
    searchPanelOpen.value = true;
    if (inlineResults.value.length) {
      searchActiveIndex.value = (searchActiveIndex.value + 1) % inlineResults.value.length;
    }
  } else if (e.key === 'ArrowUp') {
    e.preventDefault();
    if (inlineResults.value.length) {
      searchActiveIndex.value = searchActiveIndex.value <= 0
        ? inlineResults.value.length - 1
        : searchActiveIndex.value - 1;
    }
  } else if (e.key === 'Enter') {
    e.preventDefault();
    const target = inlineResults.value[searchActiveIndex.value] || inlineResults.value[0];
    if (target) goSearchItem(target);
  } else if (e.key === 'Escape') {
    e.preventDefault();
    if (searchPanelOpen.value) {
      searchPanelOpen.value = false;
    } else {
      clearInlineSearch();
      searchInputRef.value?.blur();
    }
  }
}

function goSearchItem(item) {
  if (!item) return;
  searchPanelOpen.value = false;
  searchQuery.value = '';
  searchActiveIndex.value = -1;
  searchInputRef.value?.blur();
  router.push(item.path);
}

function openSearchModal() {
  searchPanelOpen.value = false;
  searchModalOpen.value = true;
}

function onDocumentPointerDown(e) {
  const inInput = searchContainerRef.value && searchContainerRef.value.contains(e.target);
  const inDrop = searchDropdownRef.value && searchDropdownRef.value.contains(e.target);
  if (!inInput && !inDrop) searchPanelOpen.value = false;
}

function onGlobalKeydown(e) {
  if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
    e.preventDefault();
    openSearchModal();
  }
}

onMounted(() => {
  updateSeo(route);
  void ensureSiteStats();
  document.addEventListener('pointerdown', onDocumentPointerDown);
  window.addEventListener('keydown', onGlobalKeydown);
  window.addEventListener('resize', updateSearchDropdownPosition);
});

onBeforeUnmount(() => {
  document.removeEventListener('pointerdown', onDocumentPointerDown);
  window.removeEventListener('keydown', onGlobalKeydown);
  window.removeEventListener('resize', updateSearchDropdownPosition);
});

function readStoredSetting(key, fallback, allowedValues) {
  try {
    const value = localStorage.getItem(key);
    return allowedValues.includes(value) ? value : fallback;
  } catch {
    return fallback;
  }
}

const persistSetting = (key, source) => {
  watch(source, (value) => {
    try { localStorage.setItem(key, value); } catch { /* ignore */ }
  }, { immediate: true });
};

function applyTheme(mode) {
  const html = document.documentElement;
  html.classList.remove('theme-light', 'theme-dark');
  if (mode === 'light') html.classList.add('theme-light');
  else if (mode === 'dark') html.classList.add('theme-dark');
}

watch(themeSetting, (val) => applyTheme(val), { immediate: true });
persistSetting('winui-theme-setting', themeSetting);
persistSetting('winui-pane-open', isPaneOpen);

const updateThemeColor = () => {
  const mode = themeSetting.value;
  const isDark = mode === 'dark' || (
    mode === 'system' && window.matchMedia('(prefers-color-scheme: dark)').matches
  );
  const color = isDark ? '#202020' : '#f3f3f3';
  setMeta('meta', 'theme-color', color);
};
const systemThemeQuery = window.matchMedia('(prefers-color-scheme: dark)');
const onSystemThemeChange = () => {
  if (themeSetting.value === 'system') updateThemeColor();
};
watch(themeSetting, () => updateThemeColor(), { immediate: true });
systemThemeQuery.addEventListener('change', onSystemThemeChange);
onBeforeUnmount(() => systemThemeQuery.removeEventListener('change', onSystemThemeChange));
</script>

<style>
  /* 全局样式（theme.css / animations.css / reveal.css / site.css）统一在 main.ts 引入一次，避免重复打包与字体覆盖 */
  body .icon,
  body .icon-btn,
  body .ptr-icon-wrapper,
  body .symbol-icon,
  body .win-symbol-icon,
  body .win-asb-icon,
  body .picker-icon,
  body .checkbox-glyph,
  body .win-combo-chevron,
  body .win-cbf-icon,
  body .win-cbf-overflow-icon,
  body .win-expander-header-icon,
  body .win-expander-arrow,
  body .infobadge-icon,
  body .close-icon,
  body .win-menu-flyout-icon,
  body .win-menu-flyout-check,
  body .win-menu-flyout-check-placeholder,
  body .win-menu-flyout-chevron,
  body .win-number-spin-button span,
  body .win-number-compact-indicator span,
  body .win-number-popup-button span,
  body .win-password-reveal span,
  body .win-rating-glyph,
  body .scrollbar-button,
  body .win-settings-card-icon,
  body .win-settings-card-action-icon,
  body .win-teaching-tip-icon,
  body .win-teaching-tip-close,
  body .win-textbox-delete-glyph,
  body .font-icon,
  body .icon-glyph,
  body .icon-preview-glyph,
  body .group-icon,
  body .tree-icon {
    font-family: 'WinUIOnWebIcons';
  }

  /* 顶栏固定为展开高度（48px），避免组件进入紧凑模式产生留白 */
  .site-titlebar.win-titlebar.is-compact-height {
    height: 48px !important;
  }

  .site-titlebar {
    z-index: 10030 !important;
    backdrop-filter: saturate(150%) blur(16px);
    -webkit-backdrop-filter: saturate(150%) blur(16px);
  }

  .site-titlebar .win-titlebar-content {
    display: flex;
    justify-content: flex-end;
    align-items: center;
    padding-right: 6px;
    min-width: 0;
  }

  /* 顶栏内联搜索 */
  .site-search-inline {
    position: relative;
    width: 100%;
    max-width: 300px;
    margin-left: auto;
    margin-right: 8px;
  }

  .site-search-field {
    display: flex;
    align-items: center;
    height: 30px;
    padding: 0 8px 0 10px;
    border-radius: 6px;
    background: var(--ctrl-fill-default, rgba(255, 255, 255, 0.7));
    border: 1px solid var(--ctrl-stroke-default, rgba(128, 128, 128, 0.22));
    transition: border-color 0.15s ease, background-color 0.15s ease;
  }

  .site-search-field.is-focused {
    border-color: var(--accent-base);
  }

  .site-search-glyph {
    font-size: 13px;
    color: var(--text-secondary);
    margin-right: 7px;
  }

  .site-search-native-input {
    flex: 1;
    min-width: 0;
    border: none;
    outline: none !important;
    background: transparent;
    color: var(--text-primary);
    font-family: inherit;
    font-size: 12.5px;
    height: 100%;
  }

  .site-search-native-input:focus-visible {
    outline: none !important;
  }

  .site-search-kbd {
    font-family: inherit;
    font-size: 10px;
    color: var(--text-tertiary);
    padding: 1px 5px;
    border-radius: 4px;
    border: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.2));
    white-space: nowrap;
    cursor: pointer;
  }

  .site-search-clear {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: 20px;
    height: 20px;
    padding: 0;
    border: none;
    border-radius: 4px;
    background: transparent;
    color: var(--text-secondary);
    cursor: pointer;
  }

  .site-search-clear:hover {
    background: var(--subtle-secondary);
  }

  .site-search-clear .site-icon {
    font-size: 10px;
  }

  .site-search-dropdown {
    position: fixed;
    max-height: min(460px, 70vh);
    overflow-y: auto;
    padding: 4px 6px 8px;
    border-radius: 10px;
    background: var(--flyout-bg, var(--mica-bg, var(--card-bg, #fff)));
    border: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.18));
    box-shadow: 0 16px 40px rgba(0, 0, 0, 0.2), 0 2px 6px rgba(0, 0, 0, 0.08);
    z-index: 10080;
  }

  /* 顶栏右侧操作按钮 */
  .site-topbar-btn {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    height: 32px;
    min-width: 32px;
    padding: 0 7px;
    margin: 0 2px;
    border: 0;
    border-radius: 5px;
    background: transparent;
    color: var(--text-secondary);
    cursor: pointer;
    -webkit-app-region: no-drag;
    transition: background-color 0.14s ease, color 0.14s ease;
  }

  .site-topbar-btn:hover {
    background: var(--subtle-secondary);
    color: var(--text-primary);
  }

  .site-search-trigger-btn {
    display: none;
  }

  .site-lang-toggle {
    gap: 5px;
    padding: 0 9px;
  }

  .site-lang-globe {
    font-size: 14px;
  }

  .site-lang-label {
    font-size: 12px;
    font-weight: 600;
    letter-spacing: 0.02em;
  }

  .site-theme-glyph {
    font-size: 15px !important;
  }

  @media (max-width: 980px) {
    .site-search-inline {
      display: none;
    }
    .site-search-trigger-btn {
      display: inline-flex;
    }
  }

  @media (max-width: 640px) {
    .site-lang-globe {
      display: none;
    }
    .site-topbar-btn {
      padding: 0 6px;
    }
  }

  /* 窄屏时隐藏副标题，保留主标题 */
  .site-titlebar.is-narrow .win-titlebar-subtitle,
  .site-titlebar.is-compact .win-titlebar-subtitle {
    display: none !important;
  }

  @media (max-width: 900px) {
    .win-nav-top-footer-menu .win-nav-item .label {
      display: none !important;
    }
    .win-nav-top-footer-menu .win-nav-item {
      padding-left: 8px;
      padding-right: 8px;
    }
  }

  .site-app-content {
    width: 100%;
    height: 100%;
    min-width: 0;
    min-height: 0;
    display: flex;
    flex-direction: column;
    box-sizing: border-box;
    padding-top: max(env(titlebar-area-height, 0px), 48px);
  }

  .win-nav-content-inner {
    display: flex;
    flex-direction: column;
    min-height: 0;
  }

  .win-nav-shell.is-left.docs-subnav > .win-nav-content {
    border-radius: 0 !important;
    border-top: 0 !important;
    border-left: 0 !important;
  }

  .site-nav-host {
    flex: 1 1 auto;
    min-width: 0;
    min-height: 0;
    display: flex;
  }

  .site-nav-host > .win-nav-shell {
    width: 100%;
    height: 100%;
  }

  .site-page-view {
    position: absolute;
    inset: 0;
    display: flex;
    flex-direction: column;
    width: 100%;
    height: 100%;
    min-width: 0;
    min-height: 0;
    overflow: hidden;
    user-select: text;
    -webkit-user-select: text;
  }

  .site-page-view * {
    user-select: text;
    -webkit-user-select: text;
  }

  .site-page-view button,
  .site-page-view .win-btn,
  .site-page-view .win-nav-item,
  .site-page-view .docs-file-list a,
  .site-page-view .docs-cat-btn {
    user-select: none;
    -webkit-user-select: none;
  }

  .site-page-view.active {
    display: flex;
    flex-direction: column;
    height: 100%;
    min-height: 0;
  }

  .site-page-view.active > .site-page-scroll,
  .site-page-view.active > .site-home-scroll {
    flex: 1 1 auto;
    min-height: 0;
  }

  /* 站点通用排版与统一网格容器 */
  .site-page-scroll {
    height: 100%;
  }

  .site-page-inner {
    max-width: var(--site-container, 1120px);
    margin: 0 auto;
    padding: 28px var(--site-gutter, 32px) 48px;
    box-sizing: border-box;
  }

  .site-page-header h1 {
    margin: 0 0 6px 0;
    font-size: 28px;
    font-weight: 600;
    line-height: 36px;
    color: var(--text-primary);
  }

  .site-page-header p {
    margin: 0;
    font-size: 14px;
    line-height: 20px;
    color: var(--text-secondary);
  }

  .site-page-header {
    margin-bottom: 24px;
  }

  .site-card {
    box-sizing: border-box;
    background: var(--card-bg);
    border: 1px solid var(--card-stroke);
    border-radius: var(--ControlCornerRadius, 8px);
    box-shadow: 0 1px 2px rgba(0, 0, 0, 0.03), 0 4px 16px rgba(0, 0, 0, 0.04);
  }

  .site-section-title {
    margin: 0 0 8px 0;
    font-size: 24px;
    font-weight: 600;
    line-height: 32px;
    color: var(--text-primary);
  }

  .site-section-subtitle {
    margin: 0 0 24px 0;
    font-size: 14px;
    line-height: 20px;
    color: var(--text-secondary);
  }

  .site-check-list {
    margin: 0;
    padding: 0;
    list-style: none;
  }

  .site-check-list li {
    display: flex;
    align-items: flex-start;
    gap: 10px;
    margin: 6px 0;
    font-size: 14px;
    line-height: 20px;
    color: var(--text-primary);
  }

  .site-check-list .site-check-glyph {
    flex: 0 0 auto;
    width: 16px;
    height: 20px;
    font-size: 12px;
    line-height: 20px;
    font-family: 'WinUIOnWebIcons';
    color: var(--SystemFillColorSuccessBrush, #0F7B0F);
  }

  @media (max-width: 640px) {
    .site-page-inner {
      padding: 20px 16px 32px;
    }
    .site-page-header h1 {
      font-size: 24px;
    }
  }
</style>
