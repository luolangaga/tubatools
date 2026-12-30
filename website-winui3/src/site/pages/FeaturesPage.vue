<template>
  <WinScrollViewer class="site-page-scroll" VerticalScrollBarVisibility="Auto" VerticalScrollMode="Auto">
    <div class="site-page-inner feat-page">
      <header class="site-page-header feat-header">
        <h1>{{ t('features.title') }}</h1>
        <p>{{ t('features.subtitle') }}</p>
      </header>

      <!-- 概览数字 -->
      <section class="feat-stats">
        <div v-for="(stat, index) in stats" :key="stat.key" v-reveal="index" class="site-card feat-stat">
          <span class="feat-stat-icon" aria-hidden="true">{{ stat.icon }}</span>
          <div class="feat-stat-text">
            <div class="feat-stat-num">{{ stat.value }}</div>
            <div class="feat-stat-label">{{ t(stat.key) }}</div>
          </div>
        </div>
      </section>

      <!-- 分类筛选 -->
      <nav class="feat-filters" :aria-label="t('features.filter-label')" role="tablist">
        <button
          v-for="cat in filterCategories"
          :key="cat.id"
          type="button"
          role="tab"
          :aria-selected="activeCat === cat.id"
          class="feat-filter"
          :class="{ active: activeCat === cat.id }"
          @click="selectCategory(cat.id)">
          <span class="icon" aria-hidden="true">{{ cat.icon }}</span>
          <span>{{ t(`features.cat.${cat.id}`) }}</span>
          <span class="feat-filter-count">{{ cat.count }}</span>
        </button>
      </nav>

      <!-- 截图长廊：不做逐卡 stagger，切分类即时响应，保持画面稳定克制 -->
      <section class="feat-grid">
        <button
          v-for="item in visibleFeatures"
          :key="item.id"
          :data-shot-id="item.id"
          type="button"
          class="feat-card"
          :aria-label="t(`features.${item.id}.title`)"
          @click="openViewer(item.id)">
          <span class="feat-card-shot" :style="{ aspectRatio: `${item.width} / ${item.height}` }">
            <img
              :src="item.thumb"
              :width="item.width"
              :height="item.height"
              :alt="t(`features.${item.id}.title`)"
              loading="lazy"
              decoding="async" />
            <span class="feat-card-zoom-hint" aria-hidden="true">
              <svg width="18" height="18" viewBox="0 0 20 20" fill="none">
                <circle cx="8.5" cy="8.5" r="5.5" stroke="currentColor" stroke-width="1.6"/>
                <path d="M12.8 12.8L17 17M6 8.5h5M8.5 6v5" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/>
              </svg>
            </span>
          </span>
          <span class="feat-card-body">
            <span class="feat-card-cat">{{ t(`features.cat.${item.cat}`) }}</span>
            <span class="feat-card-title">{{ t(`features.${item.id}.title`) }}</span>
            <span class="feat-card-desc">{{ t(`features.${item.id}.desc`) }}</span>
            <span class="feat-tags">
              <span v-for="tag in tagsOf(item.id).slice(0, 2)" :key="tag" class="feat-tag">{{ tag }}</span>
            </span>
          </span>
        </button>
      </section>

      <p class="feat-empty" v-if="!visibleFeatures.length">{{ t('features.empty') }}</p>

      <SiteFooter />
    </div>

    <!-- 沉浸式大图查看器 -->
    <Teleport to="body">
      <Transition name="feat-lb">
        <div
          v-if="isViewerOpen"
          class="feat-lb"
          role="dialog"
          aria-modal="true"
          :aria-label="t(`features.${current.id}.title`)">
          <!-- 顶部工具胶囊 -->
          <div class="feat-lb-top">
            <div class="feat-lb-counter">{{ viewerIndex + 1 }} / {{ visibleFeatures.length }}</div>

            <div class="feat-lb-toolbar">
              <button
                type="button"
                class="feat-lb-btn"
                :title="t('features.lightbox.zoomOut')"
                :aria-label="t('features.lightbox.zoomOut')"
                :disabled="zoom <= 1"
                @click="zoomOut">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <path d="M3.5 8h9" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/>
                </svg>
              </button>
              <button
                type="button"
                class="feat-lb-zoom-val"
                title="100%"
                aria-label="100%"
                @click="resetZoom">{{ zoomPercent }}</button>
              <button
                type="button"
                class="feat-lb-btn"
                :title="t('features.lightbox.zoomIn')"
                :aria-label="t('features.lightbox.zoomIn')"
                :disabled="zoom >= 4"
                @click="zoomIn">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <path d="M3.5 8h9M8 3.5v9" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/>
                </svg>
              </button>

              <span class="feat-lb-divider feat-lb-desktop-only"></span>

              <button
                type="button"
                class="feat-lb-btn feat-lb-desktop-only"
                :title="t('features.lightbox.prev')"
                :aria-label="t('features.lightbox.prev')"
                @click="step(-1)">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <path d="M9.5 3.5L5 8l4.5 4.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
                </svg>
              </button>
              <button
                type="button"
                class="feat-lb-btn feat-lb-desktop-only"
                :title="t('features.lightbox.next')"
                :aria-label="t('features.lightbox.next')"
                @click="step(1)">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <path d="M6.5 3.5L11 8l-4.5 4.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
                </svg>
              </button>

              <span class="feat-lb-divider"></span>

              <button
                ref="closeBtnRef"
                type="button"
                class="feat-lb-btn feat-lb-close"
                :title="t('features.lightbox.close')"
                :aria-label="t('features.lightbox.close')"
                @click="closeViewer">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <path d="M4 4l8 8M12 4l-8 8" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/>
                </svg>
              </button>
            </div>
          </div>

          <!-- 舞台 -->
          <div
            ref="stageRef"
            class="feat-lb-stage"
            :class="{ 'is-zoomed': zoom > 1, 'is-dragging': isDragging }"
            @pointerdown="onPointerDown"
            @pointermove="onPointerMove"
            @pointerup="onPointerUp"
            @pointercancel="onPointerUp"
            @wheel.prevent="onWheel"
            @click.self="onStageClick">
            <button
              type="button"
              class="feat-lb-side feat-lb-side-prev"
              :aria-label="t('features.lightbox.prev')"
              :title="t('features.lightbox.prev')"
              @click.stop="step(-1)">
              <svg width="20" height="20" viewBox="0 0 20 20" fill="none" aria-hidden="true">
                <path d="M12 4.5L6.5 10l5.5 5.5" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/>
              </svg>
            </button>

            <img
              ref="imgRef"
              :src="displaySrc"
              :alt="t(`features.${current.id}.title`)"
              class="feat-lb-img"
              :style="imgStyle"
              draggable="false"
              @dblclick.stop="toggleZoom" />

            <button
              type="button"
              class="feat-lb-side feat-lb-side-next"
              :aria-label="t('features.lightbox.next')"
              :title="t('features.lightbox.next')"
              @click.stop="step(1)">
              <svg width="20" height="20" viewBox="0 0 20 20" fill="none" aria-hidden="true">
                <path d="M8 4.5l5.5 5.5L8 15.5" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/>
              </svg>
            </button>
          </div>

          <!-- 底部信息条 -->
          <div class="feat-lb-foot">
            <div class="feat-lb-meta">
              <div class="feat-lb-meta-row">
                <span class="feat-lb-cat">{{ t(`features.cat.${current.cat}`) }}</span>
                <span class="feat-lb-title">{{ t(`features.${current.id}.title`) }}</span>
                <router-link
                  v-if="current.doc"
                  :to="current.doc"
                  class="feat-lb-doc"
                  @click="closeViewer">
                  {{ t('features.view-doc') }} &rsaquo;
                </router-link>
              </div>
              <p class="feat-lb-desc">{{ t(`features.${current.id}.desc`) }}</p>
            </div>
            <div class="feat-lb-mobile-nav">
              <button type="button" class="feat-lb-btn" :aria-label="t('features.lightbox.prev')" @click="step(-1)">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <path d="M9.5 3.5L5 8l4.5 4.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
                </svg>
              </button>
              <button type="button" class="feat-lb-btn" :aria-label="t('features.lightbox.next')" @click="step(1)">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <path d="M6.5 3.5L11 8l-4.5 4.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
                </svg>
              </button>
            </div>
          </div>
        </div>
      </Transition>
    </Teleport>
  </WinScrollViewer>
