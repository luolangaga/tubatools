<template>
  <WinScrollViewer ref="scrollRef" class="site-page-scroll" VerticalScrollBarVisibility="Auto" VerticalScrollMode="Auto">
    <div class="site-page-inner about-page">
      <header class="site-page-header" v-reveal>
        <h1>{{ t('about.title') }}</h1>
        <p>{{ t('about.subtitle') }}</p>
      </header>

      <!-- 关于软件主卡片 -->
      <div class="site-card about-app-card" v-reveal>
        <img class="about-app-logo" :src="logoUrl" width="80" height="80" alt="Logo" />
        <div class="about-app-info">
          <div class="about-app-name-row">
            <h2>{{ t('app.name') }}</h2>
            <span class="about-ce-badge">Community Edition</span>
          </div>
          <p class="about-app-version">
            <span>v{{ versionText }}</span>
            <span class="about-sep">·</span>
            <span>{{ t('app.author') }}</span>
            <span class="about-sep">·</span>
            <span>WinUI 3 / .NET 10</span>
          </p>
          <p class="about-app-desc">{{ t('about.subtitle') }}</p>
          <div class="about-app-actions">
            <a class="about-btn-primary" :href="GITHUB_REPO_URL" target="_blank" rel="noopener noreferrer">
              {{ t('about.open-repo') }}
            </a>
            <RouterLink to="/download" class="about-btn-secondary">{{ t('nav.download') }}</RouterLink>
          </div>
        </div>
      </div>

      <!-- 社区与源码 -->
      <div class="about-section" v-reveal>
        <h3 class="about-section-title">{{ t('about.community') }}</h3>
        <div class="about-links-grid">
          <a class="about-link-tile" :href="GITHUB_REPO_URL" target="_blank" rel="noopener noreferrer">
            <strong>GitHub</strong>
            <span>luolangaga/tubatools</span>
          </a>
          <a class="about-link-tile" :href="GITCODE_REPO_URL" target="_blank" rel="noopener noreferrer">
            <strong>GitCode</strong>
            <span>luolangaga/tubatool</span>
          </a>
          <a class="about-link-tile" href="https://atomgit.com/luolangaga/tubatool" target="_blank" rel="noopener noreferrer">
            <strong>AtomGit</strong>
            <span>luolangaga/tubatool</span>
          </a>
          <a class="about-link-tile" :href="`${GITHUB_REPO_URL}/issues/new/choose`" target="_blank" rel="noopener noreferrer">
            <strong>{{ t('home.support.feedback') }}</strong>
            <span>Issues · GitHub</span>
          </a>
        </div>
      </div>

      <!-- 开源协议与 DMCA/版权声明（锚点 #license 可直接定位展开） -->
      <div id="license" class="about-section about-license-anchor" v-reveal>
        <h3 class="about-section-title">{{ t('about.license') }}</h3>
        <WinInfoBar
          IsOpen
          :IsClosable="false"
          Severity="Informational"
          :Title="t('about.license-title')"
          :Message="t('about.license-desc')">
          <template #ActionButton>
            <button type="button" class="about-btn-inline" @click="toggleLicenseDetail">
              {{ t('about.dmca') }}
            </button>
          </template>
        </WinInfoBar>

        <div v-if="licenseExpanded" class="site-card about-license-detail">
          <h4>{{ dmcaText.heading }}</h4>
          <p v-for="(para, i) in dmcaText.paragraphs" :key="i">{{ para }}</p>
          <div class="about-license-links">
            <a :href="`${GITHUB_REPO_URL}/blob/main/LICENSE`" target="_blank" rel="noopener noreferrer">LICENSE (GPL-3.0)</a>
            <a :href="`${GITHUB_REPO_URL}/issues`" target="_blank" rel="noopener noreferrer">{{ dmcaText.issueLink }}</a>
          </div>
        </div>
      </div>

      <!-- 特别感谢 -->
      <div class="about-section" v-reveal>
        <h3 class="about-section-title">{{ t('about.thanks') }}</h3>
        <div class="site-card about-thanks-card">
          <p class="about-thanks-desc">{{ t('about.thanks-desc') }}</p>
          <a
            class="about-inline-link"
            href="https://github.com/Furry-Xiyi/WinUIonWeb"
            target="_blank"
            rel="noopener noreferrer">{{ t('about.winui-on-web') }} ↗</a>
        </div>
      </div>

      <SiteFooter />
    </div>
  </WinScrollViewer>
