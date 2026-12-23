<template>
  <WinScrollViewer class="site-page-scroll" VerticalScrollBarVisibility="Auto" VerticalScrollMode="Auto">
    <div class="site-page-inner rank-page">
      <header class="site-page-header rank-header">
        <h1>{{ t('rank.title') }}</h1>
        <p>{{ t('ranking.hero-desc') }}</p>
      </header>

      <!-- 上传说明（紧凑可关闭） -->
      <div v-if="showInfo" class="rank-info-banner">
        <div class="rank-info-icon" aria-hidden="true">
          <svg width="18" height="18" viewBox="0 0 20 20" fill="none">
            <circle cx="10" cy="10" r="7.5" stroke="currentColor" stroke-width="1.4"/>
            <path d="M10 9v5M10 6.2v.2" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/>
          </svg>
        </div>
        <div class="rank-info-text">
          <strong>{{ t('rank.info-title') }}</strong>
          <span>{{ t('rank.info-message') }}</span>
        </div>
        <button type="button" class="rank-info-close" :aria-label="t('rank.close')" @click="showInfo = false">
          <svg width="12" height="12" viewBox="0 0 16 16" fill="none" aria-hidden="true">
            <path d="M4 4l8 8M12 4l-8 8" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/>
          </svg>
        </button>
      </div>

      <!-- 控制栏 -->
      <section class="site-card rank-toolbar">
        <div class="rank-sort-row" role="tablist" :aria-label="t('ranking.sort-label')">
          <button
            v-for="opt in sortOptions"
            :key="opt.value"
            type="button"
            role="tab"
            class="rank-sort-pill"
            :class="{ active: sort === opt.value }"
            :aria-selected="sort === opt.value"
            @click="selectSort(opt.value)">{{ opt.label }}</button>
        </div>

        <div class="rank-tools-row">
          <div class="rank-search-wrap">
            <svg class="rank-search-icon" width="15" height="15" viewBox="0 0 16 16" fill="none" aria-hidden="true">
              <circle cx="7" cy="7" r="4.6" stroke="currentColor" stroke-width="1.4"/>
              <path d="M10.5 10.5L14 14" stroke="currentColor" stroke-width="1.4" stroke-linecap="round"/>
            </svg>
            <input
              v-model="query"
              type="search"
              class="rank-search-input"
              :placeholder="t('rank.search-placeholder')"
              :aria-label="t('rank.search-placeholder')" />
            <button
              v-if="query"
              type="button"
              class="rank-search-clear"
              :aria-label="t('rank.close')"
              @click="query = ''">
              <svg width="11" height="11" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                <path d="M4 4l8 8M12 4l-8 8" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/>
              </svg>
            </button>
          </div>

          <button type="button" class="rank-refresh-btn" :disabled="refreshing" @click="refresh">
            <svg class="rank-refresh-icon" :class="{ spinning: refreshing }" width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true">
              <path d="M13.2 8a5.2 5.2 0 1 1-1.5-3.7M13.4 2.4v2.6h-2.6" stroke="currentColor" stroke-width="1.4" stroke-linecap="round" stroke-linejoin="round"/>
            </svg>
            <span>{{ t('rank.refresh') }}</span>
          </button>

          <div class="rank-page-size">
            <select v-model.number="pageSize" class="rank-select" :aria-label="t('ranking.perPage')">
              <option :value="30">30 {{ t('ranking.perPage') }}</option>
              <option :value="50">50 {{ t('ranking.perPage') }}</option>
              <option :value="100">100 {{ t('ranking.perPage') }}</option>
            </select>
          </div>
        </div>

        <div class="rank-status-row">
          <span class="rank-range">{{ rangeText }}</span>
          <span v-if="pageSize !== 30 && totalPages > 1" class="rank-page-of">
            {{ t('ranking.pageOf', { page: page, total: totalPages }) }}
          </span>
        </div>
      </section>

      <!-- 加载 / 错误 -->
      <div v-if="loading" class="rank-state">
        <WinProgressRing Width="36" Height="36" IsActive="True" />
        <p class="rank-state-text">{{ t('rank.loading') }}</p>
      </div>
      <div v-else-if="error" class="rank-state site-card">
        <p class="rank-state-error">{{ error }}</p>
        <WinButton Style="AccentButtonStyle" :Content="t('rank.retry')" @Click="refresh" />
      </div>

      <template v-else>
        <p v-if="allRows.length === 0" class="rank-empty site-card">{{ t('rank.empty') }}</p>

        <template v-else>
          <!-- 桌面表头（与行内网格严格对齐） -->
          <div class="rank-grid-head" aria-hidden="true">
            <span>{{ isZh ? '排名' : 'Rank' }}</span>
            <span>{{ isZh ? '用户与硬件配置' : 'User & Hardware' }}</span>
            <span class="num">{{ isZh ? '游戏' : 'Game' }}</span>
            <span class="num">{{ isZh ? '办公' : 'Office' }}</span>
          </div>

          <div ref="listEl" :key="page + '-' + sort" class="site-card rank-list">
            <div
              v-for="row in pagedRows"
              :key="row.entry.id || (row.rank + '-' + row.entry.author)"
              class="rank-row"
              role="button"
              tabindex="0"
              :aria-label="`#${row.rank} ${row.entry.author} ${row.entry.cpuName}`"
              @click="openDetail(row.entry)"
              @keydown.enter.prevent="openDetail(row.entry)"
              @keydown.space.prevent="openDetail(row.entry)">
              <div class="rank-medal-col">
                <span class="rank-medal" :class="medalClass(row.rank)">{{ row.rank }}</span>
              </div>

              <div class="rank-main">
                <div class="rank-author-line">
                  <span class="rank-author">@{{ row.entry.author }}</span>
                  <span v-if="row.rank <= 3" class="rank-top-badge" :class="'rank-top-' + row.rank">{{ t('ranking.top3') }}</span>
                </div>
                <div class="rank-hw">
                  <span class="hw-cpu">{{ row.entry.cpuName || '—' }}</span>
                  <template v-if="row.entry.gpuName">
                    <span class="rank-sep">·</span>
                    <span class="hw-gpu">{{ row.entry.gpuName }}</span>
                  </template>
                </div>
                <div class="rank-chips">
                  <span class="rank-chip" :class="{ highlight: sort === 'cpu' }">
                    <span class="chip-k">CPU</span><span class="chip-v">{{ fmtScore(row.entry.cpuMultiCoreScore) }}</span>
                  </span>
                  <span class="rank-chip" :class="{ highlight: sort === 'gpu' }">
                    <span class="chip-k">GPU</span><span class="chip-v">{{ fmtScore(row.entry.gpuRenderScore) }}</span>
                  </span>
                  <span class="rank-chip" :class="{ highlight: false }">
                    <span class="chip-k">{{ t('rank.detail.memory') }}</span><span class="chip-v">{{ fmtScore(row.entry.memoryCapacityScore) }}</span>
                  </span>
                  <span class="rank-chip" :class="{ highlight: sort === 'disk' }">
                    <span class="chip-k">{{ t('rank.detail.disk') }}</span><span class="chip-v">{{ fmtScore(row.entry.diskSeqReadScore) }}</span>
                  </span>
                  <span class="rank-chip" :class="{ highlight: sort === 'browser' }">
                    <span class="chip-k">{{ t('rank.detail.browser') }}</span><span class="chip-v">{{ fmtScore(row.entry.browserTotalScore) }}</span>
                  </span>
                </div>
              </div>

              <div class="rank-col-score">
                <span class="score-main" :class="{ accent: sort === 'gaming' }">{{ fmtScore(row.entry.gamingScore) }}</span>
                <span class="grade-pill" :class="'grade-' + gradeKey(row.entry.gamingGrade)">{{ row.entry.gamingGrade || '—' }}</span>
              </div>

              <div class="rank-col-score">
                <span class="score-main" :class="{ accent: sort === 'office' }">{{ fmtScore(row.entry.officeScore) }}</span>
                <span class="grade-pill" :class="'grade-' + gradeKey(row.entry.officeGrade)">{{ row.entry.officeGrade || '—' }}</span>
              </div>
            </div>
          </div>

          <!-- 分页栏 -->
          <div v-if="totalPages > 1" class="rank-pagination">
            <button
              type="button"
              class="rank-page-btn nav"
              :disabled="page <= 1"
              :aria-label="t('rank.prev')"
              @click="goPage(page - 1)">
              <svg width="13" height="13" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                <path d="M10 3.5L5.5 8l4.5 4.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
              </svg>
              <span>{{ t('rank.prev') }}</span>
            </button>

            <template v-for="(item, idx) in pageTokens" :key="idx">
              <span v-if="item === '…'" class="rank-page-ellipsis">…</span>
              <button
                v-else
                type="button"
                class="rank-page-btn"
                :class="{ active: item === page }"
                :aria-current="item === page ? 'page' : undefined"
                @click="goPage(item)">{{ item }}</button>
            </template>

            <button
              type="button"
              class="rank-page-btn nav"
              :disabled="page >= totalPages"
              :aria-label="t('rank.next')"
              @click="goPage(page + 1)">
              <span>{{ t('rank.next') }}</span>
              <svg width="13" height="13" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                <path d="M6 3.5L10.5 8 6 12.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
              </svg>
            </button>
          </div>

          <p class="rank-footnote">{{ t('ranking.score-note') }}</p>
        </template>
      </template>

      <SiteFooter />
    </div>
  </WinScrollViewer>

  <!-- 报告详情弹层 -->
  <WinContentDialog
    v-model:IsOpen="dialogOpen"
    :Title="'@' + (active?.author ?? '') + ' ' + t('rank.report-title')"
    :CloseButtonText="t('rank.close')">
    <div v-if="active" class="rank-detail">
      <div v-if="detailLoading" class="rank-detail-status">
        <WinProgressRing Width="14" Height="14" IsActive="True" />
        <span>{{ t('rank.detail-loading') }}</span>
      </div>
      <div v-else-if="detailFailed" class="rank-detail-status rank-detail-status-error">
        <span>{{ t('rank.detail-load-failed') }}</span>
        <WinButton :Content="t('rank.retry')" @Click="retryDetail" />
      </div>
      <div class="rank-detail-grid">
        <span class="rank-detail-label">{{ t('rank.detail.cpu') }}</span>
        <span class="rank-detail-value">{{ active.cpuName || '—' }}</span>
        <span class="rank-detail-label">{{ t('rank.detail.gpu') }}</span>
        <span class="rank-detail-value">{{ active.gpuName || '—' }}</span>
        <span class="rank-detail-label">{{ t('rank.detail.motherboard') }}</span>
        <span class="rank-detail-value">{{ active.motherboardName || '—' }}</span>
        <span class="rank-detail-label">{{ t('rank.detail.memory') }}</span>
        <span class="rank-detail-value">{{ active.memoryInfo || '—' }}</span>
        <span class="rank-detail-label">{{ t('rank.detail.disk') }}</span>
        <span class="rank-detail-value">{{ active.diskInfo || '—' }}</span>
        <span class="rank-detail-label">{{ t('rank.detail.os') }}</span>
        <span class="rank-detail-value">{{ active.osName || '—' }}</span>
      </div>
      <div class="rank-detail-scores">
        <div class="rank-detail-score">
          <div class="detail-score-num">{{ fmtScore(active.gamingScore) }}</div>
          <div class="detail-score-label">{{ t('rank.game') }} · {{ active.gamingGrade || '—' }}</div>
        </div>
        <div class="rank-detail-score">
          <div class="detail-score-num">{{ fmtScore(active.officeScore) }}</div>
          <div class="detail-score-label">{{ t('rank.office') }} · {{ active.officeGrade || '—' }}</div>
        </div>
      </div>
      <table class="rank-detail-table">
        <tbody>
          <tr>
            <td>{{ t('rank.detail.cpu-single') }}</td>
            <td class="num">{{ fmtScore(active.cpuSingleCoreScore) }}</td>
            <td>{{ t('rank.detail.cpu-multi') }}</td>
            <td class="num">{{ fmtScore(active.cpuMultiCoreScore) }}</td>
          </tr>
          <tr>
            <td>{{ t('rank.detail.gpu-render') }}</td>
            <td class="num">{{ fmtScore(active.gpuRenderScore) }}</td>
            <td>{{ t('rank.detail.memory-cap') }}</td>
            <td class="num">{{ fmtScore(active.memoryCapacityScore) }}</td>
          </tr>
          <tr>
            <td>{{ t('rank.detail.disk-read') }}</td>
            <td class="num">{{ fmtScore(active.diskSeqReadScore) }}</td>
            <td>{{ t('rank.detail.disk-write') }}</td>
            <td class="num">{{ fmtScore(active.diskSeqWriteScore) }}</td>
          </tr>
          <tr>
            <td>{{ t('rank.detail.disk-4k-read') }}</td>
            <td class="num">{{ fmtScore(active.disk4KReadScore) }}</td>
            <td>{{ t('rank.detail.disk-4k-write') }}</td>
            <td class="num">{{ fmtScore(active.disk4KWriteScore) }}</td>
          </tr>
          <tr>
            <td>{{ t('rank.detail.browser') }}</td>
            <td class="num" colspan="3">{{ fmtScore(active.browserTotalScore) }}</td>
          </tr>
        </tbody>
      </table>
      <p class="rank-detail-time">{{ t('rank.detail.submitted') }}：{{ formatTime(active.submittedAt) }}</p>
    </div>
  </WinContentDialog>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import WinScrollViewer from '../../components/WinScrollViewer.vue'
