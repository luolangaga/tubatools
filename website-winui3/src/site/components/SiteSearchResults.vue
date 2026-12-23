<script setup lang="ts">
import { computed } from 'vue';
import type { SearchItem } from '../search';
import { useSiteI18n } from '../i18n';

const props = withDefaults(defineProps<{
  items: SearchItem[];
  activeIndex?: number;
  query?: string;
  idPrefix?: string;
}>(), {
  activeIndex: -1,
  query: '',
  idPrefix: 'ssr'
});

const emit = defineEmits<{
  select: [item: SearchItem];
  hover: [index: number];
}>();

const { t } = useSiteI18n();

const grouped = computed(() => {
  const pageItems: Array<{ item: SearchItem; idx: number }> = [];
  const docItems: Array<{ item: SearchItem; idx: number }> = [];
  props.items.forEach((item, idx) => {
    if (item.group === 'page') pageItems.push({ item, idx });
    else docItems.push({ item, idx });
  });
  const groups: Array<{ label: string; rows: Array<{ item: SearchItem; idx: number }> }> = [];
  if (pageItems.length) groups.push({ label: t('search.group-page'), rows: pageItems });
  if (docItems.length) groups.push({ label: t('search.group-doc'), rows: docItems });
  return groups;
});

function escapeHtml(s: string) {
  return s.replace(/[&<>"']/g, ch => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch] || ch));
}

function highlight(text: string): string {
  const q = props.query.trim();
  const safe = escapeHtml(text);
  if (!q) return safe;
  const safeQ = escapeHtml(q).replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  try {
    return safe.replace(new RegExp(`(${safeQ})`, 'gi'), '<mark>$1</mark>');
  } catch {
    return safe;
  }
}
</script>

<template>
  <div class="site-search-results" role="listbox" :aria-label="t('search.placeholder')">
    <div v-if="!items.length" class="ssr-empty">
      <span class="site-icon ssr-empty-icon" aria-hidden="true">&#xE721;</span>
      <span>{{ t('search.empty', { query: query.trim() }) }}</span>
    </div>

    <template v-for="group in grouped" :key="group.label">
      <div class="ssr-group-label">{{ group.label }}</div>
      <button
        v-for="row in group.rows"
        :id="`${idPrefix}-${row.idx}`"
        :key="row.item.id"
        type="button"
        role="option"
        class="ssr-item"
        :class="{ 'is-active': row.idx === activeIndex }"
        :aria-selected="row.idx === activeIndex"
        @mouseenter="emit('hover', row.idx)"
        @click="emit('select', row.item)"
      >
        <span class="ssr-glyph site-icon" aria-hidden="true">{{ row.item.glyph }}</span>
        <span class="ssr-text">
          <span class="ssr-title" v-html="highlight(row.item.title)"></span>
          <span v-if="row.item.snippet || row.item.subtitle" class="ssr-sub">
            <span v-if="row.item.snippet" v-html="highlight(row.item.snippet)"></span>
            <span v-else v-html="highlight(row.item.subtitle)"></span>
          </span>
        </span>
        <span v-if="row.idx === activeIndex" class="ssr-enter site-icon" aria-hidden="true">&#xE756;</span>
      </button>
    </template>
  </div>
</template>

<style scoped>
.site-search-results {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.ssr-group-label {
  padding: 10px 12px 4px;
  font-size: 11px;
  font-weight: 600;
  letter-spacing: 0.04em;
  color: var(--text-secondary);
  text-transform: uppercase;
}

.ssr-item {
  display: flex;
  align-items: center;
  gap: 12px;
  width: 100%;
  padding: 8px 12px;
  border: 1px solid transparent;
  border-radius: 6px;
  background: transparent;
  color: var(--text-primary);
  font-family: inherit;
  text-align: left;
  cursor: pointer;
  transition: background-color 0.12s ease, border-color 0.12s ease;
}

.ssr-item:hover,
.ssr-item.is-active {
  background: var(--subtle-secondary, rgba(127, 127, 127, 0.08));
  border-color: var(--card-stroke, rgba(128, 128, 128, 0.12));
}

.ssr-item.is-active {
  border-left: 2px solid var(--site-accent, #0067c0);
}

.ssr-glyph {
  font-size: 16px;
  color: var(--site-accent, #0067c0);
  flex-shrink: 0;
  width: 20px;
  text-align: center;
}

.ssr-text {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
  flex: 1;
}

.ssr-title {
  font-size: 13.5px;
  font-weight: 500;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.ssr-sub {
  font-size: 12px;
  color: var(--text-secondary);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.ssr-title :deep(mark),
.ssr-sub :deep(mark) {
  background: var(--site-accent-soft, rgba(0, 103, 192, 0.14));
  color: var(--site-accent, #0067c0);
  border-radius: 2px;
  padding: 0 1px;
}

.ssr-enter {
  font-size: 12px;
  color: var(--text-tertiary);
  opacity: 0.7;
}

.ssr-empty {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  padding: 24px 12px;
  font-size: 13px;
  color: var(--text-secondary);
}

.ssr-empty-icon {
  font-size: 14px;
}
</style>