</template>

<script setup lang="ts">
import { computed, ref, onMounted, nextTick } from 'vue';
import { useRoute } from 'vue-router';
import WinScrollViewer from '../../components/WinScrollViewer.vue';
import WinInfoBarRaw from '../../components/WinInfoBar.vue';
// WinInfoBar 为 JS 组件未声明 defineSlots，标注 any 以便模板使用 ActionButton 插槽通过 vue-tsc 检查
const WinInfoBar: any = WinInfoBarRaw;
import SiteFooter from '../components/SiteFooter.vue';
import logoUrl from '../../assets/site/logo.svg';
import { useSiteI18n } from '../i18n';
import { GITHUB_REPO_URL, GITCODE_REPO_URL, releaseBundle, ensureReleaseBundle } from '../services/releaseService';
import { projectStats } from '../services/projectStats';

const { t, locale } = useSiteI18n();
const route = useRoute();
const scrollRef = ref<any>(null);
const licenseExpanded = ref(false);
const versionText = computed(() => releaseBundle.value.version || projectStats.version);

const dmcaText = computed(() => locale.value === 'zh-CN' ? {
  heading: '开源许可、第三方软件版权与 DMCA 说明',
  paragraphs: [
    '1. 图吧工具箱CE 本体基于 GPL-3.0 协议开源。你可以自由使用、复制、修改和再分发本软件，但修改后的版本须以相同协议开源，且不得捆绑恶意软件或虚假宣传。',
    '2. 工具箱内收录的第三方硬件检测与维护工具（如 CPU-Z、GPU-Z 等）的著作权归各自原作者或厂商所有。本工具箱仅提供便捷的检索、集成与启动入口，不对第三方工具的专有许可进行变更。',
    '3. “图吧”及相关商标归原权利人所有。“社区重构版（Community Edition）”为社区维护的非官方重构项目，与原版图吧工具箱开发团队无隶属关系。',
    '4. 若任何权利人认为本项目或其收录内容侵犯了您的合法权益，请通过 GitHub Issues 提交侵权说明（包含权利证明、涉及的具体内容与联系方式），维护团队核实后将第一时间下架或移除相关内容。'
  ],
  issueLink: '前往 GitHub Issues 提交版权/DMCA 反馈'
} : {
  heading: 'License, Third-Party Copyright & DMCA Policy',
  paragraphs: [
    '1. Tuba Toolbox CE itself is licensed under GPL-3.0. You may use, modify and redistribute it freely, provided derivative works remain open-source under the same license and contain no malware or misleading bundling.',
    '2. Third-party utilities included in the catalog (such as CPU-Z and GPU-Z) belong to their respective authors and publishers. We provide convenient discovery and launch integration only and do not alter their proprietary licenses.',
    '3. "Tuba" and related trademarks belong to their respective owners. Community Edition is an independent community rebuild and is not officially affiliated with the legacy team.',
    '4. If you are a rights holder and believe any content infringes your copyright or trademark, please file a GitHub Issue with proof of ownership and details. Verified claims will be acted upon promptly.'
  ],
  issueLink: 'Submit a Copyright / DMCA Notice via GitHub Issues'
});

function toggleLicenseDetail() {
  licenseExpanded.value = !licenseExpanded.value;
  if (licenseExpanded.value) {
    nextTick(() => scrollToLicense());
  }
}

function scrollToLicense() {
  const container: HTMLElement | null = scrollRef.value?.$el || document.querySelector('.about-page')?.closest('.win-scroll-viewer-viewport');
  const viewport = (scrollRef.value?.$el?.querySelector?.('.win-scroll-viewer-viewport') || (scrollRef.value?.$el?.classList?.contains('win-scroll-viewer-viewport') ? scrollRef.value.$el : null)) as HTMLElement | null;
  const target = document.getElementById('license');
  if (!target) return;
  if (viewport) {
    const top = target.getBoundingClientRect().top - viewport.getBoundingClientRect().top + viewport.scrollTop - 20;
    viewport.scrollTo({ top, behavior: 'smooth' });
  } else if (container) {
    target.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }
}

onMounted(() => {
  void ensureReleaseBundle();
  if (route.hash === '#license') {
    licenseExpanded.value = true;
    setTimeout(() => nextTick(scrollToLicense), 120);
  }
});
</script>