import WinButton from '../../components/WinButton.vue'
import WinContentDialog from '../../components/WinContentDialog.vue'
import WinProgressRing from '../../components/WinProgressRing.vue'
import SiteFooter from '../components/SiteFooter.vue'
import { useSiteI18n } from '../i18n'
import {
  SORT_META,
  buildLeaderboard,
  fetchReportDetail,
  getCachedReportDetail,
  getLeaderboardData,
  hasHardwareDetails,
  invalidateBenchmarkCache,
  type LeaderboardData,
  type LeaderboardRankEntry,
  type SortKey
} from '../services/benchmarkData'

const { t, isZh } = useSiteI18n()

const sortOptions = computed(() =>
  SORT_META.map(m => ({ value: m.key as SortKey, label: t(m.labelKey) }))
)

const sort = ref<SortKey>('gaming')
const query = ref('')
const debouncedQuery = ref('')
const page = ref(1)
const pageSize = ref(30)
const showInfo = ref(true)
const refreshing = ref(false)
const listEl = ref<HTMLElement | null>(null)

const loading = ref(true)
const error = ref('')
const active = ref<LeaderboardRankEntry | null>(null)
const detailLoading = ref(false)
const detailFailed = ref(false)
const dialogOpen = computed({
  get: () => active.value !== null,
  set: (v) => { if (!v) active.value = null }
})

