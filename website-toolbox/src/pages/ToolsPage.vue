<template>
  <div class="page-scroll gallery-browse">
    <div class="gallery-page">
      <header class="gallery-page-head">
        <p class="gallery-eyebrow">{{ categoryId ? '工具分类' : '工具目录' }}</p>
        <h1>{{ pageTitle }}</h1>
        <p>{{ pageSubtitle }}</p>
      </header>

      <div v-if="query" class="search-banner">
        <span class="icon" aria-hidden="true">&#xE721;</span>
        <span>搜索“{{ query }}”，找到 {{ filteredTools.length }} 个结果</span>
        <button type="button" class="search-clear" @click="clearSearch">清除搜索</button>
      </div>

      <div class="gallery-toolbar">
        <div class="tag-bar" role="tablist" aria-label="标签筛选">
          <button type="button" class="tag-chip" :class="{ 'is-active': !tagFilter }" @click="tagFilter = null">
            全部
            <span class="tag-count">{{ baseTools.length }}</span>
          </button>
          <button
            v-for="tag in tags"
            :key="tag.name"
            type="button"
            class="tag-chip"
            :class="{ 'is-active': tagFilter === tag.name }"
            @click="tagFilter = tagFilter === tag.name ? null : tag.name">
            {{ tag.name }}
            <span class="tag-count">{{ tag.count }}</span>
          </button>
        </div>
      </div>

      <div v-if="filteredTools.length" class="gallery-grid">
        <GalleryToolCard
          v-for="tool in filteredTools"
          :key="tool.id"
          :tool="tool"
          @favorite="onFavorite" />
      </div>
      <div v-else class="empty-state">
        <span class="empty-glyph icon" aria-hidden="true">&#xE721;</span>
        <p>没有找到符合条件的工具</p>
        <p class="empty-sub">换一个标签，或清除搜索条件再试试。</p>
        <WinButton @Click="resetFilters">清除筛选</WinButton>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import WinButton from '../components/WinButton.vue';
import GalleryToolCard from '../components/toolbox/GalleryToolCard.vue';
import {
  categoryOf,
  externalTools,
  searchTools,
  titleForCategory
} from '../services/data';
import { toggleFavorite } from '../services/favorites';
import { showToast } from '../services/toast';

const route = useRoute();
const router = useRouter();

const categoryId = computed(() => (typeof route.params.category === 'string' ? route.params.category : ''));
const category = computed(() => (categoryId.value ? categoryOf(categoryId.value) : undefined));
const query = computed(() => (typeof route.query.q === 'string' ? route.query.q.trim() : ''));

const tagFilter = ref<string | null>(null);

const pageTitle = computed(() => (categoryId.value ? titleForCategory(categoryId.value) : '全部工具'));
const pageSubtitle = computed(() => {
  const count = baseTools.value.length;
  if (categoryId.value) {
    const desc = category.value?.description ?? '该分类下的工具';
    return `${desc}。共 ${count} 款，全部提供官方网站入口。`;
  }
  return `共 ${count} 款有官方网站的硬件工具。点击任意卡片，直接打开对应官网。`;
});

const baseTools = computed(() => {
  if (categoryId.value) {
    return externalTools.filter((tool) => tool.categories.includes(categoryId.value));
  }
  return externalTools;
});

const tags = computed(() => {
  const counts = new Map<string, number>();
  for (const tool of baseTools.value) {
    for (const tag of tool.tags ?? []) counts.set(tag, (counts.get(tag) ?? 0) + 1);
  }
  return [...counts.entries()]
    .sort((a, b) => b[1] - a[1] || a[0].localeCompare(b[0], 'zh-CN'))
    .slice(0, 12)
    .map(([name, count]) => ({ name, count }));
});

const filteredTools = computed(() => {
  let tools = baseTools.value;
  if (query.value) {
    const ids = new Set(searchTools(query.value).map((tool) => tool.id));
    tools = tools.filter((tool) => ids.has(tool.id));
  }
  if (tagFilter.value) {
    tools = tools.filter((tool) => (tool.tags ?? []).includes(tagFilter.value as string));
  }
  return tools;
});

watch(
  () => route.fullPath,
  () => {
    tagFilter.value = null;
  }
);

function onFavorite(id: string) {
  const added = toggleFavorite(id);
  showToast(added ? '已加入收藏' : '已取消收藏');
}

function resetFilters() {
  tagFilter.value = null;
  if (query.value) router.replace({ path: route.path });
}

function clearSearch() {
  router.replace({ path: route.path });
}
</script>
