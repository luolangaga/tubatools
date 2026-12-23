<template>
  <WinScrollViewer class="site-page-scroll" VerticalScrollBarVisibility="Auto" VerticalScrollMode="Auto">
    <div class="site-page-inner lat-page">
      <header class="site-page-header">
        <h1>{{ t('latency.title') }}</h1>
        <p>{{ t('latency.subtitle') }}</p>
      </header>

      <!-- 控制栏 -->
      <div class="site-card lat-toolbar">
        <WinAutoSuggestBox
          v-model:Text="query"
          :PlaceholderText="t('latency.search-placeholder')"
          QueryIcon="Find"
          class="lat-search-box" />
        <WinButton @Click="onManualRefresh">
          <span class="lat-btn-inner">
            <span class="icon lat-refresh-glyph" :class="{ spinning: loading }" aria-hidden="true">{{ '\uE72C' }}</span>
            <span>{{ t('latency.refresh') }}</span>
          </span>
        </WinButton>
        <span class="lat-status">{{ statusText }}</span>
      </div>

      <!-- 首次无缓存加载 / 错误状态 -->
      <div v-if="loading && all.length === 0" class="lat-state">
        <WinProgressRing Width="36" Height="36" IsActive="True" />
        <p class="lat-state-text">{{ t('latency.loading') }}</p>
      </div>
      <div v-else-if="error && all.length === 0" class="lat-state">
        <span class="lat-state-glyph" aria-hidden="true">{{ '\uE7BA' }}</span>
        <p class="lat-state-error" :title="error">{{ t('latency.load-failed') }}</p>
        <WinButton Style="AccentButtonStyle" :Content="t('latency.retry')" @Click="onManualRefresh" />
      </div>

      <!-- 图片网格（纯文本+轻量装饰卡片，避免一次拉取几十张高清原图消耗流量） -->
      <template v-else>
        <p v-if="filtered.length === 0" class="lat-empty">{{ emptyText }}</p>
        <div v-else class="lat-grid">
          <div
            v-for="img in filtered"
            :key="img.name"
            class="lat-card"
            role="button"
            tabindex="0"
            @click="openImage(img)"
            @keydown.enter.prevent="openImage(img)"
            @keydown.space.prevent="openImage(img)">
            <span class="lat-heat-icon" aria-hidden="true">
              <i v-for="n in 9" :key="n" :style="{ opacity: heatCellOpacity(n) }"></i>
            </span>
            <div class="lat-card-body">
              <span class="lat-card-title">{{ parse(img.name).cpu || img.name }}</span>
              <span class="lat-card-meta">
                <template v-if="parse(img.name).author">@{{ parse(img.name).author }}</template>
                <template v-if="parse(img.name).seq"> · #{{ parse(img.name).seq }}</template>
                <template v-if="!parse(img.name).author && !parse(img.name).seq">{{ t('latency.view') }}</template>
              </span>
            </div>
            <span class="lat-card-arrow" aria-hidden="true">{{ '\uE76C' }}</span>
          </div>
        </div>
        <p class="lat-count">{{ filtered.length }} / {{ all.length }}</p>
      </template>

      <SiteFooter />
    </div>
  </WinScrollViewer>

  <!-- 查看热力图弹层 -->
  <WinContentDialog
    v-model:IsOpen="dialogOpen"
    :Title="t('latency.dialog-title')"
    :CloseButtonText="t('latency.close')">
    <div v-if="activeImage" class="lat-dialog-content">
      <div class="lat-dialog-meta">
        <span class="lat-dialog-cpu">{{ parse(activeImage.name).cpu || activeImage.name }}</span>
        <span v-if="parse(activeImage.name).author" class="lat-dialog-author">
          @{{ parse(activeImage.name).author }}
        </span>
      </div>
      <div class="lat-lightbox-img-wrap">
        <img
          v-if="imgSrc"
          v-show="imgState === 'loaded'"
          :src="imgSrc"
          :alt="activeImage.name"
          class="lat-lightbox-img"
          referrerpolicy="no-referrer"
          @load="imgState = 'loaded'"
          @error="onImageError" />
        <div v-if="imgState === 'loading'" class="lat-img-overlay">
          <WinProgressRing Width="32" Height="32" IsActive="True" />
          <p>{{ t('latency.image-loading') }}</p>
        </div>
        <div v-else-if="imgState === 'error'" class="lat-img-overlay lat-img-error">
          <span class="lat-img-error-glyph" aria-hidden="true">{{ '\uE7BA' }}</span>
          <p>{{ t('latency.image-failed') }}</p>
          <div class="lat-img-error-actions">
            <WinButton Style="AccentButtonStyle" :Content="t('latency.retry')" @Click="retryImage" />
            <a v-if="activeImage.htmlUrl" class="lat-repo-link" :href="activeImage.htmlUrl" target="_blank" rel="noopener noreferrer">
              {{ t('latency.open-external') }} ↗
            </a>
          </div>
        </div>
      </div>
    </div>
  </WinContentDialog>
