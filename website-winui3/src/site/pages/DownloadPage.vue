<template>
  <WinScrollViewer class="site-page-scroll" VerticalScrollBarVisibility="Auto" VerticalScrollMode="Auto">
    <div class="site-page-inner dl-page">
      <header class="site-page-header dl-header">
        <span class="dl-hero-badge">
          <span class="dl-dot" aria-hidden="true"></span>
          {{ t('download.hero.badge') }}
        </span>
        <h1>{{ t('download.title') }}</h1>
        <p>{{ t('download.hero.subtitle') }}</p>
      </header>

      <!-- 版本与架构工具栏 -->
      <section class="site-card dl-toolbar" aria-label="版本与架构选择">
        <div class="dl-toolbar-version">
          <div class="dl-version-line">
            <span class="dl-ver-pill">v{{ currentVersion }}</span>
            <span v-if="publishedDateText" class="dl-ver-date">{{ t('download.released-at') }} {{ publishedDateText }}</span>
          </div>
          <p class="dl-toolbar-sub">{{ t('download.hero.subtitle') }}</p>
        </div>

        <div class="dl-toolbar-arch">
          <div class="dl-seg" role="group" :aria-label="t('download.arch.label')">
            <button
              type="button"
              class="dl-seg-btn"
              :class="{ active: selectedArch === 'x64' }"
              :aria-pressed="selectedArch === 'x64'"
              @click="selectArch('x64')">x64</button>
            <button
              type="button"
              class="dl-seg-btn"
              :class="{ active: selectedArch === 'arm64' }"
              :aria-pressed="selectedArch === 'arm64'"
              @click="selectArch('arm64')">ARM64</button>
          </div>
          <div class="dl-arch-hint">
            <template v-if="selectedArch === detectedArch">
              <svg width="13" height="13" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                <circle cx="8" cy="8" r="6.5" stroke="currentColor" stroke-width="1.3"/>
                <path d="M8 7.2v4M8 4.8v.4" stroke="currentColor" stroke-width="1.4" stroke-linecap="round"/>
              </svg>
              <span>{{ t('download.arch.current') }}{{ isZh ? `（${detectedArchLabel}）` : ` (${detectedArchLabel})` }}</span>
            </template>
            <button v-else type="button" class="dl-link-btn" @click="resetArch">
              {{ t('download.detect-arch') }}：{{ detectedArchLabel }}
            </button>
          </div>
        </div>
      </section>

      <!-- 主力版本卡片 -->
      <div class="dl-cards">
        <article
          v-for="item in mainCards"
          :key="item.kind"
          class="site-card dl-card"
          :class="{ 'dl-card-featured': item.kind === 'setup' }">
          <div class="dl-card-top">
            <div class="dl-card-icon" aria-hidden="true">
              <span class="iconfont">{{ item.icon }}</span>
            </div>
            <div class="dl-card-titles">
              <div class="dl-card-name-row">
                <h2>{{ item.title }}</h2>
                <span class="dl-tag" :class="{ 'dl-tag-accent': item.kind === 'setup' }">{{ item.tag }}</span>
              </div>
            </div>
          </div>

          <p class="dl-card-desc">{{ item.desc }}</p>
          <p v-if="item.kind === 'lite' && selectedArch === 'arm64'" class="dl-lite-note">
            {{ isZh ? '精简版提供 x64 安装包，可在 ARM64 Windows 兼容模式下运行。' : 'Lite ships as x64 and runs on ARM64 Windows via built-in emulation.' }}
          </p>

          <dl class="dl-specs">
            <div class="dl-spec">
              <dt>{{ t('download.version') }}</dt>
              <dd>v{{ currentVersion }}</dd>
            </div>
            <div class="dl-spec">
              <dt>{{ t('download.file.size') }}</dt>
              <dd>{{ item.pkg.sizeText || '—' }}</dd>
            </div>
            <div class="dl-spec">
              <dt>{{ t('download.arch.label') }}</dt>
              <dd>{{ item.pkg.arch === 'arm64' ? 'ARM64' : 'x64' }}</dd>
            </div>
          </dl>

          <!-- 主下载渠道：GitCode 高速直链 -->
          <a
            class="dl-primary-btn"
            :href="item.pkg.gitcodeUrl"
            target="_blank"
            rel="noopener noreferrer"
            @click="onDirectDownload($event, item.pkg, 'gitcode')">
            <span class="iconfont dl-btn-icon" aria-hidden="true">&#xE896;</span>
            <span class="dl-primary-label">{{ t('download.primary.cta') }}</span>
            <span class="dl-primary-source">GitCode</span>
          </a>

          <!-- 备用渠道 -->
          <div class="dl-alt-channels" :aria-label="t('download.more-sources')">
            <a
              class="dl-alt-btn"
              :href="item.pkg.githubUrl"
              target="_blank"
              rel="noopener noreferrer"
              @click="onDirectDownload($event, item.pkg, 'github')">GitHub</a>
            <a
              class="dl-alt-btn"
              :href="item.pkg.mirrorUrl"
              target="_blank"
              rel="noopener noreferrer"
              :title="t('download.note.mirror')"
              @click="onDirectDownload($event, item.pkg, 'mirror')">{{ isZh ? '加速镜像' : 'Mirror' }}</a>
          </div>

          <!-- 哈希校验区 -->
          <div class="dl-hash-box">
            <div class="dl-hash-head">
              <span class="dl-hash-label">{{ t('download.file.sha') }}</span>
              <div class="dl-hash-actions">
                <button
                  v-if="item.pkg.sha256"
                  type="button"
                  class="dl-hash-toggle"
                  :aria-expanded="expandedHash === item.kind"
                  @click="expandedHash = expandedHash === item.kind ? '' : item.kind">
                  {{ expandedHash === item.kind ? t('download.hide-sha') : t('download.view-sha') }}
                </button>
                <button
                  v-if="item.pkg.sha256"
                  type="button"
                  class="dl-copy-mini"
                  :class="{ copied: copiedKey === 'hash-' + item.kind }"
                  :title="t('download.file.copy')"
                  :aria-label="t('download.file.copy')"
                  @click="copyText(item.pkg.sha256, 'hash-' + item.kind)">
                  <svg v-if="copiedKey !== 'hash-' + item.kind" width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                    <rect x="5.5" y="5.5" width="8" height="8" rx="1.5" stroke="currentColor" stroke-width="1.3"/>
                    <path d="M10.5 5.5V3.5A1.5 1.5 0 0 0 9 2H3.5A1.5 1.5 0 0 0 2 3.5V9a1.5 1.5 0 0 0 1.5 1.5h2" stroke="currentColor" stroke-width="1.3"/>
                  </svg>
                  <svg v-else width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                    <path d="M3 8.2l3.2 3.2L13 4.8" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"/>
                  </svg>
                </button>
              </div>
            </div>
            <p class="dl-hash-value" :title="item.pkg.fileName">
              {{ expandedHash === item.kind ? item.pkg.sha256 : shortHash(item.pkg.sha256) }}
            </p>
          </div>
        </article>
      </div>

      <!-- 网盘下载（醒目入口，支持项目） -->
      <section class="site-card dl-pan-card" aria-labelledby="dl-pan-title">
        <div class="dl-pan-head">
          <div class="dl-pan-title-row">
            <h2 id="dl-pan-title">{{ t('download.pan.title') }}</h2>
            <span class="dl-tag dl-tag-accent">{{ t('download.pan.tag') }}</span>
          </div>
          <p class="dl-pan-note">{{ t('download.pan.note') }}</p>
        </div>
        <div class="dl-pan-grid">
          <div class="dl-pan-item">
            <div class="dl-pan-item-head">
              <span class="dl-pan-icon iconfont" aria-hidden="true">&#xE753;</span>
              <div class="dl-pan-item-copy">
                <h3>{{ t('download.channel.pan') }}</h3>
                <p class="dl-pan-desc">{{ t('download.quark.desc') }}</p>
              </div>
            </div>
            <a class="dl-pan-btn" :href="QUARK_PAN_URL" target="_blank" rel="noopener noreferrer">
              <span class="iconfont dl-pan-btn-icon" aria-hidden="true">&#xE896;</span>
              <span>{{ t('download.quark.cta') }}</span>
            </a>
          </div>
          <div class="dl-pan-item">
            <div class="dl-pan-item-head">
              <span class="dl-pan-icon iconfont" aria-hidden="true">&#xE753;</span>
              <div class="dl-pan-item-copy">
                <h3>{{ t('download.baidu') }}</h3>
                <p class="dl-pan-desc">{{ t('download.baidu.desc') }}</p>
              </div>
            </div>
            <a class="dl-pan-btn" :href="BAIDU_PAN_URL" target="_blank" rel="noopener noreferrer">
              <span class="iconfont dl-pan-btn-icon" aria-hidden="true">&#xE896;</span>
              <span>{{ t('download.baidu.cta') }}</span>
            </a>
          </div>
        </div>
      </section>

      <!-- 微软商店 & 命令行安装 -->
      <div class="dl-duo">
        <section class="site-card dl-store-card">
          <div class="dl-store-head">
            <svg class="ms-logo" width="26" height="26" viewBox="0 0 24 24" aria-hidden="true">
              <rect x="1" y="1" width="10.4" height="10.4" fill="#F25022"/>
              <rect x="12.6" y="1" width="10.4" height="10.4" fill="#7FBA00"/>
              <rect x="1" y="12.6" width="10.4" height="10.4" fill="#00A4EF"/>
              <rect x="12.6" y="12.6" width="10.4" height="10.4" fill="#FFB900"/>
            </svg>
            <h2>{{ t('download.card.store.name') }}</h2>
            <span class="dl-tag">{{ t('download.card.store.tag') }}</span>
          </div>
          <p class="dl-card-desc">{{ t('download.card.store.desc') }}</p>
          <ul class="dl-check-list">
            <li v-for="line in storeBullets" :key="line">
              <svg width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                <path d="M3 8.2l3.2 3.2L13 4.8" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"/>
              </svg>
              <span>{{ line }}</span>
            </li>
          </ul>
          <a class="dl-store-btn" :href="MS_STORE_URL" target="_blank" rel="noopener noreferrer">
            <span>{{ t('download.channel.store') }}</span>
            <svg width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true">
              <path d="M4.5 11.5l7-7M5 4.5h6.5V11" stroke="currentColor" stroke-width="1.4" stroke-linecap="round" stroke-linejoin="round"/>
            </svg>
          </a>
        </section>

        <section class="site-card dl-cli-card">
          <div class="dl-cli-head">
            <h2>{{ t('download.cli.title') }}</h2>
            <div class="dl-seg dl-seg-sm" role="group" aria-label="Package manager">
              <button type="button" class="dl-seg-btn" :class="{ active: cliTab === 'winget' }" @click="cliTab = 'winget'">Winget</button>
              <button type="button" class="dl-seg-btn" :class="{ active: cliTab === 'scoop' }" @click="cliTab = 'scoop'">Scoop</button>
            </div>
          </div>
          <p class="dl-card-desc">{{ t('download.cli.subtitle') }}</p>

          <div class="dl-terminal">
            <div class="dl-term-bar">
              <span class="dl-term-dots" aria-hidden="true"><i></i><i></i><i></i></span>
              <span class="dl-term-title">{{ cliTab === 'winget' ? 'PowerShell · winget' : 'PowerShell · scoop' }}</span>
              <button
                type="button"
                class="dl-term-copy"
                @click="copyText(cliCommands.join('\n'), 'cli')">
                <svg v-if="copiedKey !== 'cli'" width="13" height="13" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <rect x="5.5" y="5.5" width="8" height="8" rx="1.5" stroke="currentColor" stroke-width="1.3"/>
                  <path d="M10.5 5.5V3.5A1.5 1.5 0 0 0 9 2H3.5A1.5 1.5 0 0 0 2 3.5V9a1.5 1.5 0 0 0 1.5 1.5h2" stroke="currentColor" stroke-width="1.3"/>
                </svg>
                <svg v-else width="13" height="13" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <path d="M3 8.2l3.2 3.2L13 4.8" stroke="currentColor" stroke-width="1.7" stroke-linecap="round"/>
                </svg>
                <span>{{ copiedKey === 'cli' ? t('download.cmd.copied') : t('download.cmd.copy') }}</span>
              </button>
            </div>
            <div class="dl-term-body">
              <div v-for="(cmd, idx) in cliCommands" :key="idx" class="dl-term-line">
                <span class="dl-term-prompt" aria-hidden="true">&gt;</span>
                <code>{{ cmd }}</code>
              </div>
            </div>
          </div>
        </section>
      </div>

      <!-- 预览版与网盘/历史版本 -->
      <div class="dl-secondary-grid">
        <section class="site-card dl-preview-card">
          <div class="dl-subcard-head">
            <h2>{{ t('download.preview') }}</h2>
            <span v-if="previewInfo.release" class="dl-tag dl-tag-warn">
              {{ previewInfo.release.tag_name }} · {{ t('download.prerelease') }}
            </span>
          </div>
          <template v-if="previewInfo.release">
            <p class="dl-card-desc">{{ t('download.preview-desc') }}</p>
            <p class="dl-preview-warn">{{ t('download.preview-warning') }}</p>
            <div class="dl-preview-btns">
              <a class="dl-alt-btn" :href="previewInfo.setupUrl" target="_blank" rel="noopener noreferrer">{{ t('download.setup') }} ({{ selectedArchLabel }})</a>
              <a class="dl-alt-btn" :href="previewInfo.portableUrl" target="_blank" rel="noopener noreferrer">{{ t('download.portable') }} ({{ selectedArchLabel }})</a>
            </div>
          </template>
          <template v-else>
            <p class="dl-card-desc">{{ t('download.preview.empty') }}</p>
            <a class="dl-sub-link" :href="GITHUB_RELEASES_URL" target="_blank" rel="noopener noreferrer">
              {{ t('download.preview.open') }} →
            </a>
          </template>
        </section>

        <section class="site-card dl-more-card">
          <h2>{{ t('download.more-releases') }}</h2>
          <div class="dl-source-rows">
            <a class="dl-source-row" :href="QUARK_PAN_URL" target="_blank" rel="noopener noreferrer">
              <span class="dl-source-name">{{ t('download.channel.pan') }}</span>
              <span class="dl-source-desc">{{ t('download.quark.row-desc') }}</span>
              <span class="dl-source-arrow" aria-hidden="true">→</span>
            </a>
            <a class="dl-source-row" :href="BAIDU_PAN_URL" target="_blank" rel="noopener noreferrer">
              <span class="dl-source-name">{{ t('download.baidu') }}</span>
              <span class="dl-source-desc">{{ t('download.baidu.row-desc') }}</span>
              <span class="dl-source-arrow" aria-hidden="true">→</span>
            </a>
            <a class="dl-source-row" :href="GITCODE_RELEASES_URL" target="_blank" rel="noopener noreferrer">
              <span class="dl-source-name">GitCode Releases</span>
              <span class="dl-source-desc">{{ t('download.gitcode-badge') }} · {{ t('download.older-title') }}</span>
              <span class="dl-source-arrow" aria-hidden="true">→</span>
            </a>
            <a class="dl-source-row" :href="GITHUB_RELEASES_URL" target="_blank" rel="noopener noreferrer">
              <span class="dl-source-name">GitHub Releases</span>
              <span class="dl-source-desc">{{ isZh ? '全部历史版本与源码归档' : 'All releases and source archives' }}</span>
              <span class="dl-source-arrow" aria-hidden="true">→</span>
            </a>
          </div>
        </section>
      </div>

      <!-- 系统要求与常见问题 -->
      <div class="dl-bottom-grid">
        <section class="site-card dl-sys-card">
          <h2>{{ t('download.sys-req') }}</h2>
          <table class="dl-sys-table">
            <tbody>
              <tr><th scope="row">{{ t('download.sys-os') }}</th><td>{{ t('download.sys-os-value') }}</td></tr>
              <tr><th scope="row">{{ t('download.sys-arch') }}</th><td>{{ t('download.sys-arch-value') }}</td></tr>
              <tr><th scope="row">{{ t('download.sys-runtime') }}</th><td>{{ t('download.sys-runtime-value') }}</td></tr>
              <tr><th scope="row">{{ t('download.sys-disk') }}</th><td>{{ t('download.sys-disk-value') }}</td></tr>
            </tbody>
          </table>
        </section>

        <section class="dl-faq-section" aria-labelledby="dl-faq-title">
          <h2 id="dl-faq-title">{{ t('download.faq.title') }}</h2>
          <div class="dl-faq-list">
            <details v-for="(faq, i) in faqs" :key="i" class="site-card dl-faq-item" :open="i === 0">
              <summary>
                <span>{{ faq.q }}</span>
                <svg class="dl-faq-chevron" width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                  <path d="M4 6l4 4 4-4" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
                </svg>
              </summary>
              <div class="dl-faq-body">
                <p>{{ faq.a }}</p>
                <div v-if="i === 2" class="dl-faq-cmd">
                  <code>{{ hashExampleCmd }}</code>
                  <button type="button" class="dl-faq-copy" @click="copyText(hashExampleCmd, 'faq')">
                    {{ copiedKey === 'faq' ? t('download.file.copied') : t('download.cmd.copy') }}
                  </button>
                </div>
              </div>
            </details>
          </div>
        </section>
      </div>

      <SiteFooter />
    </div>
  </WinScrollViewer>
