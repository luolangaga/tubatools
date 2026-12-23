<script setup lang="ts">
import { ref, computed, watch, onBeforeUnmount, nextTick } from 'vue';
import { useRouter } from 'vue-router';
import SiteSearchResults from './SiteSearchResults.vue';
import { searchSite, preloadSearchIndex, type SearchItem } from '../search';
import { useSiteI18n } from '../i18n';

const props = defineProps<{ open: boolean }>();
const emit = defineEmits<{ close: [] }>();

const router = useRouter();
const { t } = useSiteI18n();
const query = ref('');
const activeIndex = ref(-1);
const indexReady = ref(false);
const inputRef = ref<HTMLInputElement | null>(null);

const results = computed(() => {
  void indexReady.value;
  return searchSite(query.value, 18);
});

function close() {
  emit('close');
}

function go(item: SearchItem) {
  router.push(item.path);
  close();
}

function onInputKeydown(e: KeyboardEvent) {
  if (e.key === 'ArrowDown') {
    e.preventDefault();
    if (results.value.length) activeIndex.value = (activeIndex.value + 1) % results.value.length;
  } else if (e.key === 'ArrowUp') {
    e.preventDefault();
    if (results.value.length) {
      activeIndex.value = activeIndex.value <= 0 ? results.value.length - 1 : activeIndex.value - 1;
    }
  } else if (e.key === 'Enter') {
    e.preventDefault();
    const target = results.value[activeIndex.value] || results.value[0];
    if (target) go(target);
  } else if (e.key === 'Escape') {
    e.preventDefault();
    close();
  }
}

watch(() => props.open, async (open) => {
  if (open) {
    document.body.style.overflow = 'hidden';
    await nextTick();
    inputRef.value?.focus();
    inputRef.value?.select();
    preloadSearchIndex().then(() => { indexReady.value = true; });
  } else {
    document.body.style.overflow = '';
  }
}, { immediate: true });

onBeforeUnmount(() => {
  document.body.style.overflow = '';
});
</script>

<template>
  <Teleport to="body">
    <Transition name="search-modal-fade">
      <div v-if="open" class="search-modal-backdrop" @click.self="close" @keydown.esc="close">
        <div class="search-modal-card" role="dialog" aria-modal="true" :aria-label="t('search.placeholder')">
          <div class="search-modal-input-row">
            <span class="site-icon search-modal-icon" aria-hidden="true">&#xE721;</span>
            <input
              ref="inputRef"
              v-model="query"
              type="text"
              class="search-modal-input"
              :placeholder="t('search.placeholder')"
              role="combobox"
              aria-expanded="true"
              aria-controls="site-search-modal-list"
              :aria-activedescendant="activeIndex >= 0 ? `ssm-${activeIndex}` : undefined"
              autocomplete="off"
              @keydown="onInputKeydown"
            />
            <button type="button" class="search-modal-esc" aria-label="Close" @click="close">ESC</button>
          </div>

          <div id="site-search-modal-list" class="search-modal-body">
            <div v-if="!query.trim()" class="search-modal-hint">{{ t('search.suggest-hint') }}</div>
            <SiteSearchResults
              :items="results"
              :active-index="activeIndex"
              :query="query"
              id-prefix="ssm"
              @select="go"
              @hover="idx => (activeIndex = idx)"
            />
          </div>

          <div class="search-modal-footer">
            <span><kbd>↑</kbd><kbd>↓</kbd> {{ t('search.key-nav') }}</span>
            <span><kbd>Enter</kbd> {{ t('search.key-open') }}</span>
            <span><kbd>Esc</kbd> {{ t('search.key-close') }}</span>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>

<style scoped>
.search-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 10050;
  display: flex;
  align-items: flex-start;
  justify-content: center;
  padding: 14vh 16px 24px;
  background: rgba(0, 0, 0, 0.36);
  backdrop-filter: blur(6px);
  -webkit-backdrop-filter: blur(6px);
}

.search-modal-card {
  width: 100%;
  max-width: 580px;
  max-height: 72vh;
  display: flex;
  flex-direction: column;
  border-radius: 12px;
  overflow: hidden;
  background: var(--mica-bg, var(--bg-alt, #f3f3f3));
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.18));
  box-shadow: 0 24px 64px rgba(0, 0, 0, 0.28), 0 2px 8px rgba(0, 0, 0, 0.12);
}

.search-modal-input-row {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px 16px;
  border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.16));
}

.search-modal-icon {
  font-size: 16px;
  color: var(--accent-base);
}

.search-modal-input {
  flex: 1;
  min-width: 0;
  border: none;
  outline: none;
  background: transparent;
  font-size: 15px;
  font-family: inherit;
  color: var(--text-primary);
}

.search-modal-esc {
  font-family: Consolas, monospace;
  font-size: 11px;
  padding: 3px 6px;
  border-radius: 4px;
  border: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.22));
  background: transparent;
  color: var(--text-secondary);
  cursor: pointer;
}

.search-modal-body {
  flex: 1;
  overflow-y: auto;
  padding: 6px 10px 10px;
}

.search-modal-hint {
  padding: 8px 12px 2px;
  font-size: 12px;
  color: var(--text-tertiary);
}

.search-modal-footer {
  display: flex;
  gap: 18px;
  padding: 9px 16px;
  border-top: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
  font-size: 11.5px;
  color: var(--text-secondary);
}

.search-modal-footer kbd {
  display: inline-block;
  margin-right: 3px;
  padding: 1px 5px;
  border-radius: 4px;
  border: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.25));
  font-family: inherit;
  font-size: 10.5px;
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.06));
}

.search-modal-fade-enter-active,
.search-modal-fade-leave-active {
  transition: opacity 0.16s ease;
}
.search-modal-fade-enter-active .search-modal-card,
.search-modal-fade-leave-active .search-modal-card {
  transition: transform 0.16s cubic-bezier(0.1, 0.9, 0.2, 1), opacity 0.16s ease;
}
.search-modal-fade-enter-from,
.search-modal-fade-leave-to {
  opacity: 0;
}
.search-modal-fade-enter-from .search-modal-card,
.search-modal-fade-leave-to .search-modal-card {
  opacity: 0;
  transform: translateY(-6px) scale(0.99);
}
</style>