const memoryLeaderboard = ref<LeaderboardData | null>(null)

let searchTimer: ReturnType<typeof setTimeout> | null = null
watch(query, (val) => {
  if (searchTimer) clearTimeout(searchTimer)
  searchTimer = setTimeout(() => {
    debouncedQuery.value = val
    page.value = 1
  }, 200)
})

watch([sort, pageSize], () => {
  page.value = 1
})

// 页码超出总页数（例如搜索命中变少）时自动收拢
const allRows = computed(() => {
  if (!memoryLeaderboard.value) return []
  return buildLeaderboard(memoryLeaderboard.value, sort.value, debouncedQuery.value)
})

const totalPages = computed(() => Math.max(1, Math.ceil(allRows.value.length / pageSize.value)))
const currentPage = computed(() => Math.min(Math.max(1, page.value), totalPages.value))

const pagedRows = computed(() => {
  const start = (currentPage.value - 1) * pageSize.value
  return allRows.value.slice(start, start + pageSize.value)
})

const rangeText = computed(() => {
  const total = allRows.value.length
  if (!total) return `0 ${t('rank.entries')}`
  const start = (currentPage.value - 1) * pageSize.value + 1
  const end = Math.min(total, start + pagedRows.value.length - 1)
  return t('ranking.range', { start: start.toLocaleString(), end: end.toLocaleString(), total: total.toLocaleString() })
})