</template>

<script setup>
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import WinScrollViewer from '../../components/WinScrollViewer.vue';
import SiteFooter from '../components/SiteFooter.vue';
import { useSiteI18n } from '../i18n';
import {
  MS_STORE_URL,
  QUARK_PAN_URL,
  GITCODE_REPO_URL,
  GITHUB_REPO_URL,
  ensureReleaseBundle,
  releaseBundle,
  resolvePackage,
  resolvePreviewPackage
} from '../services/releaseService';
import { projectStats } from '../services/projectStats';

const GITCODE_RELEASES_URL = `${GITCODE_REPO_URL}/releases`;
const GITHUB_RELEASES_URL = `${GITHUB_REPO_URL}/releases`;
const BAIDU_PAN_URL = 'https://pan.baidu.com/s/1bEZ2aDgPGgfBRtHMwQ_ilg?pwd=twgm';

const { t, isZh } = useSiteI18n();
const router = useRouter();
const selectedArch = ref('x64');
const expandedHash = ref('');
const cliTab = ref('winget');
const copiedKey = ref('');
let copyTimer = null;

const detectedArch = computed(() => {
  if (typeof navigator === 'undefined') return 'x64';
  const ua = navigator.userAgent.toLowerCase();
  const platform = (navigator.platform || '').toLowerCase();
  const isMobile = /mobile|android|iphone|ipad/.test(ua);
  if (!isMobile && /arm64|aarch64|armv8/.test(ua + ' ' + platform)) return 'arm64';
  // Windows on ARM 的 UA 可能仅暴露 arm；Win64 平台名含 ARM 时也识别
  if (!isMobile && platform.includes('arm')) return 'arm64';
  return 'x64';
});