</template>

<script setup>
import { computed, ref, onMounted } from 'vue'
import WinScrollViewer from '../../components/WinScrollViewer.vue'
import WinAutoSuggestBox from '../../components/WinAutoSuggestBox.vue'
import WinButton from '../../components/WinButton.vue'
import WinContentDialog from '../../components/WinContentDialog.vue'
import WinProgressRing from '../../components/WinProgressRing.vue'
import SiteFooter from '../components/SiteFooter.vue'
import { useSiteI18n } from '../i18n'
import {
  getLatencyImages,
  getLatencyImagesCached,
  latencyImageProxyUrls,
  latencyImageUrl,
  parseLatencyName
} from '../services/benchmarkData'

const { t } = useSiteI18n()

const all = ref(getLatencyImagesCached() || [])
const query = ref('')
const loading = ref(all.value.length === 0)
const error = ref('')
const activeImage = ref(null)
const imgState = ref('loading')
const imageFallbackIndex = ref(0)
const imageFallbackUrls = ref([])

const dialogOpen = computed({
  get: () => activeImage.value !== null,
  set: (v) => { if (!v) activeImage.value = null }
})

const parse = (name) => parseLatencyName(name)

// 3x3 热力格静态色阶装饰（确定性、零请求）
const HEAT_PATTERN = [0.22, 0.38, 0.28, 0.45, 0.95, 0.52, 0.3, 0.55, 0.35]
function heatCellOpacity(n) {
  return HEAT_PATTERN[n - 1]
}

const filtered = computed(() => {
  const q = query.value.trim().toLowerCase()
  if (!q) return all.value
  return all.value.filter((img) => img.name.toLowerCase().includes(q))
})

const emptyText = computed(() => {
  if (all.value.length > 0 && query.value.trim()) {
    return t('latency.no-match', { q: query.value.trim() })
  }
  return t('latency.empty')
})

const statusText = computed(() => {
  if (loading.value && all.value.length > 0) return t('latency.loading')
  if (all.value.length > 0) return `${all.value.length} ${t('latency.total')}`
  return ''
})

const imgSrc = computed(() => {
  if (!activeImage.value) return ''
  const idx = imageFallbackIndex.value
  if (idx > 0 && idx <= imageFallbackUrls.value.length) {
    return imageFallbackUrls.value[idx - 1]
  }
  if (idx === 0) return latencyImageUrl(activeImage.value)
  return ''
})

function openImage(img) {
  activeImage.value = img
  imageFallbackIndex.value = 0
  imageFallbackUrls.value = latencyImageProxyUrls(img)
  imgState.value = 'loading'
}

function onImageError() {
  const maxAttempts = imageFallbackUrls.value.length // 直连(index 0) + 镜像(1..n)
  if (imageFallbackIndex.value <= maxAttempts) {
    imageFallbackIndex.value += 1
    if (imageFallbackIndex.value > maxAttempts) imgState.value = 'error'
  } else {
    imgState.value = 'error'
  }
}

function retryImage() {
  if (!activeImage.value) return
  imageFallbackIndex.value = 0
  imgState.value = 'loading'
}

async function loadList(force) {
  if (all.value.length === 0) loading.value = true
  error.value = ''
  try {
    all.value = await getLatencyImages(force)
  } catch (err) {
    error.value = err instanceof Error ? err.message : String(err)
  } finally {
    loading.value = false
  }
}

function onManualRefresh() {
  loadList(true)
}

onMounted(() => {
  loadList(false)
})
</script>

<style scoped>
.lat-page {
  padding-bottom: 32px;
}

.lat-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
  padding: 14px 16px;
  margin-bottom: 18px;
}

.lat-search-box {
  flex: 1 1 220px;
  min-width: 180px;
  max-width: 300px;
}

.lat-btn-inner { display: flex; align-items: center; gap: 6px; }
.lat-refresh-glyph { display: inline-block; transition: transform 0.3s ease; }
.lat-refresh-glyph.spinning { animation: lat-spin 1s linear infinite; }
@keyframes lat-spin { to { transform: rotate(360deg); } }