</template>

<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import WinScrollViewer from '../../components/WinScrollViewer.vue';
import SiteFooter from '../components/SiteFooter.vue';
import { featureCategories, features } from '../services/features';
import { projectStats } from '../services/projectStats';
import { useSiteI18n } from '../i18n';

const { t } = useSiteI18n();
const route = useRoute();
const router = useRouter();

const stats = computed(() => [
  { value: String(projectStats.totalTools), key: 'features.stat.tools', icon: '\uE8F1' },
  { value: String(projectStats.builtinTools), key: 'features.stat.builtin', icon: '\uE90F' },
  { value: String(features.length), key: 'features.stat.screenshots', icon: '\uE902' },
  { value: 'x64 / ARM64', key: 'features.stat.arch', icon: '\uE950' }
]);

const countOf = (id) => (id === 'all' ? features.length : features.filter((item) => item.cat === id).length);

const filterCategories = computed(() =>
  featureCategories.map((cat) => ({ ...cat, count: countOf(cat.id) }))
);

const activeCat = ref('all');
const visibleFeatures = computed(() =>
  activeCat.value === 'all' ? features : features.filter((item) => item.cat === activeCat.value)
);

const selectCategory = (id) => {
  activeCat.value = id;
  if (isViewerOpen.value) closeViewer();
};