const selectedArchLabel = computed(() => (selectedArch.value === 'arm64' ? 'ARM64' : 'x64'));
const detectedArchLabel = computed(() => (detectedArch.value === 'arm64' ? 'ARM64' : 'x64'));
const currentVersion = computed(() => releaseBundle.value.version || projectStats.version);

const publishedDateText = computed(() => {
  const raw = releaseBundle.value.publishedAt;
  if (!raw) return '';
  const d = new Date(raw);
  if (Number.isNaN(d.getTime())) return '';
  return isZh.value
    ? `${d.getFullYear()} 年 ${d.getMonth() + 1} 月 ${d.getDate()} 日`
    : d.toLocaleDateString('en-US', { year: 'numeric', month: 'short', day: 'numeric' });
});

const storeBullets = computed(() => isZh.value
  ? ['微软商店官方审核与签名分发', '新版本自动更新，无需手动重装', '安装与卸载干净省心，适合主力机']
  : ['Signed & reviewed by Microsoft Store', 'Automatic updates to new releases', 'Clean install and uninstall']);

const mainCards = computed(() => [
  {
    kind: 'setup',
    icon: String.fromCharCode(0xE7B8),
    title: t('download.card.setup.name'),
    tag: t('download.card.setup.tag'),
    desc: t('download.card.setup.desc'),
    pkg: { ...resolvePackage('setup', selectedArch.value), kind: 'setup' }
  },
  {
    kind: 'portable',
    icon: String.fromCharCode(0xE8B7),
    title: t('download.card.portable.name'),
    tag: t('download.card.portable.tag'),
    desc: t('download.card.portable.desc'),
    pkg: { ...resolvePackage('portable', selectedArch.value), kind: 'portable' }
  },
  {
    kind: 'lite',
    icon: String.fromCharCode(0xE9D9),
    title: t('download.card.lite.name'),
    tag: t('download.card.lite.tag'),
    desc: t('download.card.lite.desc'),
    pkg: { ...resolvePackage('lite', selectedArch.value), kind: 'lite' }
  }
]);