.lat-status {
  margin-left: auto;
  font-size: 12.5px;
  color: var(--text-tertiary);
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.lat-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 14px;
  padding: 72px 20px;
  color: var(--text-secondary);
}
.lat-state-glyph { font-family: 'WinUIOnWebIcons'; font-size: 32px; color: var(--text-tertiary); }
.lat-state-text { margin: 0; font-size: 13.5px; }
.lat-state-error {
  margin: 0;
  font-size: 14px;
  color: var(--text-secondary);
  max-width: 480px;
  text-align: center;
  line-height: 1.65;
}

.lat-empty {
  padding: 56px 0;
  text-align: center;
  font-size: 14px;
  color: var(--text-secondary);
}

.lat-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(100%, 280px), 1fr));
  gap: 12px;
}

.lat-card {
  display: flex;
  align-items: center;
  gap: 14px;
  padding: 14px 16px;
  text-align: left;
  background: var(--card-bg);
  border: 1px solid var(--card-stroke);
  border-radius: 8px;
  cursor: pointer;
  color: var(--text-primary);
  transition: border-color 0.16s ease, background-color 0.16s ease, box-shadow 0.16s ease;
}
.lat-card:hover {
  border-color: color-mix(in srgb, var(--accent-base) 50%, var(--card-stroke));
  box-shadow: 0 3px 10px rgba(0, 0, 0, 0.05);
}
.lat-card:focus-visible {
  outline: 2px solid var(--accent-base);
  outline-offset: 2px;
}

.lat-heat-icon {
  flex-shrink: 0;
  display: grid;
  grid-template-columns: repeat(3, 6px);
  grid-template-rows: repeat(3, 6px);
  gap: 2px;
  padding: 6px;
  border-radius: 8px;
  background: color-mix(in srgb, var(--accent-base) 9%, transparent);
}
.lat-heat-icon i {
  display: block;
  border-radius: 1.5px;
  background: var(--accent-base);
}

.lat-card-body {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 3px;
}

.lat-card-title {
  font-size: 13.5px;
  font-weight: 600;
  line-height: 1.4;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.lat-card-meta {
  font-size: 12px;
  color: var(--text-secondary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.lat-card-arrow {
  flex-shrink: 0;
  font-family: 'WinUIOnWebIcons';
  font-size: 12px;
  color: var(--text-tertiary);
}
.lat-card:hover .lat-card-arrow { color: var(--accent-base); }

.lat-count {
  margin: 16px 0 0;
  text-align: center;
  font-size: 12.5px;
  color: var(--text-tertiary);
  font-variant-numeric: tabular-nums;
}

.lat-dialog-content {
  display: flex;
  flex-direction: column;
  gap: 12px;
  width: min(960px, 82vw);
  min-width: min(560px, 80vw);
}

.lat-dialog-meta { display: flex; align-items: baseline; flex-wrap: wrap; gap: 10px; }
.lat-dialog-cpu { font-size: 14px; font-weight: 600; color: var(--text-primary); }
.lat-dialog-author { font-size: 12.5px; color: var(--text-secondary); }

.lat-lightbox-img-wrap {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 280px;
  overflow: auto;
  max-height: 66vh;
  border-radius: 8px;
  border: 1px solid var(--card-stroke);
  background:
    repeating-conic-gradient(var(--subtle-secondary) 0% 25%, transparent 0% 50%)
    0 0 / 20px 20px;
}

.lat-lightbox-img {
  display: block;
  max-width: 100%;
  height: auto;
  margin: 0 auto;
  animation: lat-img-in 0.2s ease-out;
}
@keyframes lat-img-in { from { opacity: 0; } to { opacity: 1; } }

.lat-img-overlay {
  position: absolute;
  inset: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 14px;
  padding: 24px;
  background: var(--card-bg, #202020);
  color: var(--text-secondary);
  text-align: center;
}
.lat-img-overlay p { margin: 0; font-size: 13.5px; line-height: 1.65; max-width: 460px; }
.lat-img-error-glyph { font-family: 'WinUIOnWebIcons'; font-size: 30px; color: var(--text-tertiary); }
.lat-img-error-actions { display: flex; align-items: center; flex-wrap: wrap; justify-content: center; gap: 14px; margin-top: 4px; }
.lat-repo-link {
  color: var(--accent-text-fill-color-primary, var(--accent-base));
  font-size: 13px;
  text-decoration: none;
  padding: 6px 8px;
  border-radius: 4px;
}
.lat-repo-link:hover { text-decoration: underline; }

@media (max-width: 640px) {
  .lat-dialog-content { width: 84vw; min-width: 0; }
  .lat-card { padding: 12px 14px; }
}

@media (prefers-reduced-motion: reduce) {
  .lat-refresh-glyph.spinning, .lat-lightbox-img { animation: none; }
}
</style>