const pageTokens = computed<(number | '…')[]>(() => {
  const total = totalPages.value
  const cur = currentPage.value
  if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1)
  const tokens: (number | '…')[] = [1]
  if (cur > 4) tokens.push('…')
  const start = Math.max(2, cur - 1)
  const end = Math.min(total - 1, cur + 1)
  for (let i = start; i <= end; i++) tokens.push(i)
  if (cur < total - 3) tokens.push('…')
  tokens.push(total)
  return tokens
})

function selectSort(key: SortKey) {
  sort.value = key
}

function goPage(p: number) {
  const next = Math.min(Math.max(1, p), totalPages.value)
  if (next === currentPage.value) return
  page.value = next
  const prefersReduced = typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
  requestAnimationFrame(() => {
    listEl.value?.scrollIntoView({ block: 'start', behavior: prefersReduced ? 'auto' : 'smooth' })
  })
}

function fmtScore(val: unknown): string {
  const n = Number(val)
  if (!Number.isFinite(n)) return '—'
  return Math.round(n).toLocaleString('en-US')
}

function gradeKey(g: unknown): string {
  const s = String(g || '').trim().toUpperCase()
  if (s === 'S' || s === 'A' || s === 'B' || s === 'C') return s
  return 'D'
}

function medalClass(rank: number): string {
  if (rank === 1) return 'rank-medal-1'
  if (rank === 2) return 'rank-medal-2'
  if (rank === 3) return 'rank-medal-3'
  return ''
}