const tagsOf = (id) => String(t(`features.${id}.tags`) || '').split('|').filter(Boolean);

/* ---------------- 大图查看器 ---------------- */

const ZOOM_STEPS = [1, 1.5, 2, 3, 4];

const viewerId = ref('');
const zoomIdx = ref(0);
const panX = ref(0);
const panY = ref(0);
const isDragging = ref(false);

const closeBtnRef = ref(null);
const stageRef = ref(null);
const imgRef = ref(null);
const loadedFull = ref(Object.create(null));

let lastFocusedEl = null;
let prevBodyOverflow = '';
let suppressClick = false;

const viewerIndex = computed(() =>
  visibleFeatures.value.findIndex((item) => item.id === viewerId.value)
);
const current = computed(() =>
  visibleFeatures.value[viewerIndex.value] || features.find((item) => item.id === viewerId.value) || features[0]
);
const isViewerOpen = computed(() => viewerIndex.value >= 0 && Boolean(current.value));
const zoom = computed(() => ZOOM_STEPS[zoomIdx.value] || 1);
const zoomPercent = computed(() => `${Math.round(zoom.value * 100)}%`);

const displaySrc = computed(() => {
  const item = current.value;
  if (!item) return '';
  return loadedFull.value[item.image] ? item.image : item.thumb;
});

const imgStyle = computed(() => ({
  transform: `translate3d(${panX.value.toFixed(1)}px, ${panY.value.toFixed(1)}px, 0) scale(${zoom.value})`,
  transition: isDragging.value ? 'none' : 'transform 0.2s cubic-bezier(0.1, 0.9, 0.2, 1)'
}));

const preloadFull = (src) => {
  if (!src || loadedFull.value[src] || typeof Image === 'undefined') return;
  const img = new Image();
  img.decoding = 'async';
  img.onload = () => {
    loadedFull.value = { ...loadedFull.value, [src]: true };
  };
  img.src = src;
};

const preloadAround = (index) => {
  const list = visibleFeatures.value;
  const n = list.length;
  if (!n) return;
  preloadFull(list[(index + 1) % n]?.image);
  preloadFull(list[(index - 1 + n) % n]?.image);
  preloadFull(list[index]?.image);
};

const resetZoom = () => {
  zoomIdx.value = 0;
  panX.value = 0;
  panY.value = 0;
};

