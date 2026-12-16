<template>
  <WinToolTipService />
  <div class="tuba-app">
    <WinTitleBar
      class="tuba-titlebar"
      Title="图吧工具箱"
      :IconSource="appIcon"
      :IsPaneToggleButtonVisible="true"
      TitleBarContentHorizontalAlignment="Stretch"
      @PaneToggleRequested="togglePane">
      <WinAutoSuggestBox
        v-model:Text="searchQuery"
        v-model:IsSuggestionListOpen="searchOpen"
        :ItemsSource="suggestions"
        TextMemberPath="title"
        PlaceholderText="搜索工具、分类或官网"
        QueryIcon="Find"
        :OpenOnFocus="false"
        class="tuba-search"
        @QuerySubmitted="onQuerySubmitted" />
      <template #RightHeader>
        <div class="titlebar-actions">
          <button class="titlebar-icon-btn" type="button" :title="themeLabel" :aria-label="themeLabel" @click="cycleTheme">
            <span class="icon" aria-hidden="true">{{ themeGlyph }}</span>
          </button>
        </div>
      </template>
    </WinTitleBar>

    <div class="tuba-body">
      <WinNavigationView
        class="tuba-nav"
        :SelectedItem="selectedItem"
        :MenuItems="menuItems"
        :FooterMenuItems="footerItems"
        PaneDisplayMode="Left"
        :IsPaneOpen="paneOpen"
        :OpenPaneLength="320"
        :CompactPaneLength="48"
        :IsPaneToggleButtonVisible="false"
        IsBackButtonVisible="Collapsed"
        :IsSettingsVisible="true"
        :AlwaysShowHeader="false"
        :style="{ '--nav-current-accent': activeAccent }"
        @update:IsPaneOpen="paneOpen = $event"
        @ItemInvoked="onNavigationInvoked"
        @SelectionChanged="onSelectionChanged">
        <router-view v-slot="{ Component }">
          <Transition name="tuba-page" mode="out-in">
            <component :is="Component" :key="route.path" />
          </Transition>
        </router-view>
      </WinNavigationView>
    </div>

    <Transition name="tuba-toast">
      <div v-if="toastMessage" class="tuba-toast" role="status">{{ toastMessage }}</div>
    </Transition>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import WinTitleBar from './components/WinTitleBar.vue';
import WinNavigationView from './components/WinNavigationView.vue';
import WinAutoSuggestBox from './components/WinAutoSuggestBox.vue';
import WinToolTipService from './components/WinToolTipService.vue';
import appIcon from './assets/site/app-logo.png';
import {
  DOWNLOAD_URL,
  GITHUB_URL,
  externalCategories,
  externalTools,
  getTool,
  searchTools,
  toolboxData,
  websiteCategories
} from './services/data';
import { cycleTheme, isDarkTheme, themeSetting } from './services/theme';
import { toastMessage } from './services/toast';
import { copyQqGroup } from './services/community';

const route = useRoute();
const router = useRouter();

const paneOpen = ref(window.innerWidth > 1008);
const searchQuery = ref('');
const searchOpen = ref(false);

const themeGlyph = computed(() => (themeSetting.value === 'system' ? '◐' : themeSetting.value === 'light' ? '☀' : '☾'));
const themeLabel = computed(
  () => `主题：${themeSetting.value === 'system' ? '跟随系统' : themeSetting.value === 'light' ? '浅色' : '深色'}（${isDarkTheme.value ? '深色' : '浅色'}）`
);

const CATEGORY_VISUALS: Record<string, { accent: string; icon: string }> = {
  '处理器工具': { accent: '#2F80ED', icon: '/assets/nav/cpu.svg' },
  '烤鸡工具': { accent: '#E76D43', icon: '/assets/nav/stress-test.svg' },
  '内存工具': { accent: '#27AD83', icon: '/assets/nav/memory.svg' },
  '外设工具': { accent: '#7766C9', icon: '/assets/nav/peripherals.svg' },
  '显卡工具': { accent: '#47BEA4', icon: '/assets/nav/gpu.svg' },
  '显示器工具': { accent: '#257CD5', icon: '/assets/nav/display.svg' },
  '硬盘工具': { accent: '#257CD5', icon: '/assets/nav/disk.svg' },
  '综合检测': { accent: '#27AD83', icon: '/assets/nav/diagnostics.svg' },
  '其他工具': { accent: '#7766C9', icon: '/assets/nav/other.svg' }
};

const DEFAULT_ACCENT = '#0078D4';

