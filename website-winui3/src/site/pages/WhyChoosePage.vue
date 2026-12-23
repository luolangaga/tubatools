<template>
  <WinScrollViewer class="site-page-scroll" VerticalScrollBarVisibility="Auto" VerticalScrollMode="Auto">
    <div class="site-page-inner why-page">
      <header class="site-page-header" v-reveal>
        <span class="why-eyebrow">{{ t('nav.why') }}</span>
        <h1>{{ t('why.title') }}</h1>
        <p>{{ t('why.subtitle') }}</p>
      </header>

      <section class="why-table-section">
        <div class="why-section-intro" v-reveal>
          <h2 class="why-h2">{{ t('why.table.title') }}</h2>
          <p>{{ t('why.table.subtitle') }}</p>
        </div>
        <div class="site-card why-table-card" v-reveal>
          <table class="why-table">
            <thead>
              <tr>
                <th scope="col">{{ t('why.table.dimension') }}</th>
                <th scope="col" class="why-col-ce">
                  <span class="why-col-ce-badge">{{ t('why.table.ce') }}</span>
                </th>
                <th scope="col">{{ t('why.table.legacy') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in rows" :key="row.labelKey">
                <th scope="row">{{ t(row.labelKey) }}</th>
                <td class="why-ce-cell">
                  <span class="why-icon-cell why-check site-icon" aria-hidden="true">&#xE73E;</span>
                  <span>{{ t(row.ceKey) }}</span>
                </td>
                <td class="why-legacy-cell">
                  <span class="why-icon-cell why-cross site-icon" aria-hidden="true">&#xE711;</span>
                  <span>{{ t(row.legacyKey) }}</span>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <!-- 界面与生态细节对比（双卡片文本对照） -->
      <section class="why-details-grid">
        <article v-for="(detail, i) in detailCards" :key="detail.titleKey" v-reveal="i" class="site-card why-detail-card">
          <h3>{{ t(detail.titleKey) }}</h3>
          <div class="why-detail-cols">
            <div class="why-detail-col why-detail-ce">
              <span class="why-detail-label">{{ t('why.table.ce') }}</span>
              <ul>
                <li v-for="item in detail.winItems" :key="item">
                  <span class="site-icon why-dot-ok" aria-hidden="true">&#xE73E;</span>
                  <span>{{ item }}</span>
                </li>
              </ul>
            </div>
            <div class="why-detail-col">
              <span class="why-detail-label">{{ t('why.table.legacy') }}</span>
              <ul>
                <li v-for="item in detail.legacyItems" :key="item">
                  <span class="site-icon why-dot-mid" aria-hidden="true">&#xE711;</span>
                  <span>{{ item }}</span>
                </li>
              </ul>
            </div>
          </div>
        </article>
      </section>

      <section class="why-shots">
        <div class="why-section-intro" v-reveal>
          <h2 class="why-h2">{{ t('why.shots.title') }}</h2>
        </div>
        <div class="why-shot-grid">
          <figure class="site-card why-shot" v-reveal>
            <img
              src="/screenshots/home.webp"
              width="1920"
              height="1136"
              :alt="t('why.shots.ce')"
              loading="lazy"
              decoding="async" />
            <figcaption>
              <span class="why-shot-tag why-shot-tag-ce">CE</span>
              {{ t('why.shots.ce') }}
            </figcaption>
          </figure>
          <figure class="site-card why-shot" v-reveal>
            <img
              src="/comparison/legacy-ui.webp"
              width="1600"
              height="938"
              :alt="t('why.shots.legacy')"
              loading="lazy"
              decoding="async" />
            <figcaption>
              <span class="why-shot-tag">Legacy</span>
              {{ t('why.shots.legacy') }}
            </figcaption>
          </figure>
        </div>
      </section>

      <section class="site-card why-summary" v-reveal>
        <div>
          <h2>{{ t('why.summary.title') }}</h2>
          <p>{{ t('why.summary.text') }}</p>
        </div>
        <div class="why-summary-actions">
          <button type="button" class="why-btn-accent" @click="goDownload">{{ t('why.summary.download') }}</button>
        </div>
      </section>

      <SiteFooter />
    </div>
  </WinScrollViewer>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { useRouter } from 'vue-router';
import WinScrollViewer from '../../components/WinScrollViewer.vue';
import SiteFooter from '../components/SiteFooter.vue';
import { useSiteI18n } from '../i18n';

const { t } = useSiteI18n();
const router = useRouter();

const rows = [
  { labelKey: 'why.dl.title', ceKey: 'why.row.download.ce', legacyKey: 'why.row.download.legacy' },
  { labelKey: 'why.ui.title', ceKey: 'why.row.ui.ce', legacyKey: 'why.row.ui.legacy' },
  { labelKey: 'why.tools.title', ceKey: 'why.row.tools.ce', legacyKey: 'why.row.tools.legacy' },
  { labelKey: 'why.ai.title', ceKey: 'why.row.ai.ce', legacyKey: 'why.row.ai.legacy' }
];

function splitPipe(key: string): string[] {
  return String(t(key) || '').split('|').map(s => s.trim()).filter(Boolean);
}

const detailCards = computed(() => {
  const cards = [
    { titleKey: 'why.utf8.title', winKey: 'why.utf8.winItems', legacyKey: 'why.utf8.legacyItems' },
    { titleKey: 'why.dl.title', winKey: 'why.dl.winItems', legacyKey: 'why.dl.legacyItems' }
  ];
  return cards
    .map(c => ({ titleKey: c.titleKey, winItems: splitPipe(c.winKey), legacyItems: splitPipe(c.legacyKey) }))
    .filter(c => c.winItems.length || c.legacyItems.length);
});

const goDownload = () => router.push('/download');
</script>

<style scoped>
.why-page {
  padding-bottom: 40px;
}

.why-eyebrow {
  display: inline-block;
  margin-bottom: 6px;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.06em;
  color: var(--site-accent, #0067c0);
}

.why-section-intro {
  margin-bottom: 16px;
}

.why-h2 {
  margin: 0 0 6px;
  font-size: 21px;
  font-weight: 620;
  color: var(--text-primary);
}

.why-section-intro p {
  margin: 0;
  font-size: 14px;
  line-height: 1.6;
  color: var(--text-secondary);
}

.why-table-section {
  margin-top: 8px;
}

.why-table-card {
  overflow-x: auto;
  padding: 0;
  border-radius: 12px;
}

.why-table {
  width: 100%;
  min-width: 700px;
  border-collapse: collapse;
  table-layout: fixed;
}

.why-table th,
.why-table td {
  padding: 16px 20px;
  border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.12));
  text-align: left;
  vertical-align: middle;
}

.why-table thead th {
  background: var(--subtle-secondary, rgba(127, 127, 127, 0.06));
  font-size: 12.5px;
  font-weight: 600;
  color: var(--text-secondary);
}

.why-table thead th:first-child,
.why-table tbody th {
  width: 18%;
}

.why-table thead th.why-col-ce,
.why-table tbody td.why-ce-cell {
  width: 43%;
}

.why-table tbody th {
  font-size: 14px;
  font-weight: 600;
  color: var(--text-primary);
}

.why-col-ce {
  background: color-mix(in srgb, var(--site-accent, #0067c0) 6%, transparent);
}

.why-col-ce-badge {
  display: inline-flex;
  align-items: center;
  padding: 3px 10px;
  border-radius: 999px;
  background: var(--site-accent-soft, rgba(0, 103, 192, 0.1));
  color: var(--site-accent, #0067c0);
  font-weight: 700;
}

.why-ce-cell {
  background: color-mix(in srgb, var(--site-accent, #0067c0) 4%, transparent);
  color: var(--text-primary);
  font-weight: 500;
}

.why-legacy-cell {
  color: var(--text-secondary);
}

.why-table td {
  font-size: 13.5px;
  line-height: 1.55;
}

.why-table tbody tr:last-child th,
.why-table tbody tr:last-child td {
  border-bottom: none;
}

.why-icon-cell {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 22px;
  height: 22px;
  margin-right: 9px;
  border-radius: 50%;
  font-size: 11px;
  vertical-align: middle;
}

.why-check {
  color: #107c10;
  background: rgba(16, 124, 16, 0.11);
}

html.theme-dark .why-check {
  color: #6ccb5f;
  background: rgba(108, 203, 95, 0.14);
}

.why-cross {
  color: var(--text-tertiary, var(--text-secondary));
  background: rgba(128, 128, 128, 0.1);
}

.why-details-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 18px;
  margin-top: 22px;
}

.why-detail-card {
  padding: 22px 24px;
  border-radius: 12px;
}

.why-detail-card h3 {
  margin: 0 0 16px;
  font-size: 17px;
  font-weight: 620;
  color: var(--text-primary);
}

.why-detail-cols {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.why-detail-label {
  display: inline-block;
  margin-bottom: 8px;
  font-size: 11.5px;
  font-weight: 700;
  color: var(--text-secondary);
}

.why-detail-ce .why-detail-label {
  color: var(--site-accent, #0067c0);
}

.why-detail-col ul {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 8px;
}

.why-detail-col li {
  display: flex;
  align-items: flex-start;
  gap: 7px;
  font-size: 12.5px;
  line-height: 1.5;
  color: var(--text-secondary);
}

.why-detail-ce li {
  color: var(--text-primary);
}

.why-dot-ok { font-size: 10px; margin-top: 4px; color: #107c10; }
.why-dot-mid { font-size: 9px; margin-top: 4px; color: var(--text-tertiary, var(--text-secondary)); }
html.theme-dark .why-dot-ok { color: #6ccb5f; }

.why-shots {
  margin-top: 44px;
}

.why-shot-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 18px;
}

.why-shot {
  margin: 0;
  padding: 0;
  overflow: hidden;
  border-radius: 12px;
  background: var(--card-bg);
}

.why-shot img {
  display: block;
  width: 100%;
  height: auto;
  aspect-ratio: 1920 / 1136;
  object-fit: contain;
  background: var(--subtle-secondary);
  border-bottom: 1px solid var(--stroke-divider);
}

.why-shot figcaption {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 12px 16px;
  font-size: 13px;
  color: var(--text-secondary);
}

.why-shot-tag {
  font-size: 10.5px;
  font-weight: 700;
  padding: 2px 7px;
  border-radius: 4px;
  background: var(--subtle-secondary);
  color: var(--text-secondary);
}

.why-shot-tag-ce {
  background: var(--site-accent-soft);
  color: var(--site-accent, #0067c0);
}

.why-summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 24px;
  margin-top: 44px;
  margin-bottom: 40px;
  padding: 26px 28px;
  border-radius: 12px;
  border-color: color-mix(in srgb, var(--site-accent, #0067c0) 22%, var(--stroke-divider));
  background:
    linear-gradient(110deg, color-mix(in srgb, var(--site-accent, #0067c0) 7%, transparent), transparent 65%),
    var(--card-bg);
}

.why-summary h2 {
  margin: 0 0 6px;
  font-size: 20px;
  font-weight: 620;
  color: var(--text-primary);
}

.why-summary p {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.6;
  color: var(--text-secondary);
}

.why-btn-accent {
  height: 40px;
  padding: 0 20px;
  border: none;
  border-radius: 7px;
  background: var(--accent-base, #0067c0);
  color: #fff;
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 0.15s ease;
}

.why-btn-accent:hover {
  background: color-mix(in srgb, var(--accent-base, #0067c0) 88%, #000);
}

@media (max-width: 860px) {
  .why-details-grid,
  .why-shot-grid {
    grid-template-columns: minmax(0, 1fr);
  }
  .why-summary {
    flex-direction: column;
    align-items: flex-start;
  }
}

@media (max-width: 560px) {
  .why-detail-cols {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