const clampPan = () => {
  const stage = stageRef.value;
  const img = imgRef.value;
  if (!stage || !img || zoom.value <= 1) {
    panX.value = 0;
    panY.value = 0;
    return;
  }
  const sw = stage.clientWidth;
  const sh = stage.clientHeight;
  const maxX = Math.max(0, (img.clientWidth * zoom.value - sw) / 2);
  const maxY = Math.max(0, (img.clientHeight * zoom.value - sh) / 2);
  panX.value = Math.min(maxX, Math.max(-maxX, panX.value));
  panY.value = Math.min(maxY, Math.max(-maxY, panY.value));
};

const zoomIn = () => {
  if (zoomIdx.value < ZOOM_STEPS.length - 1) {
    zoomIdx.value += 1;
    nextTick(clampPan);
  }
};

const zoomOut = () => {
  if (zoomIdx.value > 0) {
    zoomIdx.value -= 1;
    nextTick(clampPan);
  }
};

const toggleZoom = () => {
  if (zoom.value === 1) {
    zoomIdx.value = ZOOM_STEPS.indexOf(2);
    resetPanOnly();
  } else {
    resetZoom();
  }
  nextTick(clampPan);
};

const resetPanOnly = () => {
  panX.value = 0;
  panY.value = 0;
};

const onWheel = (event) => {
  if (event.deltaY < 0) zoomIn();
  else if (event.deltaY > 0) zoomOut();
};

const syncShotQuery = (id) => {
  const query = { ...route.query };
  if (id) query.shot = id;
  else delete query.shot;
  router.replace({ query }).catch(() => {});
};

const openViewer = (id, syncUrl = true) => {
  const target = features.find((item) => item.id === id);
  if (!target) return;
  if (!visibleFeatures.value.some((item) => item.id === id)) {
    activeCat.value = 'all';
  }
  if (!isViewerOpen.value) {
    lastFocusedEl = document.activeElement;
  }
  viewerId.value = id;
  resetZoom();
  preloadAround(visibleFeatures.value.findIndex((item) => item.id === id));
  if (syncUrl) syncShotQuery(id);
  nextTick(() => closeBtnRef.value?.focus?.({ preventScroll: true }));
};

const closeViewer = (syncUrl = true) => {
  if (!viewerId.value) return;
  viewerId.value = '';
  resetZoom();
  if (syncUrl) syncShotQuery('');
  nextTick(() => {
    const fallback = document.querySelector(`[data-shot-id="${CSS.escape(current.value?.id || '')}"]`);
    const target = lastFocusedEl && document.contains(lastFocusedEl) ? lastFocusedEl : fallback;
    target?.focus?.({ preventScroll: true });
  });
};

const step = (delta) => {
  const list = visibleFeatures.value;
  const total = list.length;
  if (!total || !isViewerOpen.value) return;
  const nextIndex = (viewerIndex.value + delta + total) % total;
  openViewer(list[nextIndex].id, true);
};

/* 指针拖拽平移 / 窄屏滑动切图（仅在确认拖动后才捕获指针，避免重定向 click target） */
let dragState = null;
let downOnBackdrop = false;
let movedDuringPress = false;

const onPointerDown = (event) => {
  downOnBackdrop = event.target === stageRef.value;
  movedDuringPress = false;
  if (event.button !== undefined && event.button !== 0) return;
  if (event.target.closest?.('button')) return;
  dragState = {
    pointerId: event.pointerId,
    targetEl: event.currentTarget,
    startX: event.clientX,
    startY: event.clientY,
    panX: panX.value,
    panY: panY.value,
    moved: false,
    captured: false
  };
};

const onPointerMove = (event) => {
  if (!dragState || event.pointerId !== dragState.pointerId) return;
  const dx = event.clientX - dragState.startX;
  const dy = event.clientY - dragState.startY;
  if (Math.abs(dx) + Math.abs(dy) > 6) {
    dragState.moved = true;
    movedDuringPress = true;
    isDragging.value = true;
    if (!dragState.captured && event.currentTarget.setPointerCapture) {
      try {
        event.currentTarget.setPointerCapture(event.pointerId);
        dragState.captured = true;
      } catch {
        // ignore unsupported capture
      }
    }
  }
  if (!dragState.moved) return;
  if (zoom.value > 1) {
    panX.value = dragState.panX + dx;
    panY.value = dragState.panY + dy;
  } else {
    // 1x 下横向阻尼跟手，松手超阈值翻页
    panX.value = dx * 0.3;
  }
};