function formatTime(value: string | undefined): string {
  if (!value) return '—'
  const d = new Date(value)
  if (Number.isNaN(d.getTime())) return value
  return d.toLocaleString(isZh.value ? 'zh-CN' : 'en-US')
}

function openDetail(entry: LeaderboardRankEntry) {
  const cached = getCachedReportDetail(entry)
  active.value = cached ?? entry
  detailLoading.value = false
  detailFailed.value = false
  if (cached || hasHardwareDetails(entry)) return
  if (!entry.detailsPath) return
  detailLoading.value = true
  void loadDetail(entry)
}

async function loadDetail(entry: LeaderboardRankEntry) {
  const detail = await fetchReportDetail(entry)
  if (active.value?.id !== entry.id) return
  detailLoading.value = false
  if (detail) {
    active.value = detail
  } else {
    detailFailed.value = true
  }
}

function retryDetail() {
  if (!active.value || detailLoading.value) return
  detailFailed.value = false
  detailLoading.value = true
  void loadDetail(active.value)
}

async function refresh() {
  if (refreshing.value) return
  refreshing.value = true
  error.value = ''
  try {
    invalidateBenchmarkCache()
    const data = await getLeaderboardData(true)
    memoryLeaderboard.value = data
    page.value = 1
  } catch (err) {
    error.value = err instanceof Error ? err.message : String(err)
  } finally {
    refreshing.value = false
  }
}

onMounted(async () => {
  loading.value = true
  error.value = ''
  try {
    const data = await getLeaderboardData(false)
    memoryLeaderboard.value = data
  } catch (err) {
    error.value = err instanceof Error ? err.message : String(err)
  } finally {
    loading.value = false
  }
})

function onGlobalKeydown(e: KeyboardEvent) {
  if (e.key === 'Escape' && active.value) {
    active.value = null
  }
}

onMounted(() => {
  window.addEventListener('keydown', onGlobalKeydown)
})

onBeforeUnmount(() => {
  if (searchTimer) clearTimeout(searchTimer)
  window.removeEventListener('keydown', onGlobalKeydown)
})
</script>

<style scoped>
.rank-page {
  padding-bottom: 28px;
}

.rank-header {
  margin-bottom: 18px;
}