const cliCommands = computed(() => cliTab.value === 'winget'
  ? ['winget install luolangaga.tubatools']
  : [
      'scoop bucket add tubatools https://github.com/luolangaga/scoop-tubatools',
      'scoop install tubatools/tubatool'
    ]);

const previewInfo = computed(() => {
  // 触发对 releaseBundle 的响应式依赖
  void releaseBundle.value.gitcodeReleases;
  void releaseBundle.value.githubReleases;
  return resolvePreviewPackage(selectedArch.value);
});

const faqs = computed(() => [1, 2, 3, 4].map(n => ({
  q: t(`download.faq.q${n}`),
  a: t(`download.faq.a${n}`)
})));

const hashExampleCmd = computed(() =>
  'Get-FileHash .\\' + mainCards.value[0].pkg.fileName + ' -Algorithm SHA256'
);

function shortHash(hash) {
  if (!hash) return t('download.status.loading');
  if (hash.length <= 28) return hash;
  return `${hash.slice(0, 16)}…${hash.slice(-10)}`;
}

function selectArch(arch) {
  selectedArch.value = arch;
}

function resetArch() {
  selectedArch.value = detectedArch.value;
}

function onDirectDownload(e, pkg, channel) {
  // 不 preventDefault：<a target="_blank"> 在真实点击手势内由浏览器原生开始下载，绝不拦截。
  // 当前页通过 Vue Router 无刷新进入感谢页，并携带已知 SHA-256 供直接展示。
  const href = e.currentTarget?.href || pkg.gitcodeUrl;
  if (!/\.(exe|zip)(\?|$)/i.test(href)) return;
  const query = {
    version: currentVersion.value,
    arch: pkg.arch,
    type: pkg.kind,
    url: href,
    source: channel
  };
  if (pkg.sha256) query.sha256 = pkg.sha256;
  if (pkg.fileName) query.name = pkg.fileName;
  router.push({ path: '/download/thanks', query });
}