const onPointerUp = (event) => {
  if (!dragState || event.pointerId !== dragState.pointerId) return;
  const dx = event.clientX - dragState.startX;
  const wasMoved = dragState.moved;
  if (dragState.captured && event.currentTarget.releasePointerCapture) {
    try {
      event.currentTarget.releasePointerCapture(event.pointerId);
    } catch {
      // already released
    }
  }
  dragState = null;
  isDragging.value = false;
  if (wasMoved) {
    suppressClick = true;
    setTimeout(() => { suppressClick = false; }, 80);
  }
  if (zoom.value <= 1) {
    if (wasMoved && Math.abs(dx) > 60) {
      step(dx < 0 ? 1 : -1);
    } else {
      panX.value = 0;
      panY.value = 0;
    }
  } else {
    nextTick(clampPan);
  }
};

const onStageClick = (event) => {
  // @click.self 保证只在空白处触发；再配合按下起点、拖拽与双击次数校验
  if (suppressClick || movedDuringPress || !downOnBackdrop || event.detail > 1) return;
  closeViewer();
};

const onKeydown = (event) => {
  if (!isViewerOpen.value) return;
  if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey) return;
  const activeTag = document.activeElement?.tagName;
  if (activeTag === 'INPUT' || activeTag === 'TEXTAREA' || document.activeElement?.isContentEditable) return;
  if (event.key === 'Escape') {
    event.preventDefault();
    closeViewer();
  } else if (event.key === 'ArrowRight') {
    event.preventDefault();
    step(1);
  } else if (event.key === 'ArrowLeft') {
    event.preventDefault();
    step(-1);
  } else if (event.key === '+' || event.key === '=') {
    event.preventDefault();
    zoomIn();
  } else if (event.key === '-') {
    event.preventDefault();
    zoomOut();
  } else if (event.key === '0') {
    event.preventDefault();
    resetZoom();
  }
};

watch(isViewerOpen, (open) => {
  if (typeof window === 'undefined') return;
  if (open) {
    prevBodyOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    window.addEventListener('keydown', onKeydown);
    nextTick(() => closeBtnRef.value?.focus?.({ preventScroll: true }));
  } else {
    document.body.style.overflow = prevBodyOverflow;
    window.removeEventListener('keydown', onKeydown);
  }
});

watch(() => route.query.shot, (shot) => {
  const id = typeof shot === 'string' ? shot : '';
  if (id && features.some((item) => item.id === id)) {
    if (viewerId.value !== id) openViewer(id, false);
  } else if (viewerId.value) {
    closeViewer(false);
  }
});

onMounted(() => {
  const initialShot = typeof route.query.shot === 'string' ? route.query.shot : '';
  if (initialShot && features.some((item) => item.id === initialShot)) {
    openViewer(initialShot, false);
  }
});

onBeforeUnmount(() => {
  if (typeof window !== 'undefined') {
    window.removeEventListener('keydown', onKeydown);
    document.body.style.overflow = prevBodyOverflow;
  }
});
</script>

<style scoped>
.feat-page {
  max-width: 1180px;
}

.feat-header h1 {
  font-size: 30px;
  line-height: 40px;
}

/* ---------- 概览数字 ---------- */

.feat-stats {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 14px;
  margin-bottom: 24px;
}

.feat-stat {
  display: flex;
  align-items: center;
  gap: 13px;
  padding: 16px 18px;
  box-shadow: none;
}

.feat-stat-icon {
  flex: 0 0 auto;
  width: 40px;
  height: 40px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 8px;
  background: color-mix(in srgb, var(--accent-base) 10%, transparent);
  color: var(--accent-base);
  font-family: 'WinUIOnWebIcons';
  font-size: 20px;
}

.feat-stat-text {
  min-width: 0;
}