.rank-info-banner {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  padding: 14px 16px;
  margin-bottom: 16px;
  border-radius: 8px;
  background: var(--accent-light-fill, rgba(0, 120, 212, 0.08));
  border: 1px solid color-mix(in srgb, var(--accent-base, #0078d4) 24%, transparent);
}

.rank-info-icon {
  color: var(--accent-base, #0078d4);
  flex-shrink: 0;
  margin-top: 1px;
}

.rank-info-text {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 3px;
  font-size: 13px;
  line-height: 1.55;
}

.rank-info-text strong {
  font-size: 13.5px;
  font-weight: 600;
  color: var(--text-primary);
}

.rank-info-text span {
  color: var(--text-secondary);
}

.rank-info-close {
  width: 26px;
  height: 26px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: var(--text-tertiary);
  cursor: pointer;
}

.rank-info-close:hover {
  background: rgba(0, 120, 212, 0.1);
  color: var(--text-primary);
}

.rank-toolbar {
  padding: 14px 16px;
  margin-bottom: 14px;
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.rank-sort-row {
  display: flex;
  align-items: center;
  gap: 6px;
  overflow-x: auto;
  padding-bottom: 2px;
  scrollbar-width: thin;
}

.rank-sort-pill {
  flex-shrink: 0;
  height: 32px;
  padding: 0 14px;
  border: 1px solid transparent;
  border-radius: 999px;
  background: transparent;
  color: var(--text-secondary);
  font-family: inherit;
  font-size: 13px;
  font-weight: 500;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 0.15s ease, color 0.15s ease, border-color 0.15s ease;
}

.rank-sort-pill:hover {
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.09));
  color: var(--text-primary);
}

.rank-sort-pill.active {
  background: var(--accent-base, #0078d4);
  color: var(--accent-text, #fff);
  font-weight: 600;
}

.rank-tools-row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px;
}

.rank-search-wrap {
  position: relative;
  flex: 1 1 240px;
  max-width: 380px;
  display: flex;
  align-items: center;
}

.rank-search-icon {
  position: absolute;
  left: 11px;
  color: var(--text-tertiary);
  pointer-events: none;
}

.rank-search-input {
  width: 100%;
  height: 34px;
  padding: 0 32px 0 34px;
  border-radius: 6px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.28));
  border-bottom-color: rgba(128, 128, 128, 0.45);
  background: var(--ctrl-fill-default, rgba(255, 255, 255, 0.6));
  color: var(--text-primary);
  font-family: inherit;
  font-size: 13px;
  outline: none;
  transition: border-color 0.15s ease, box-shadow 0.15s ease;
}

.rank-search-input:focus {
  border-color: var(--accent-base, #0078d4);
  border-bottom-width: 2px;
}

.rank-search-input::-webkit-search-cancel-button {
  display: none;
}

.rank-search-clear {
  position: absolute;
  right: 6px;
  width: 22px;
  height: 22px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 4px;
  background: transparent;
  color: var(--text-tertiary);
  cursor: pointer;
}

.rank-search-clear:hover {
  background: var(--subtle-tertiary, rgba(128, 128, 128, 0.14));
}

.rank-refresh-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 34px;
  padding: 0 14px;
  border-radius: 6px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.25));
  background: var(--ctrl-fill-default, rgba(255, 255, 255, 0.6));
  color: var(--text-primary);
  font-family: inherit;
  font-size: 13px;
  cursor: pointer;
  transition: background-color 0.15s ease;
}

.rank-refresh-btn:hover {
  background: var(--subtle-tertiary, rgba(128, 128, 128, 0.1));
}

.rank-refresh-btn:disabled {
  opacity: 0.6;
  cursor: default;
}

.rank-refresh-icon.spinning {
  animation: rank-spin 0.8s linear infinite;
}

@keyframes rank-spin {
  to { transform: rotate(360deg); }
}

.rank-page-size {
  margin-left: auto;
}

.rank-select {
  height: 34px;
  padding: 0 10px;
  border-radius: 6px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.25));
  background: var(--ctrl-fill-default, rgba(255, 255, 255, 0.6));
  color: var(--text-primary);
  font-family: inherit;
  font-size: 12.5px;
  cursor: pointer;
  outline: none;
}

.rank-status-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  font-size: 12px;
  color: var(--text-tertiary);
  font-variant-numeric: tabular-nums;
}

.rank-grid-head {
  display: grid;
  grid-template-columns: 76px minmax(0, 1fr) 108px 108px;
  gap: 14px;
  padding: 6px 22px 8px;
  font-size: 12px;
  font-weight: 600;
  color: var(--text-tertiary);
}

.rank-grid-head .num {
  text-align: right;
}

.rank-list {
  padding: 4px 0;
  overflow: hidden;
  animation: rank-fade-in 0.18s ease-out;
  scroll-margin-top: 76px;
}

@keyframes rank-fade-in {
  from { opacity: 0.4; }
  to { opacity: 1; }
}

.rank-row {
  display: grid;
  grid-template-columns: 76px minmax(0, 1fr) 108px 108px;
  align-items: center;
  gap: 14px;
  padding: 14px 22px;
  cursor: pointer;
  border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.12));
  transition: background-color 0.12s ease;
  outline: none;
}

.rank-row:last-child {
  border-bottom: 0;
}

.rank-row:hover {
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.055));
}