async function copyText(text, key) {
  if (!text) return;
  try {
    await navigator.clipboard.writeText(text);
  } catch {
    const ta = document.createElement('textarea');
    ta.value = text;
    ta.style.cssText = 'position:fixed;opacity:0';
    document.body.appendChild(ta);
    ta.select();
    document.execCommand('copy');
    document.body.removeChild(ta);
  }
  copiedKey.value = key;
  clearTimeout(copyTimer);
  copyTimer = setTimeout(() => { copiedKey.value = ''; }, 1800);
}

onMounted(() => {
  selectedArch.value = detectedArch.value;
  ensureReleaseBundle();
});

onBeforeUnmount(() => clearTimeout(copyTimer));
</script>

<style scoped>
.dl-page {
  padding-bottom: 24px;
}

.dl-header {
  margin-bottom: 22px;
}

.dl-hero-badge {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  padding: 4px 12px;
  border-radius: 999px;
  background: var(--accent-light-fill, rgba(0, 120, 212, 0.1));
  color: var(--accent-base, #0078d4);
  font-size: 12px;
  font-weight: 600;
  margin-bottom: 12px;
}

.dl-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: #1f9d55;
}

.dl-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 16px 28px;
  padding: 20px 24px;
  margin-bottom: 18px;
  border-left: 3px solid var(--accent-base, #0078d4);
}

.dl-version-line {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px 14px;
}

.dl-ver-pill {
  font-size: 22px;
  font-weight: 700;
  letter-spacing: -0.02em;
  color: var(--text-primary);
  font-variant-numeric: tabular-nums;
}

.dl-ver-date {
  font-size: 13px;
  color: var(--text-secondary);
}

.dl-toolbar-sub {
  margin: 4px 0 0;
  font-size: 12.5px;
  color: var(--text-tertiary);
}

.dl-toolbar-arch {
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: 7px;
}

.dl-seg {
  display: inline-flex;
  padding: 3px;
  border-radius: 8px;
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.08));
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.16));
  gap: 2px;
}

.dl-seg-btn {
  min-width: 76px;
  height: 32px;
  padding: 0 16px;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: var(--text-secondary);
  font-family: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 0.15s ease, color 0.15s ease, box-shadow 0.15s ease;
}

.dl-seg-btn:hover {
  background: var(--subtle-tertiary, rgba(128, 128, 128, 0.1));
  color: var(--text-primary);
}