.feat-stat-num {
  font-size: 19px;
  font-weight: 600;
  line-height: 25px;
  color: var(--text-primary);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  letter-spacing: -0.2px;
}

.feat-stat-label {
  font-size: 12.5px;
  line-height: 18px;
  color: var(--text-secondary);
}

/* ---------- 分类筛选 ---------- */

.feat-filters {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 22px;
}

.feat-filter {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  padding: 6px 13px;
  min-height: 36px;
  box-sizing: border-box;
  border-radius: 999px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.18));
  background: var(--card-bg);
  color: var(--text-secondary);
  font: inherit;
  font-size: 13px;
  cursor: pointer;
  transition: background-color 150ms ease, color 150ms ease, border-color 150ms ease;
}

.feat-filter .icon {
  font-family: 'WinUIOnWebIcons';
  font-size: 14px;
}

.feat-filter:hover {
  background: var(--subtle-secondary);
  color: var(--text-primary);
  border-color: color-mix(in srgb, var(--text-primary) 20%, transparent);
}

.feat-filter:focus-visible {
  outline: 2px solid var(--accent-base);
  outline-offset: 2px;
}

.feat-filter.active {
  background: var(--accent-base);
  border-color: var(--accent-base);
  color: var(--accent-text, #fff);
  font-weight: 600;
}

.feat-filter.active:hover {
  background: var(--accent-hover, var(--accent-base));
  color: var(--accent-text, #fff);
}

.feat-filter-count {
  min-width: 20px;
  padding: 0 6px;
  border-radius: 999px;
  background: color-mix(in srgb, currentColor 12%, transparent);
  color: inherit;
  font-size: 11.5px;
  font-weight: 500;
  line-height: 18px;
  text-align: center;
  font-variant-numeric: tabular-nums;
}

/* ---------- 截图画廊（像素级等高卡片） ---------- */

.feat-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
  gap: 18px;
}

.feat-card {
  display: flex;
  flex-direction: column;
  padding: 0;
  border-radius: 8px;
  overflow: hidden;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.18));
  background: var(--card-bg);
  font: inherit;
  text-align: left;
  cursor: zoom-in;
  box-shadow: 0 1px 2px rgba(0, 0, 0, 0.04);
  transition: border-color 180ms ease, box-shadow 180ms ease;
}

.feat-card:hover {
  border-color: color-mix(in srgb, var(--accent-base) 45%, transparent);
  box-shadow: 0 6px 20px rgba(0, 0, 0, 0.09);
}

.feat-card:focus-visible {
  outline: 2px solid var(--accent-base);
  outline-offset: 2px;
}

.feat-card-shot {
  position: relative;
  display: block;
  width: 100%;
  overflow: hidden;
  background: var(--card-bg-secondary, rgba(128, 128, 128, 0.06));
  border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.12));
}

.feat-card-shot img {
  display: block;
  width: 100%;
  height: 100%;
  object-fit: cover;
  object-position: top center;
  transition: transform 0.28s cubic-bezier(0.1, 0.9, 0.2, 1);
}

.feat-card:hover .feat-card-shot img {
  transform: scale(1.025);
}

.feat-card-zoom-hint {
  position: absolute;
  right: 10px;
  bottom: 10px;
  width: 32px;
  height: 32px;
  border-radius: 6px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: rgba(24, 24, 24, 0.72);
  color: #fff;
  opacity: 0;
  transition: opacity 160ms ease;
  backdrop-filter: blur(8px);
}

.feat-card:hover .feat-card-zoom-hint,
.feat-card:focus-visible .feat-card-zoom-hint {
  opacity: 1;
}

.feat-card-body {
  display: flex;
  flex-direction: column;
  gap: 6px;
  padding: 15px 18px 16px 18px;
  flex: 1 1 auto;
}

.feat-card-cat {
  font-size: 11.5px;
  font-weight: 600;
  line-height: 16px;
  letter-spacing: 0.3px;
  color: var(--accent-base);
}

.feat-card-title {
  font-size: 16px;
  font-weight: 600;
  line-height: 23px;
  color: var(--text-primary);
}