const menuItems = computed(() => [
  { label: '首页', value: 'home', icon: '\uE80F', colorIcon: '/assets/nav/home.svg' },
  { label: '全部工具', value: 'tools', icon: '\uE71D', colorIcon: '/assets/nav/toolbox.svg' },
  ...externalCategories.map((category) => ({
    label: category.name,
    value: `category:${category.id}`,
    icon: category.glyph,
    colorIcon: CATEGORY_VISUALS[category.id]?.icon ?? '',
    accent: CATEGORY_VISUALS[category.id]?.accent ?? DEFAULT_ACCENT
  })),
  { label: '官网导航', value: 'websites', icon: '\uE774', colorIcon: '/assets/nav/network.svg' },
  { label: '关于', value: 'about', icon: '\uE946' }
]);

const activeAccent = computed(() => {
  if (route.name !== 'category') return DEFAULT_ACCENT;
  return CATEGORY_VISUALS[String(route.params.category)]?.accent ?? DEFAULT_ACCENT;
});

const footerItems = computed(() => [
  { label: 'QQ 交流群', value: 'qq', icon: '\uE902', colorIcon: '/assets/community/qq.svg' },
  { label: 'GitHub 开源', value: 'github', icon: '\uE943' },
  { label: '下载桌面版', value: 'download', icon: '\uE896' }
]);

const selectedItem = computed(() => {
  if (route.name === 'category') return `category:${route.params.category}`;
  if (route.name === 'tools') return 'tools';
  if (route.name === 'websites') return 'websites';
  if (route.name === 'settings') return 'settings';
  if (route.name === 'about') return 'about';
  return 'home';
});

const selectedValues = computed(() => {
  const set = new Set<string>();
  set.add('home');
  set.add('tools');
  set.add('websites');
  set.add('about');
  set.add('settings');
  externalCategories.forEach((category) => set.add(`category:${category.id}`));
  return set;
});

function togglePane() {
  paneOpen.value = !paneOpen.value;
}

function openExternal(url: string) {
  window.open(url, '_blank', 'noopener,noreferrer');
}

function handleValue(value: string) {
  if (!value) return;
  if (value === 'qq') return void copyQqGroup();
  if (value === 'github') return openExternal(GITHUB_URL);
  if (value === 'download') return openExternal(DOWNLOAD_URL);
  if (value === 'settings') return router.push('/settings');
  if (value.startsWith('category:')) return router.push(`/category/${encodeURIComponent(value.slice(9))}`);
  if (value === 'tools') return router.push('/tools');
  if (value === 'websites') return router.push('/websites');
  if (value === 'about') return router.push('/about');
  if (value === 'home') return router.push('/');
}

function onNavigationInvoked(args: any) {
  const item = args?.InvokedItemContainer ?? args;
  if (args?.IsSettingsInvoked) return router.push('/settings');
  handleValue(item?.value ?? item?.Value ?? '');
}

function onSelectionChanged(args: any) {
  const value = args?.SelectedItemContainer?.value ?? args?.SelectedItem?.value ?? args?.SelectedItem;
  if (typeof value === 'string' && selectedValues.value.has(value)) handleValue(value);
}

const suggestions = computed(() => {
  const query = searchQuery.value.trim();
  if (!query) return [];
  const result: any[] = [];
  const toolTitles = new Set(externalTools.map((tool) => tool.name.toLowerCase()));
  const toolHrefs = new Set(externalTools.map((tool) => tool.homepage));
  for (const tool of searchTools(query).slice(0, 7)) {
    result.push({
      title: tool.name,
      subtitle: tool.category,
      value: tool.id,
      glyph: '\uE8B7'
    });
  }
  for (const category of toolboxData.categories.filter((c) => c.name.includes(query)).slice(0, 3)) {
    result.push({ title: category.name, subtitle: '工具分类', value: `category:${category.id}`, glyph: category.glyph });
  }
  for (const group of websiteCategories) {
    for (const site of group.sites.filter((s) => s.name.toLowerCase().includes(query.toLowerCase())).slice(0, 3)) {
      if (toolTitles.has(site.name.toLowerCase()) || toolHrefs.has(site.url)) continue;
      result.push({ title: site.name, subtitle: `官网 · ${group.name}`, value: `url:${site.url}`, glyph: '\uE774' });
    }
  }
  return result;
});

watch(suggestions, (items) => {
  searchOpen.value = Boolean(searchQuery.value.trim() && items.length);
});

function onQuerySubmitted(args: any) {
  const chosen = args?.ChosenSuggestion;
  if (chosen?.value) {
    const value = chosen.value as string;
    if (value.startsWith('tool:')) {
      const tool = getTool(value);
      if (tool?.homepage) return openExternal(tool.homepage);
      return;
    }
    if (value.startsWith('category:')) return router.push(`/category/${encodeURIComponent(value.slice(9))}`);
    if (value.startsWith('url:')) return openExternal(value.slice(4));
  }
  const query = (args?.QueryText ?? searchQuery.value ?? '').trim();
  if (query) router.push({ path: '/tools', query: { q: query } });
}

watch(
  () => route.fullPath,
  () => {
    searchOpen.value = false;
  }
);
</script>