.dl-seg-btn.active {
  background: var(--accent-base, #0078d4);
  color: var(--accent-text, #fff);
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.16);
}

.dl-seg-btn.active:hover {
  background: var(--accent-hover, var(--accent-base, #0078d4));
  color: var(--accent-text, #fff);
}

.dl-seg-sm .dl-seg-btn {
  min-width: 0;
  height: 27px;
  padding: 0 12px;
  font-size: 12.5px;
}

.dl-arch-hint {
  display: flex;
  align-items: center;
  gap: 5px;
  font-size: 12px;
  color: var(--text-tertiary);
}

.dl-link-btn {
  background: none;
  border: 0;
  padding: 0;
  color: var(--accent-base, #0078d4);
  font: inherit;
  cursor: pointer;
  text-decoration: underline;
  text-underline-offset: 3px;
}

.dl-cards {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
  margin-bottom: 16px;
}

.dl-card {
  position: relative;
  display: flex;
  flex-direction: column;
  padding: 22px 22px 18px;
}

.dl-card-featured {
  border-color: color-mix(in srgb, var(--accent-base, #0078d4) 38%, transparent);
}

.dl-card-featured::before {
  content: '';
  position: absolute;
  top: -1px;
  left: 22px;
  right: 22px;
  height: 2px;
  border-radius: 0 0 2px 2px;
  background: var(--accent-base, #0078d4);
}

.dl-card-top {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 12px;
}

.dl-card-icon {
  width: 40px;
  height: 40px;
  flex-shrink: 0;
  display: grid;
  place-items: center;
  border-radius: 9px;
  background: var(--accent-light-fill, rgba(0, 120, 212, 0.1));
  color: var(--accent-base, #0078d4);
  font-size: 20px;
}

.iconfont {
  font-family: 'WinUIOnWebIcons', 'Segoe Fluent Icons', sans-serif;
  font-style: normal;
  line-height: 1;
}

.dl-card-name-row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.dl-card-name-row h2,
.dl-store-head h2,
.dl-cli-head h2,
.dl-subcard-head h2,
.dl-more-card h2,
.dl-sys-card h2,
.dl-faq-section h2 {
  margin: 0;
  font-size: 17px;
  font-weight: 600;
  line-height: 24px;
  color: var(--text-primary);
}

.dl-tag {
  display: inline-flex;
  align-items: center;
  padding: 2px 8px;
  border-radius: 999px;
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.1));
  color: var(--text-secondary);
  font-size: 11px;
  font-weight: 600;
  line-height: 17px;
  white-space: nowrap;
}

.dl-tag-accent {
  background: var(--accent-light-fill, rgba(0, 120, 212, 0.13));
  color: var(--accent-base, #0078d4);
}

.dl-tag-warn {
  background: rgba(157, 93, 0, 0.12);
  color: #9d5d00;
}

.dl-card-desc {
  margin: 0 0 14px;
  font-size: 13.5px;
  line-height: 1.6;
  color: var(--text-secondary);
}

.dl-lite-note {
  margin: -6px 0 12px;
  font-size: 12px;
  line-height: 1.5;
  color: var(--text-tertiary);
}

.dl-specs {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 8px;
  margin: 0 0 16px;
  padding: 10px 12px;
  border-radius: 8px;
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.055));
}

.dl-spec {
  margin: 0;
  min-width: 0;
}

.dl-spec dt {
  font-size: 11px;
  color: var(--text-tertiary);
  margin-bottom: 3px;
}

.dl-spec dd {
  margin: 0;
  font-size: 13px;
  font-weight: 600;
  color: var(--text-primary);
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.dl-primary-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  height: 40px;
  padding: 0 16px;
  border-radius: 6px;
  background: var(--accent-base, #0078d4);
  color: var(--accent-text, #fff) !important;
  text-decoration: none;
  font-size: 14px;
  font-weight: 600;
  transition: background-color 0.15s ease;
  user-select: none;
}

.dl-primary-btn:hover {
  background: var(--accent-hover, var(--accent-base, #0078d4));
  text-decoration: none;
}

.dl-primary-btn:active {
  background: var(--accent-pressed, var(--accent-base, #0078d4));
}

.dl-btn-icon {
  font-size: 15px;
}

.dl-primary-source {
  margin-left: auto;
  font-size: 11.5px;
  font-weight: 500;
  opacity: 0.78;
  padding-left: 8px;
  border-left: 1px solid currentColor;
}

.dl-primary-label {
  margin-left: auto;
}

.dl-alt-channels {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 7px;
  margin-top: 9px;
}

.dl-alt-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 32px;
  padding: 4px 8px;
  border-radius: 5px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.22));
  background: var(--ctrl-fill-default, rgba(255, 255, 255, 0.5));
  color: var(--text-primary);
  font-size: 12px;
  font-weight: 500;
  text-decoration: none;
  text-align: center;
  transition: border-color 0.15s ease, background-color 0.15s ease;
}

.dl-alt-btn:hover {
  border-color: color-mix(in srgb, var(--accent-base, #0078d4) 45%, transparent);
  background: var(--subtle-tertiary, rgba(128, 128, 128, 0.08));
  text-decoration: none;
}

.dl-hash-box {
  margin-top: auto;
  padding-top: 14px;
  border-top: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
}

.dl-card > .dl-hash-box {
  margin-top: 16px;
}

.dl-hash-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  margin-bottom: 5px;
}

.dl-hash-label {
  font-size: 11.5px;
  font-weight: 600;
  color: var(--text-secondary);
}

.dl-hash-actions {
  display: flex;
  align-items: center;
  gap: 6px;
}

.dl-hash-toggle {
  border: 0;
  background: none;
  padding: 2px 4px;
  font: inherit;
  font-size: 11.5px;
  color: var(--accent-base, #0078d4);
  cursor: pointer;
  border-radius: 4px;
}

.dl-hash-toggle:hover {
  background: var(--accent-light-fill, rgba(0, 120, 212, 0.1));
}

.dl-copy-mini {
  width: 26px;
  height: 26px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: var(--text-secondary);
  cursor: pointer;
  transition: background-color 0.15s ease, color 0.15s ease;
}

.dl-copy-mini:hover {
  background: var(--subtle-tertiary, rgba(128, 128, 128, 0.12));
  color: var(--text-primary);
}

.dl-copy-mini.copied {
  color: #107c10;
}

.dl-hash-value {
  margin: 0;
  font-family: 'Cascadia Code', Consolas, 'SF Mono', monospace;
  font-size: 11.5px;
  color: var(--text-tertiary);
  word-break: break-all;
  line-height: 1.5;
}

.dl-pan-card {
  padding: 20px 24px;
  margin-bottom: 16px;
  border-color: color-mix(in srgb, var(--accent-base, #0078d4) 32%, transparent);
  background:
    linear-gradient(115deg, var(--accent-light-fill, rgba(0, 120, 212, 0.09)), transparent 58%),
    var(--card-bg, rgba(255, 255, 255, 0.7));
}

.dl-pan-head {
  margin-bottom: 14px;
}

.dl-pan-title-row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 4px;
}

.dl-pan-title-row h2 {
  margin: 0;
  font-size: 19px;
  font-weight: 700;
  line-height: 26px;
  color: var(--text-primary);
}

.dl-pan-note {
  margin: 0;
  font-size: 13px;
  line-height: 1.6;
  color: var(--text-secondary);
}

.dl-pan-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.dl-pan-item {
  display: flex;
  flex-direction: column;
  gap: 12px;
  padding: 14px 16px;
  border-radius: 8px;
  border: 1px solid var(--card-stroke);
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.05));
}

.dl-pan-item-head {
  display: flex;
  align-items: center;
  gap: 12px;
  min-width: 0;
}

.dl-pan-icon {
  width: 42px;
  height: 42px;
  flex-shrink: 0;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: var(--accent-base, #0078d4);
  color: var(--accent-text, #fff);
  font-size: 20px;
}

.dl-pan-item-copy {
  min-width: 0;
}

.dl-pan-item-copy h3 {
  margin: 0;
  font-size: 15.5px;
  font-weight: 600;
  line-height: 22px;
  color: var(--text-primary);
}

.dl-pan-desc {
  margin: 2px 0 0;
  font-size: 12.5px;
  line-height: 1.5;
  color: var(--text-tertiary);
}

.dl-pan-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  height: 46px;
  padding: 0 18px;
  margin-top: auto;
  border-radius: 7px;
  background: var(--accent-base, #0078d4);
  color: var(--accent-text, #fff) !important;
  font-size: 15px;
  font-weight: 700;
  letter-spacing: 0.01em;
  text-decoration: none;
  transition: background-color 0.15s ease;
  user-select: none;
}

.dl-pan-btn:hover {
  background: var(--accent-hover, var(--accent-base, #0078d4));
  text-decoration: none;
}

.dl-pan-btn:active {
  background: var(--accent-pressed, var(--accent-base, #0078d4));
}

.dl-pan-btn-icon {
  font-size: 16px;
}

.dl-duo {
  display: grid;
  grid-template-columns: 5fr 7fr;
  gap: 16px;
  margin-bottom: 16px;
}

.dl-store-card,
.dl-cli-card,
.dl-preview-card,
.dl-more-card,
.dl-sys-card {
  padding: 22px 24px;
}

.dl-store-head {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-bottom: 12px;
}

.ms-logo {
  flex-shrink: 0;
}

.dl-check-list {
  list-style: none;
  margin: 4px 0 18px;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 9px;
}

.dl-check-list li {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 13px;
  color: var(--text-secondary);
}

.dl-check-list svg {
  color: #107c10;
  flex-shrink: 0;
}

.dl-store-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  height: 38px;
  border-radius: 6px;
  border: 1px solid var(--accent-base, #0078d4);
  color: var(--accent-base, #0078d4) !important;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
  transition: background-color 0.15s ease;
}

.dl-store-btn:hover {
  background: var(--accent-light-fill, rgba(0, 120, 212, 0.09));
  text-decoration: none;
}

.dl-cli-head,
.dl-subcard-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 10px;
  margin-bottom: 10px;
}

.dl-cli-head h2 {
  margin: 0;
}

.dl-terminal {
  border-radius: 9px;
  background: #1e1e22;
  border: 1px solid rgba(255, 255, 255, 0.08);
  overflow: hidden;
  margin-top: 8px;
}

.dl-term-bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding: 8px 12px;
  background: rgba(255, 255, 255, 0.04);
  border-bottom: 1px solid rgba(255, 255, 255, 0.07);
}

.dl-term-dots {
  display: inline-flex;
  gap: 5px;
}

.dl-term-dots i {
  width: 9px;
  height: 9px;
  border-radius: 50%;
  background: rgba(255, 255, 255, 0.18);
}

.dl-term-title {
  flex: 1;
  font-size: 11.5px;
  color: rgba(255, 255, 255, 0.5);
  font-family: 'Cascadia Code', Consolas, monospace;
}

.dl-term-copy {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  height: 25px;
  padding: 0 9px;
  border: 0;
  border-radius: 5px;
  background: rgba(255, 255, 255, 0.08);
  color: rgba(255, 255, 255, 0.82);
  font-size: 11.5px;
  cursor: pointer;
  transition: background-color 0.15s ease;
}

.dl-term-copy:hover {
  background: rgba(255, 255, 255, 0.15);
}

.dl-term-body {
  padding: 13px 14px;
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.dl-term-line {
  display: flex;
  align-items: flex-start;
  gap: 8px;
}

.dl-term-prompt {
  color: #4cc2ff;
  font-family: Consolas, monospace;
  font-size: 13px;
  user-select: none;
}

.dl-term-line code {
  font-family: 'Cascadia Code', Consolas, monospace;
  font-size: 12.5px;
  line-height: 1.55;
  color: #e8e8ec;
  word-break: break-all;
  user-select: all;
}

.dl-secondary-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
  margin-bottom: 16px;
}

.dl-preview-warn {
  margin: 0 0 12px;
  font-size: 12.5px;
  line-height: 1.55;
  color: #8f5700;
}

.dl-preview-btns {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.dl-preview-btns .dl-alt-btn {
  padding: 6px 14px;
}

.dl-sub-link {
  display: inline-block;
  font-size: 13px;
  color: var(--accent-base, #0078d4);
  text-decoration: none;
}

.dl-sub-link:hover {
  text-decoration: underline;
}

.dl-more-card h2 {
  margin-bottom: 12px;
}

.dl-source-rows {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.dl-source-row {
  display: grid;
  grid-template-columns: 128px 1fr 20px;
  align-items: center;
  gap: 10px;
  padding: 9px 10px;
  border-radius: 6px;
  text-decoration: none;
  transition: background-color 0.15s ease;
}

.dl-source-row:hover {
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.08));
  text-decoration: none;
}

.dl-source-name {
  font-size: 13px;
  font-weight: 600;
  color: var(--text-primary);
}

.dl-source-desc {
  font-size: 12px;
  color: var(--text-tertiary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.dl-source-arrow {
  font-size: 14px;
  color: var(--text-tertiary);
  text-align: right;
}

.dl-bottom-grid {
  display: grid;
  grid-template-columns: 5fr 7fr;
  gap: 16px;
  align-items: start;
}

.dl-sys-card h2 {
  margin-bottom: 12px;
}

.dl-sys-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 13px;
}

.dl-sys-table th,
.dl-sys-table td {
  padding: 10px 4px;
  text-align: left;
  border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
  vertical-align: top;
  line-height: 1.5;
}

.dl-sys-table tr:last-child th,
.dl-sys-table tr:last-child td {
  border-bottom: 0;
}

.dl-sys-table th {
  width: 34%;
  font-weight: 600;
  color: var(--text-primary);
}

.dl-sys-table td {
  color: var(--text-secondary);
  font-weight: 400;
}

.dl-faq-section h2 {
  margin-bottom: 12px;
  padding-left: 2px;
}

.dl-faq-list {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.dl-faq-item {
  padding: 0;
  overflow: hidden;
}

.dl-faq-item summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 15px 20px;
  cursor: pointer;
  list-style: none;
  font-size: 13.5px;
  font-weight: 600;
  color: var(--text-primary);
  user-select: none;
  transition: background-color 0.15s ease;
}

.dl-faq-item summary::-webkit-details-marker {
  display: none;
}

.dl-faq-item summary:hover {
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.05));
}

.dl-faq-chevron {
  flex-shrink: 0;
  color: var(--text-tertiary);
  transition: transform 0.18s ease;
}

.dl-faq-item[open] .dl-faq-chevron {
  transform: rotate(180deg);
}

.dl-faq-body {
  padding: 0 20px 16px;
  font-size: 13px;
  line-height: 1.65;
  color: var(--text-secondary);
}

.dl-faq-body p {
  margin: 0;
}

.dl-faq-cmd {
  margin-top: 10px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 8px;
  padding: 9px 12px;
  border-radius: 6px;
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.08));
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.16));
}

.dl-faq-cmd code {
  font-family: 'Cascadia Code', Consolas, monospace;
  font-size: 12px;
  color: var(--text-primary);
  word-break: break-all;
}

.dl-faq-copy {
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.25));
  background: var(--ctrl-fill-default, #fff);
  color: var(--text-primary);
  border-radius: 5px;
  padding: 3px 10px;
  font-size: 12px;
  cursor: pointer;
}

@media (max-width: 1080px) {
  .dl-cards {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
  .dl-card:last-child {
    grid-column: span 2;
  }
  .dl-duo,
  .dl-secondary-grid,
  .dl-bottom-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 720px) {
  .dl-cards {
    grid-template-columns: 1fr;
  }
  .dl-card:last-child {
    grid-column: auto;
  }
  .dl-toolbar-arch {
    align-items: flex-start;
  }
  .dl-pan-card {
    padding: 18px;
  }
  .dl-pan-grid {
    grid-template-columns: 1fr;
  }
  .dl-source-row {
    grid-template-columns: 1fr 16px;
  }
  .dl-source-desc {
    grid-column: 1 / -1;
    grid-row: 2;
    white-space: normal;
  }
}

@media (prefers-reduced-motion: reduce) {
  .dl-seg-btn,
  .dl-primary-btn,
  .dl-alt-btn,
  .dl-pan-btn,
  .dl-faq-chevron {
    transition: none;
  }
}
</style>