.feat-card-desc {
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
  font-size: 13px;
  line-height: 20px;
  min-height: 40px;
  color: var(--text-secondary);
}

.feat-tags {
  display: flex;
  flex-wrap: nowrap;
  overflow: hidden;
  max-height: 24px;
  gap: 6px;
  margin-top: auto;
  padding-top: 6px;
}

.feat-tag {
  flex: 0 0 auto;
  padding: 1px 8px;
  border-radius: 4px;
  background: var(--subtle-secondary);
  color: var(--text-secondary);
  font-size: 11.5px;
  line-height: 20px;
  white-space: nowrap;
}

.feat-empty {
  padding: 40px 0;
  text-align: center;
  color: var(--text-tertiary);
}

/* ---------- 沉浸式灯箱 ---------- */

/* 顶栏 z-index 为 10030，Ctrl+K 搜索弹窗为 10050；灯箱取 10040 恰好夹在两者之间：
   既不被顶栏搜索框截获点击，又允许灯箱打开时呼出全局搜索浮于上方。 */
.feat-lb {
  position: fixed;
  inset: 0;
  z-index: 10040;
  display: flex;
  flex-direction: column;
  padding: 18px 24px 18px 24px;
  box-sizing: border-box;
  background: rgba(16, 16, 16, 0.88);
  backdrop-filter: blur(18px);
  color: #fff;
  user-select: none;
}

.feat-lb-enter-active {
  transition: opacity 0.2s ease-out;
}

.feat-lb-leave-active {
  transition: opacity 0.16s ease-in;
}

.feat-lb-enter-from,
.feat-lb-leave-to {
  opacity: 0;
}

.feat-lb-top {
  flex: 0 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  z-index: 2;
}

.feat-lb-counter {
  display: inline-flex;
  align-items: center;
  height: 38px;
  padding: 0 14px;
  border-radius: 8px;
  background: rgba(42, 42, 42, 0.78);
  border: 1px solid rgba(255, 255, 255, 0.1);
  font-size: 13px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  color: rgba(255, 255, 255, 0.9);
  backdrop-filter: blur(20px);
}

.feat-lb-toolbar {
  display: inline-flex;
  align-items: center;
  gap: 2px;
  height: 38px;
  padding: 0 4px;
  border-radius: 8px;
  background: rgba(42, 42, 42, 0.82);
  border: 1px solid rgba(255, 255, 255, 0.1);
  backdrop-filter: blur(20px);
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.25);
}

.feat-lb-btn {
  width: 32px;
  height: 30px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: rgba(255, 255, 255, 0.92);
  cursor: pointer;
  transition: background-color 0.15s ease;
}

.feat-lb-btn:hover:not(:disabled) {
  background: rgba(255, 255, 255, 0.13);
}

.feat-lb-btn:active:not(:disabled) {
  background: rgba(255, 255, 255, 0.08);
}

.feat-lb-btn:disabled {
  opacity: 0.32;
  cursor: default;
}

.feat-lb-btn:focus-visible,
.feat-lb-zoom-val:focus-visible {
  outline: 1.5px solid rgba(255, 255, 255, 0.85);
  outline-offset: -1px;
}

.feat-lb-close:hover {
  background: #c42b1c !important;
  color: #fff;
}

.feat-lb-zoom-val {
  min-width: 50px;
  height: 30px;
  padding: 0 6px;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: rgba(255, 255, 255, 0.92);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  cursor: pointer;
  transition: background-color 0.15s ease;
}

.feat-lb-zoom-val:hover {
  background: rgba(255, 255, 255, 0.13);
}

.feat-lb-divider {
  width: 1px;
  height: 16px;
  margin: 0 4px;
  background: rgba(255, 255, 255, 0.16);
}

.feat-lb-stage {
  flex: 1 1 auto;
  position: relative;
  min-height: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  margin: 8px 0;
  overflow: hidden;
  touch-action: none;
}