.rank-row:focus-visible {
  box-shadow: inset 0 0 0 2px var(--accent-base, #0078d4);
}

.rank-medal-col {
  display: flex;
  align-items: center;
}

.rank-medal {
  width: 36px;
  height: 36px;
  display: inline-grid;
  place-items: center;
  border-radius: 50%;
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.08));
  color: var(--text-secondary);
  font-size: 14px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.rank-medal-1 {
  background: linear-gradient(135deg, #f6d365, #d89a1d);
  color: #4a2f00;
  box-shadow: 0 2px 8px rgba(216, 154, 29, 0.28);
}

.rank-medal-2 {
  background: linear-gradient(135deg, #e8ecf2, #b5c0ce);
  color: #2e3a48;
  box-shadow: 0 2px 8px rgba(130, 145, 165, 0.24);
}

.rank-medal-3 {
  background: linear-gradient(135deg, #e8b48c, #b66b3e);
  color: #3d1e08;
  box-shadow: 0 2px 8px rgba(182, 107, 62, 0.24);
}

.rank-main {
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 5px;
}

.rank-author-line {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.rank-author {
  font-size: 14px;
  font-weight: 600;
  color: var(--text-primary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.rank-top-badge {
  font-size: 10.5px;
  padding: 1px 7px;
  border-radius: 999px;
  font-weight: 600;
  line-height: 16px;
}

.rank-top-1 { background: rgba(216, 154, 29, 0.14); color: #8c5d00; }
.rank-top-2 { background: rgba(110, 128, 150, 0.14); color: #546577; }
.rank-top-3 { background: rgba(182, 107, 62, 0.14); color: #8d4b22; }

.rank-hw {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  font-size: 12.5px;
  color: var(--text-secondary);
  min-width: 0;
}

.hw-cpu {
  font-weight: 500;
  color: var(--text-primary);
}

.rank-sep {
  color: var(--text-tertiary);
}

.rank-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  margin-top: 2px;
}

.rank-chip {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 2px 7px;
  border-radius: 5px;
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.065));
  border: 1px solid transparent;
  font-size: 11px;
  font-variant-numeric: tabular-nums;
  line-height: 16px;
}

.rank-chip.highlight {
  background: var(--accent-light-fill, rgba(0, 120, 212, 0.1));
  border-color: color-mix(in srgb, var(--accent-base, #0078d4) 28%, transparent);
}

.chip-k {
  color: var(--text-tertiary);
}

.chip-v {
  color: var(--text-primary);
  font-weight: 600;
}

.rank-chip.highlight .chip-v {
  color: var(--accent-base, #0078d4);
}

.rank-col-score {
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: 4px;
}

.score-main {
  font-size: 20px;
  font-weight: 700;
  line-height: 24px;
  color: var(--text-primary);
  font-variant-numeric: tabular-nums;
  letter-spacing: -0.02em;
}

.score-main.accent {
  color: var(--accent-base, #0078d4);
}

.grade-pill {
  min-width: 22px;
  padding: 0 6px;
  border-radius: 4px;
  text-align: center;
  font-size: 10.5px;
  font-weight: 700;
  line-height: 17px;
}

.grade-S { background: rgba(196, 43, 28, 0.13); color: #b42318; }
.grade-A { background: rgba(0, 120, 212, 0.13); color: #0067b8; }
.grade-B { background: rgba(16, 124, 16, 0.13); color: #107c10; }
.grade-C { background: rgba(157, 93, 0, 0.14); color: #8a5a00; }
.grade-D { background: rgba(128, 128, 128, 0.15); color: var(--text-secondary); }

.rank-pagination {
  display: flex;
  align-items: center;
  justify-content: center;
  flex-wrap: wrap;
  gap: 6px;
  margin-top: 18px;
}

.rank-page-btn {
  min-width: 34px;
  height: 34px;
  padding: 0 10px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 5px;
  border-radius: 6px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.22));
  background: var(--card-background, rgba(255, 255, 255, 0.6));
  color: var(--text-primary);
  font-family: inherit;
  font-size: 13px;
  font-variant-numeric: tabular-nums;
  cursor: pointer;
  transition: background-color 0.15s ease, border-color 0.15s ease;
}

.rank-page-btn:hover:not(:disabled):not(.active) {
  background: var(--subtle-tertiary, rgba(128, 128, 128, 0.1));
}

.rank-page-btn.active {
  background: var(--accent-base, #0078d4);
  border-color: var(--accent-base, #0078d4);
  color: var(--accent-text, #fff);
  font-weight: 600;
}

.rank-page-btn:disabled {
  opacity: 0.42;
  cursor: default;
}

.rank-page-ellipsis {
  color: var(--text-tertiary);
  padding: 0 4px;
  font-size: 13px;
}

.rank-footnote {
  margin: 14px 4px 0;
  text-align: center;
  font-size: 12px;
  color: var(--text-tertiary);
}

.rank-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 14px;
  padding: 64px 24px;
  color: var(--text-secondary);
}

.rank-state-text {
  margin: 0;
  font-size: 13.5px;
}

.rank-state-error {
  margin: 0;
  font-size: 13.5px;
  color: #c42b1c;
  text-align: center;
  word-break: break-word;
}

.rank-empty {
  padding: 44px 24px;
  text-align: center;
  color: var(--text-secondary);
  font-size: 14px;
}

/* 详情弹窗 */
.rank-detail {
  width: min(560px, 100%);
  min-width: 0;
  box-sizing: border-box;
  display: flex;
  flex-direction: column;
  gap: 14px;
}

.rank-detail-status {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 12.5px;
  color: var(--text-secondary);
}

.rank-detail-status-error {
  color: #c42b1c;
}

.rank-detail-grid {
  display: grid;
  grid-template-columns: 72px 1fr;
  gap: 8px 14px;
  font-size: 13px;
}

.rank-detail-label {
  color: var(--text-tertiary);
}

.rank-detail-value {
  color: var(--text-primary);
  word-break: break-word;
}

.rank-detail-scores {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 12px;
}

.rank-detail-score {
  padding: 12px;
  border-radius: 8px;
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.07));
  text-align: center;
}

.detail-score-num {
  font-size: 24px;
  font-weight: 700;
  color: var(--accent-base, #0078d4);
  font-variant-numeric: tabular-nums;
}

.detail-score-label {
  font-size: 12px;
  color: var(--text-secondary);
  margin-top: 2px;
}

.rank-detail-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 12.5px;
}

.rank-detail-table td {
  padding: 7px 8px;
  border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.12));
  color: var(--text-secondary);
}

.rank-detail-table td:nth-child(odd) {
  color: var(--text-primary);
  font-weight: 500;
}

.rank-detail-table .num {
  font-variant-numeric: tabular-nums;
  text-align: right;
}

.rank-detail-time {
  margin: 0;
  font-size: 11.5px;
  color: var(--text-tertiary);
  text-align: right;
}

@media (max-width: 860px) {
  .rank-grid-head {
    display: none;
  }

  .rank-row {
    display: flex;
    flex-wrap: wrap;
    align-items: flex-start;
    gap: 10px 12px;
    padding: 14px 16px;
  }

  .rank-medal-col { flex: 0 0 36px; }
  .rank-medal { width: 34px; height: 34px; font-size: 13px; }
  .rank-main { flex: 1 1 calc(100% - 52px); min-width: 0; }
  .rank-col-score {
    flex: 1 1 120px;
    flex-direction: row;
    align-items: baseline;
    justify-content: flex-start;
    gap: 8px;
    padding-left: 48px;
  }
  .score-main { font-size: 18px; }
  .rank-page-btn.nav span {
    display: none;
  }
  .rank-page-btn.nav {
    min-width: 34px;
    padding: 0 8px;
  }
  .rank-page-size {
    margin-left: 0;
  }
}

@media (max-width: 640px) {
  .rank-detail-grid {
    grid-template-columns: max-content minmax(0, 1fr);
    gap: 7px 10px;
    font-size: 12px;
  }
  .rank-detail-table,
  .rank-detail-table tbody {
    display: block;
  }
  .rank-detail-table tr {
    display: grid;
    grid-template-columns: minmax(0, 1fr) auto;
    border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.12));
  }
  .rank-detail-table td {
    display: block;
    padding: 6px 4px;
    border-bottom: 0;
  }
  .rank-detail-table td[colspan] {
    grid-column: 2;
  }
  .rank-detail-time {
    text-align: left;
  }
}

@media (prefers-reduced-motion: reduce) {
  .rank-list {
    animation: none;
  }
  .rank-refresh-icon.spinning {
    animation: none;
  }
}
</style>