<style scoped>
.about-page {
  padding-bottom: 40px;
}

.about-app-card {
  display: flex;
  align-items: flex-start;
  gap: 24px;
  padding: 28px;
  border-radius: 14px;
}

.about-app-logo {
  width: 80px;
  height: 80px;
  flex-shrink: 0;
  border-radius: 16px;
}

.about-app-info {
  min-width: 0;
  flex: 1;
}

.about-app-name-row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px;
}

.about-app-name-row h2 {
  margin: 0;
  font-size: 24px;
  font-weight: 650;
  color: var(--text-primary);
  letter-spacing: -0.01em;
}

.about-ce-badge {
  padding: 2px 9px;
  font-size: 11.5px;
  font-weight: 600;
  line-height: 18px;
  border-radius: 999px;
  color: var(--site-accent, #0067c0);
  background: var(--site-accent-soft, rgba(0, 103, 192, 0.1));
}

.about-app-version {
  margin: 8px 0 10px;
  font-size: 13px;
  color: var(--text-secondary);
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.about-app-version > span:first-child {
  font-weight: 600;
  color: var(--text-primary);
  font-variant-numeric: tabular-nums;
}

.about-sep {
  color: var(--text-tertiary, var(--text-secondary));
}

.about-app-desc {
  margin: 0;
  font-size: 14px;
  line-height: 1.65;
  color: var(--text-secondary);
  max-width: 720px;
}

.about-app-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
  margin-top: 18px;
}

.about-btn-primary,
.about-btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  height: 36px;
  padding: 0 16px;
  border-radius: 6px;
  font-size: 13px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
}

.about-btn-primary {
  background: var(--accent-base, #0067c0);
  color: #fff;
}

.about-btn-primary:hover {
  background: color-mix(in srgb, var(--accent-base, #0067c0) 88%, #000);
}

.about-btn-secondary {
  border: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.24));
  background: var(--card-bg);
  color: var(--text-primary);
}

.about-btn-secondary:hover {
  background: var(--subtle-secondary);
}

.about-section {
  margin-top: 32px;
}

.about-section-title {
  margin: 0 0 12px;
  font-size: 17px;
  font-weight: 620;
  color: var(--text-primary);
}

.about-links-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
}

.about-link-tile {
  display: flex;
  flex-direction: column;
  gap: 5px;
  padding: 15px 16px;
  border-radius: 10px;
  background: var(--card-bg);
  border: 1px solid var(--site-card-border, var(--stroke-divider));
  text-decoration: none;
  transition: border-color 0.15s ease;
}

.about-link-tile:hover {
  border-color: color-mix(in srgb, var(--site-accent, #0067c0) 40%, transparent);
}

.about-link-tile strong {
  font-size: 14px;
  font-weight: 620;
  color: var(--text-primary);
}

.about-link-tile span {
  font-size: 11.5px;
  color: var(--text-secondary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.about-btn-inline {
  height: 30px;
  padding: 0 12px;
  border-radius: 5px;
  border: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.22));
  background: var(--card-bg);
  color: var(--text-primary);
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.about-btn-inline:hover {
  background: var(--subtle-secondary);
}

.about-license-anchor {
  scroll-margin-top: 20px;
}

.about-license-detail {
  margin-top: 12px;
  padding: 20px 24px;
  border-radius: 12px;
}

.about-license-detail h4 {
  margin: 0 0 10px;
  font-size: 15px;
  font-weight: 620;
  color: var(--text-primary);
}

.about-license-detail p {
  margin: 0 0 10px;
  font-size: 13.5px;
  line-height: 1.7;
  color: var(--text-secondary);
}

.about-license-links {
  display: flex;
  flex-wrap: wrap;
  gap: 20px;
  margin-top: 12px;
  font-size: 13px;
}

.about-license-links a,
.about-inline-link {
  color: var(--site-accent, #0067c0);
  text-decoration: none;
  font-weight: 600;
}

.about-license-links a:hover,
.about-inline-link:hover {
  text-decoration: underline;
}

.about-thanks-card {
  padding: 20px 24px;
  border-radius: 12px;
}

.about-thanks-desc {
  margin: 0 0 10px;
  font-size: 14px;
  line-height: 1.65;
  color: var(--text-secondary);
}

@media (max-width: 900px) {
  .about-links-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 560px) {
  .about-app-card {
    flex-direction: column;
    padding: 22px 20px;
  }
  .about-links-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
