<template>
  <WinScrollViewer class="site-page-scroll" VerticalScrollBarVisibility="Auto" VerticalScrollMode="Auto">
    <main class="sponsors-page">
      <section class="support-stage" aria-labelledby="sponsors-title">
        <header class="support-intro">
          <p class="support-label"><span class="support-label-dot" aria-hidden="true"></span>{{ t('sponsors.label') }}</p>
          <div class="support-hero-row">
            <div class="support-hero-text">
              <h1 id="sponsors-title">{{ t('sponsors.title') }}</h1>
              <p class="support-description">{{ t('sponsors.desc') }}</p>
            </div>
            <dl class="support-totals">
              <div class="total-item">
                <dt>{{ t('sponsors.total-amount') }}</dt>
                <dd><small>¥</small>{{ totalAmount.toFixed(2) }}</dd>
              </div>
              <div class="total-divider" aria-hidden="true"></div>
              <div class="total-item">
                <dt>{{ t('sponsors.total-count') }}</dt>
                <dd>{{ sponsors.length }}<small>{{ t('sponsors.unit-count') }}</small></dd>
              </div>
            </dl>
          </div>
        </header>

        <section class="wall-section" aria-labelledby="wall-title">
          <div class="wall-toolbar">
            <div class="wall-heading">
              <h2 id="wall-title">{{ t('sponsors.wall-title') }}</h2>
              <span class="wall-count">{{ sortedSponsors.length }}</span>
            </div>
            <label class="wall-sort">
              <span class="sr-only">{{ t('sponsors.sort-label') }}</span>
              <select v-model="sortOrder" :aria-label="t('sponsors.sort-label')">
                <option value="newest">{{ t('sponsors.sort-newest') }}</option>
                <option value="oldest">{{ t('sponsors.sort-oldest') }}</option>
              </select>
            </label>
          </div>
          <div class="support-wall">
            <article v-for="sponsor in sortedSponsors" :key="sponsor.id" class="supporter">
              <div class="supporter-top">
                <span class="supporter-mark" aria-hidden="true">{{ avatarChar(sponsor.name) }}</span>
                <span class="supporter-caption">{{ t('sponsors.thanks-tag') }}</span>
              </div>
              <h3 :title="sponsor.name">{{ sponsor.name }}</h3>
              <p class="supporter-amount"><span>¥</span>{{ sponsor.amount.toFixed(2) }}</p>
              <blockquote v-if="sponsor.message" class="has-msg">{{ sponsor.message }}</blockquote>
              <p v-else class="silent-thanks">{{ t('sponsors.silent') }}</p>
              <footer>
                <time :datetime="sponsor.date">{{ sponsor.date.replaceAll('-', '.') }}</time>
                <span class="via-badge">{{ t('sponsors.via-wechat') }}</span>
              </footer>
            </article>
          </div>
          <p class="wall-note">{{ t('sponsors.note') }}</p>
        </section>
      </section>

      <section class="support-outro" aria-labelledby="support-outro-title">
        <div class="outro-text">
          <h2 id="support-outro-title">{{ t('sponsors.outro-title') }}</h2>
          <p>{{ t('sponsors.outro-desc') }}</p>
        </div>
        <div class="support-actions">
          <a class="outro-btn outro-btn-primary" href="https://github.com/luolangaga/tubatools" target="_blank" rel="noopener noreferrer">
            <span class="outro-icon" aria-hidden="true">&#xE8A7;</span>GitHub<span class="outro-arrow" aria-hidden="true">↗</span>
          </a>
          <a class="outro-btn" href="https://gitcode.com/luolangaga/tubatool" target="_blank" rel="noopener noreferrer">
            GitCode<span class="outro-arrow" aria-hidden="true">↗</span>
          </a>
        </div>
      </section>
      <SiteFooter />
    </main>
  </WinScrollViewer>
</template>

<script setup>
import { computed, ref } from 'vue';
import WinScrollViewer from '../../components/WinScrollViewer.vue';
import SiteFooter from '../components/SiteFooter.vue';
import { sponsors } from '../services/sponsors';
import { useSiteI18n } from '../i18n';