.feat-lb-img {
  display: block;
  max-width: calc(100vw - 168px);
  max-height: calc(100vh - 164px);
  object-fit: contain;
  border-radius: 6px;
  box-shadow: 0 24px 64px rgba(0, 0, 0, 0.55), 0 0 0 1px rgba(255, 255, 255, 0.08);
  will-change: transform;
  cursor: zoom-in;
}

.feat-lb-stage.is-zoomed .feat-lb-img {
  cursor: grab;
}

.feat-lb-stage.is-dragging .feat-lb-img {
  cursor: grabbing;
}

.feat-lb-side {
  position: absolute;
  top: 50%;
  transform: translateY(-50%);
  z-index: 2;
  width: 44px;
  height: 44px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 50%;
  border: 1px solid rgba(255, 255, 255, 0.14);
  background: rgba(40, 40, 40, 0.68);
  color: rgba(255, 255, 255, 0.9);
  cursor: pointer;
  opacity: 0.65;
  transition: opacity 0.15s ease, background-color 0.15s ease;
  backdrop-filter: blur(12px);
}

.feat-lb-side:hover {
  opacity: 1;
  background: rgba(56, 56, 56, 0.9);
}

.feat-lb-side-prev {
  left: 4px;
}

.feat-lb-side-next {
  right: 4px;
}

.feat-lb-foot {
  flex: 0 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 12px 18px;
  border-radius: 8px;
  background: rgba(34, 34, 34, 0.8);
  border: 1px solid rgba(255, 255, 255, 0.1);
  backdrop-filter: blur(20px);
  z-index: 2;
}

.feat-lb-meta {
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 3px;
}

.feat-lb-meta-row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px;
}

.feat-lb-cat {
  padding: 1px 8px;
  border-radius: 4px;
  background: rgba(76, 194, 255, 0.16);
  color: #8fd8ff;
  font-size: 11.5px;
  font-weight: 600;
  line-height: 20px;
}

.feat-lb-title {
  font-size: 15px;
  font-weight: 600;
  color: #fff;
}

.feat-lb-doc {
  font-size: 12.5px;
  font-weight: 500;
  color: #8fd8ff;
  text-decoration: none;
  margin-left: 4px;
}

.feat-lb-doc:hover {
  text-decoration: underline;
}

.feat-lb-desc {
  margin: 0;
  font-size: 12.5px;
  line-height: 19px;
  color: rgba(255, 255, 255, 0.68);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  max-width: min(78vw, 880px);
}

.feat-lb-mobile-nav {
  display: none;
  gap: 6px;
  flex: 0 0 auto;
}

.feat-lb-mobile-nav .feat-lb-btn {
  width: 36px;
  height: 34px;
  background: rgba(255, 255, 255, 0.08);
}

/* ---------- 响应式 ---------- */

@media (max-width: 980px) {
  .feat-stats {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 760px) {
  .feat-lb-desktop-only,
  .feat-lb-side {
    display: none;
  }

  .feat-lb-mobile-nav {
    display: flex;
  }

  .feat-lb-img {
    max-width: calc(100vw - 24px);
    max-height: calc(100vh - 168px);
  }
}

@media (max-width: 640px) {
  .feat-stats {
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 10px;
  }

  .feat-stat {
    padding: 12px;
    gap: 10px;
  }

  .feat-stat-icon {
    width: 34px;
    height: 34px;
    font-size: 17px;
  }

  .feat-stat-num {
    font-size: 15px;
  }

  .feat-stat-label {
    font-size: 11.5px;
  }

  .feat-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .feat-lb {
    padding: 12px 12px 12px 12px;
  }

  .feat-lb-counter {
    height: 36px;
    padding: 0 10px;
    font-size: 12px;
  }

  .feat-lb-toolbar {
    height: 36px;
  }

  .feat-lb-desc {
    display: none;
  }

  .feat-lb-foot {
    padding: 10px 12px;
    gap: 10px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .feat-card,
  .feat-card-shot img,
  .feat-filter,
  .feat-card-zoom-hint,
  .feat-lb-enter-active,
  .feat-lb-leave-active {
    transition: none !important;
  }

  .feat-card:hover .feat-card-shot img {
    transform: none;
  }
}
</style>