const { t } = useSiteI18n();

const sortOrder = ref('newest');
const totalAmount = sponsors.reduce((sum, sponsor) => sum + sponsor.amount, 0);
const sortedSponsors = computed(() => [...sponsors].sort((a, b) =>
  sortOrder.value === 'oldest'
    ? a.date.localeCompare(b.date) || a.id.localeCompare(b.id)
    : b.date.localeCompare(a.date) || b.id.localeCompare(a.id)
));

function avatarChar(name) {
  const cleaned = String(name || '').replaceAll('*', '').trim();
  return (cleaned.slice(0, 1) || '友').toUpperCase();
}
</script>

<style scoped>
.sponsors-page {
  max-width: 1160px;
  margin: 0 auto;
  padding: 40px 36px 16px;
  color: var(--text-primary);
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  padding: 0;
  margin: -1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  white-space: nowrap;
  border: 0;
}

.support-label {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  font-size: 12.5px;
  font-weight: 600;
  letter-spacing: 0.04em;
  color: var(--accent-text-fill-color-primary, var(--accent-base));
  margin: 0 0 12px;
}

.support-label-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: var(--accent-base);
}

.support-hero-row {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 24px;
}

.support-intro h1 {
  font-size: 32px;
  font-weight: 650;
  letter-spacing: -0.01em;
  line-height: 1.25;
  margin: 0;
}

.support-description {
  color: var(--text-secondary);
  font-size: 14.5px;
  margin: 10px 0 0;
  line-height: 1.65;
}

.support-totals {
  display: flex;
  align-items: center;
  gap: 28px;
  margin: 0;
  padding: 18px 24px;
  border: 1px solid var(--card-stroke);
  background: var(--card-bg);
  border-radius: 10px;
  box-shadow: 0 1px 2px rgba(0, 0, 0, 0.03);
}

.total-item { display: flex; flex-direction: column; gap: 4px; }
.total-item dt { font-size: 12px; color: var(--text-secondary); }
.total-item dd {
  font-size: 26px;
  font-weight: 650;
  font-variant-numeric: tabular-nums;
  margin: 0;
  letter-spacing: -0.01em;
}
.total-item dd small { font-size: 13px; font-weight: 500; color: var(--text-secondary); margin: 0 4px 0 0; }
.total-item dd small:last-child:not(:first-child) { margin: 0 0 0 5px; font-size: 12px; }
.total-divider { width: 1px; align-self: stretch; background: var(--stroke-divider); }

.wall-section { margin-top: 34px; }
.wall-toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 16px;
  margin-bottom: 16px;
}
.wall-heading { display: flex; align-items: center; gap: 10px; }
.wall-toolbar h2 { font-size: 18px; font-weight: 600; margin: 0; }
.wall-count {
  font-size: 12px;
  font-variant-numeric: tabular-nums;
  color: var(--text-secondary);
  background: var(--subtle-secondary);
  padding: 2px 8px;
  border-radius: 999px;
}

.wall-sort select {
  appearance: none;
  -webkit-appearance: none;
  background-color: var(--ctrl-fill-default);
  background-image: url("data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='12' height='12' viewBox='0 0 12 12'><path d='M3 4.5l3 3 3-3' fill='none' stroke='%23888888' stroke-width='1.3' stroke-linecap='round' stroke-linejoin='round'/></svg>");
  background-repeat: no-repeat;
  background-position: right 10px center;
  color: var(--text-primary);
  border: 1px solid var(--ctrl-border, var(--card-stroke));
  border-radius: 6px;
  padding: 6px 32px 6px 12px;
  font-size: 13px;
  font-family: inherit;
  cursor: pointer;
  transition: border-color 0.15s ease, background-color 0.15s ease;
}
.wall-sort select:hover { border-color: var(--accent-base); }

.support-wall {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(100%, 264px), 1fr));
  gap: 14px;
}

.supporter {
  display: flex;
  flex-direction: column;
  min-width: 0;
  padding: 20px 22px;
  border: 1px solid var(--card-stroke);
  border-radius: 10px;
  background: var(--card-bg);
  transition: border-color 0.16s ease, box-shadow 0.16s ease;
}
.supporter:hover {
  border-color: color-mix(in srgb, var(--accent-base) 45%, var(--card-stroke));
  box-shadow: 0 4px 14px rgba(0, 0, 0, 0.05);
}

.supporter-top { display: flex; align-items: center; justify-content: space-between; }
.supporter-mark {
  display: grid;
  place-items: center;
  width: 34px;
  height: 34px;
  border-radius: 50%;
  background: color-mix(in srgb, var(--accent-base) 11%, transparent);
  color: var(--accent-text-fill-color-primary, var(--accent-base));
  font-size: 15px;
  font-weight: 600;
}
.supporter-caption { color: var(--text-tertiary); font-size: 12px; }

.supporter h3 {
  margin: 14px 0 4px;
  font-size: 16px;
  font-weight: 600;
  overflow-wrap: anywhere;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}
.supporter-amount {
  margin: 0 0 12px;
  font-size: 24px;
  font-weight: 650;
  font-variant-numeric: tabular-nums;
  letter-spacing: -0.01em;
}
.supporter-amount span { font-size: 14px; font-weight: 500; color: var(--text-secondary); margin-right: 3px; }

.supporter blockquote, .silent-thanks {
  font-size: 13px;
  line-height: 1.7;
  margin: 0 0 16px;
  color: var(--text-secondary);
  overflow-wrap: anywhere;
}
.supporter blockquote.has-msg {
  padding-left: 10px;
  border-left: 2px solid color-mix(in srgb, var(--accent-base) 45%, transparent);
}
.silent-thanks { color: var(--text-tertiary); }

.supporter footer {
  margin-top: auto;
  padding-top: 12px;
  border-top: 1px solid var(--stroke-divider);
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  font-size: 12px;
  color: var(--text-tertiary);
  font-variant-numeric: tabular-nums;
}
.via-badge {
  font-size: 11px;
  padding: 1px 7px;
  border-radius: 4px;
  background: var(--subtle-secondary);
  color: var(--text-secondary);
}

.wall-note { font-size: 12px; color: var(--text-tertiary); line-height: 1.7; margin: 16px 0 0; }

.support-outro {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 20px;
  margin-top: 36px;
  padding: 24px 28px;
  border: 1px solid var(--card-stroke);
  border-radius: 12px;
  background: linear-gradient(135deg, color-mix(in srgb, var(--accent-base) 6%, var(--card-bg)), var(--card-bg) 65%);
}
.support-outro h2 { font-size: 19px; font-weight: 600; margin: 0 0 6px; }
.support-outro p { color: var(--text-secondary); font-size: 13.5px; line-height: 1.65; margin: 0; }

.support-actions { display: flex; flex-wrap: wrap; gap: 10px; }
.outro-btn {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 8px 16px;
  border-radius: 6px;
  border: 1px solid var(--ctrl-border, var(--card-stroke));
  background: var(--ctrl-fill-default);
  color: var(--text-primary);
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
  transition: background-color 0.15s ease, border-color 0.15s ease;
}
.outro-btn:hover { border-color: var(--accent-base); background: var(--subtle-secondary); }
.outro-btn-primary {
  background: var(--accent-base);
  border-color: transparent;
  color: var(--accent-text, #fff);
}
.outro-btn-primary:hover { background: var(--accent-hover, var(--accent-base)); color: var(--accent-text, #fff); }
.outro-icon { font-family: 'WinUIOnWebIcons'; font-size: 15px; }
.outro-arrow { font-size: 13px; opacity: 0.8; }

.wall-sort select:focus-visible, .outro-btn:focus-visible {
  outline: 2px solid var(--accent-base);
  outline-offset: 2px;
}

@media (max-width: 600px) {
  .sponsors-page { padding: 24px 16px 12px; }
  .support-intro h1 { font-size: 26px; }
  .support-totals { width: 100%; justify-content: space-around; padding: 16px 18px; gap: 16px; }
  .wall-toolbar { flex-wrap: wrap; }
  .supporter { padding: 18px; }
  .support-outro { padding: 20px; }
}
</style>
