<template>
  <div class="docs-page">
    <WinNavigationView
      class="docs-subnav"
      :SelectedItem="selectedDocItem"
      :MenuItems="docNavItems"
      PaneDisplayMode="Auto"
      v-model:IsPaneOpen="paneOpen"
      :IsSettingsVisible="false"
      :IsPaneToggleButtonVisible="true"
      IsBackButtonVisible="Collapsed"
      :AlwaysShowHeader="false"
      :OpenPaneLength="256"
      :CompactPaneLength="48"
      @ItemInvoked="onDocNavInvoked">
      <template #ContentOverlay>
        <Transition name="docs-scrim-fade">
          <div v-if="showOverlayScrim" class="docs-scrim"></div>
        </Transition>
      </template>
      <div ref="bodyRef" class="docs-body-wrap">
        <WinScrollViewer class="docs-content-scroll" VerticalScrollBarVisibility="Auto" VerticalScrollMode="Auto">
          <div class="docs-layout" :class="{ 'has-toc': toc.length > 1 }">
            <article class="docs-content docs-article">
              <template v-if="isValidDoc">
                <header class="docs-content-header">
                  <nav class="docs-breadcrumb" aria-label="breadcrumb">
                    <span>{{ currentCatTitle }}</span>
                    <span class="docs-crumb-sep" aria-hidden="true">/</span>
                    <span class="docs-crumb-current">{{ currentDocTitle }}</span>
                  </nav>
                  <h1>{{ currentDocTitle }}</h1>
                  <p v-if="isZh && currentDescription" class="docs-lead">{{ currentDescription }}</p>
                </header>

                <!-- 非中文界面下的原文语言提示 -->
                <div v-if="!isZh" class="docs-lang-note" role="note">
                  <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                    <circle cx="8" cy="8" r="6.5" stroke="currentColor" stroke-width="1.3"/>
                    <path d="M8 7.4v4M8 4.8v.4" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/>
                  </svg>
                  <span>{{ t('docs.chineseOnly') }}</span>
                </div>

                <!-- 窄/中屏内联可折叠目录 -->
                <details v-if="toc.length > 1" class="docs-toc-inline">
                  <summary>
                    <span>{{ t('docs.toc') }}</span>
                    <span class="docs-toc-count">{{ toc.length }}</span>
                  </summary>
                  <ul>
                    <li v-for="h in toc" :key="h.id" :class="{ 'is-sub': h.depth === 3 }">
                      <a :href="`#${h.id}`" :class="{ active: activeHeadingId === h.id }" @click.prevent="scrollToHeading(h.id)">{{ h.text }}</a>
                    </li>
                  </ul>
                </details>

                <div v-if="docLoading && !renderedDoc.html" class="docs-loading" aria-live="polite">
                  <div class="docs-skeleton-line w-60"></div>
                  <div class="docs-skeleton-line"></div>
                  <div class="docs-skeleton-line w-85"></div>
                  <div class="docs-skeleton-line w-70"></div>
                </div>
                <div v-else class="docs-markdown" @click="onArticleClick" v-html="renderedDoc.html"></div>

                <!-- 上一篇 / 下一篇 -->
                <nav v-if="adjacent.prev || adjacent.next" class="docs-pager" aria-label="prev-next">
                  <router-link v-if="adjacent.prev" :to="adjacent.prev.path" class="docs-pager-card prev">
                    <span class="docs-pager-label">
                      <svg width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                        <path d="M9.5 3.5L5 8l4.5 4.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
                      </svg>
                      {{ t('docs.prev') }}
                    </span>
                    <span class="docs-pager-title">{{ adjacent.prev.title }}</span>
                  </router-link>
                  <div v-else class="docs-pager-spacer"></div>

                  <router-link v-if="adjacent.next" :to="adjacent.next.path" class="docs-pager-card next">
                    <span class="docs-pager-label">
                      {{ t('docs.next') }}
                      <svg width="14" height="14" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                        <path d="M6.5 3.5L11 8l-4.5 4.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"/>
                      </svg>
                    </span>
                    <span class="docs-pager-title">{{ adjacent.next.title }}</span>
                  </router-link>
                  <div v-else class="docs-pager-spacer"></div>
                </nav>
              </template>

              <!-- 无效文档路径友好空态（不静默跳走） -->
              <div v-else class="docs-not-found">
                <div class="docs-nf-icon" aria-hidden="true">
                  <svg width="30" height="30" viewBox="0 0 24 24" fill="none">
                    <path d="M6 3.5h8l4 4v13H6v-17z" stroke="currentColor" stroke-width="1.5" stroke-linejoin="round"/>
                    <path d="M14 3.5v4h4M9.5 12.5h5M9.5 16h3.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/>
                  </svg>
                </div>
                <h1>{{ t('docs.notFound') }}</h1>
                <p>{{ t('docs.notFoundDesc') }}</p>
                <router-link :to="defaultDocPath" class="docs-nf-btn">{{ defaultDocTitle }}</router-link>
              </div>
            </article>

            <!-- 宽屏右侧吸顶页内目录 -->
            <aside v-if="toc.length > 1" ref="tocAsideRef" class="docs-toc-aside" aria-label="on-this-page">
              <div class="docs-toc-sticky" :style="{ transform: `translate3d(0, ${tocOffsetY}px, 0)` }">
                <div class="docs-toc-title">{{ t('docs.toc') }}</div>
                <ul class="docs-toc-list">
                  <li v-for="h in toc" :key="h.id" :class="{ 'is-sub': h.depth === 3 }">
                    <a :href="`#${h.id}`" :class="{ active: activeHeadingId === h.id }" @click.prevent="scrollToHeading(h.id)">{{ h.text }}</a>
                  </li>
                </ul>
              </div>
            </aside>
          </div>
        </WinScrollViewer>
      </div>
    </WinNavigationView>
  </div>
</template>

<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { marked } from 'marked';
import WinScrollViewer from '../../components/WinScrollViewer.vue';
import WinNavigationView from '../../components/WinNavigationView.vue';
import { getDocCategories, findDocByPath, getAdjacentDocs, getDefaultDocForCategory } from '../services/docsService';
import { useSiteI18n } from '../i18n';

const { t, isZh } = useSiteI18n();
const route = useRoute();
const router = useRouter();

/* ---------------- 文档原文按篇懒加载（Vite 为每篇 md 拆独立小 chunk） ---------------- */

// 本文件位于 src/site/pages/，真实 md 位于 src/docs/（上两级）
const docLoaders = import.meta.glob('../../docs/**/*.md', { query: '?raw', import: 'default' });
const docCache = new Map();

const loadDocRaw = async (cat, file) => {
  const key = `${cat}/${file}`;
  if (docCache.has(key)) return docCache.get(key);
  const loader = docLoaders[`../../docs/${key}.md`];
  if (!loader) return null;
  const raw = await loader();
  docCache.set(key, raw);
  return raw;
};

const rawContent = ref('');
const docLoading = ref(false);
const docLoadError = ref(false);
const bodyRef = ref(null);
const tocAsideRef = ref(null);
const tocOffsetY = ref(0);

/* ---------------- 响应式目录与当前篇目 ---------------- */

const categories = computed(() => getDocCategories());

const currentCat = computed(() => {
  const raw = typeof route.params.cat === 'string' ? route.params.cat : 'guide';
  return categories.value.some((c) => c.id === raw) ? raw : 'guide';
});

const requestedFile = computed(() =>
  typeof route.params.file === 'string' && route.params.file ? route.params.file : ''
);

const defaultFileForCat = (catId) => {
  const group = categories.value.find((c) => c.id === catId);
  return group?.files?.[0]?.file || '';
};

const currentFile = computed(() => requestedFile.value || defaultFileForCat(currentCat.value));

const isValidDoc = computed(() =>
  Boolean(currentFile.value && findDocByPath(currentCat.value, currentFile.value))
);

const currentCatTitle = computed(() =>
  categories.value.find((c) => c.id === currentCat.value)?.title ?? ''
);

const currentDocMeta = computed(() => findDocByPath(currentCat.value, currentFile.value));
const currentDocTitle = computed(() => currentDocMeta.value?.title ?? currentFile.value);
const currentDescription = computed(() => currentDocMeta.value?.description ?? '');

const defaultDocPath = computed(() => {
  const fallback = getDefaultDocForCategory('guide') || 'guide/getting-started';
  return `/${fallback}`;
});

const defaultDocTitle = computed(() => {
  const group = categories.value.find((c) => c.id === 'guide');
  return group?.files?.[0]?.title ?? '快速开始';
});

const adjacent = computed(() => getAdjacentDocs(currentCat.value, currentFile.value));

const docNavItems = computed(() =>
  categories.value.map((cat) => ({
    Content: cat.title,
    Icon: '\uE8A5',
    Tag: `group-${cat.id}`,
    SelectsOnInvoked: false,
    MenuItems: cat.files.map((f) => ({
      Tag: `${cat.id}/${f.file}`,
      cat: cat.id,
      file: f.file,
      Content: f.title,
      Icon: '\uE8A5'
    }))
  }))
);

const selectedDocItem = computed(() => {
  const tag = `${currentCat.value}/${currentFile.value}`;
  for (const group of docNavItems.value) {
    const item = group.MenuItems.find((entry) => entry.Tag === tag);
    if (item) return item;
  }
  return null;
});

const goDoc = (cat, file) => {
  if (cat === currentCat.value && file === currentFile.value) {
    if (overlayWidth.value) paneOpen.value = false;
    return;
  }
  router.push({ name: 'docs', params: { cat, file } });
};

const onDocNavInvoked = ({ InvokedItemContainer }) => {
  const item = InvokedItemContainer;
  if (!item || !item.Tag || item.SelectsOnInvoked === false) return;
  if (item.cat && item.file) goDoc(item.cat, item.file);
};

/* ---------------- 面板状态与半透明抽屉遮罩（WinNavigationView Auto 原生响应式布局） ---------------- */

const paneOpen = ref(true);
const overlayWidth = ref(false); // < 1008px 时组件解析为 LeftCompact / LeftMinimal 悬浮面板

try {
  const saved = localStorage.getItem('docs-pane-open');
  paneOpen.value = saved === null ? true : saved !== 'false';
} catch {
  // 隐私模式禁用 localStorage 时使用默认值
}

const showOverlayScrim = computed(() => overlayWidth.value && paneOpen.value);

watch(paneOpen, (open) => {
  // 只持久化宽屏常驻面板的用户偏好，窄屏抽屉临时开关不污染桌面记忆
  if (overlayWidth.value) return;
  try {
    localStorage.setItem('docs-pane-open', String(open));
  } catch {
    // ignore storage quota / privacy mode
  }
});

const onWindowResize = () => {
  overlayWidth.value = window.innerWidth < 1008;
  nextTick(updateActiveHeading);
};

/* ---------------- Markdown 渲染（单 H1、InfoBar Callout、代码复制头、表格横滑包裹、TOC 提取） ---------------- */

const escapeHtml = (str) =>
  String(str ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');

const stripFrontmatter = (raw) => {
  const match = /^---\r?\n[\s\S]*?\r?\n---\r?\n?/.exec(raw);
  return match ? raw.slice(match[0].length) : raw;
};

const CALLOUT_META = {
  tip: { zh: '提示', en: 'Tip', icon: '<path d="M8 2.5a4 4 0 0 0-2.3 7.26c.35.25.55.65.55 1.07h3.5c0-.42.2-.82.55-1.07A4 4 0 0 0 8 2.5zM6.5 12.5h3M6.8 14h2.4" stroke="currentColor" stroke-width="1.25" stroke-linecap="round" stroke-linejoin="round"/>' },
  info: { zh: '说明', en: 'Note', icon: '<circle cx="8" cy="8" r="5.6" stroke="currentColor" stroke-width="1.25"/><path d="M8 7.3v3.6M8 4.9v.3" stroke="currentColor" stroke-width="1.35" stroke-linecap="round"/>' },
  warning: { zh: '注意', en: 'Caution', icon: '<path d="M8 2.6L14.2 13H1.8L8 2.6z" stroke="currentColor" stroke-width="1.25" stroke-linejoin="round"/><path d="M8 6.4v3.2M8 11v.2" stroke="currentColor" stroke-width="1.35" stroke-linecap="round"/>' },
  danger: { zh: '重要', en: 'Important', icon: '<circle cx="8" cy="8" r="5.6" stroke="currentColor" stroke-width="1.25"/><path d="M5.8 5.8l4.4 4.4M10.2 5.8l-4.4 4.4" stroke="currentColor" stroke-width="1.3" stroke-linecap="round"/>' }
};

const calloutToHtml = (typeRaw, titleRaw, bodyRaw, zhLocale) => {
  const key = String(typeRaw || 'info').toLowerCase();
  const meta = CALLOUT_META[key] || CALLOUT_META.info;
  const title = String(titleRaw || '').trim() || (zhLocale ? meta.zh : meta.en);
  const innerHtml = marked.parse(bodyRaw.trim(), { gfm: true, async: false });
  return `<div class="docs-callout docs-callout-${key}"><span class="docs-callout-icon" aria-hidden="true"><svg width="17" height="17" viewBox="0 0 16 16" fill="none">${meta.icon}</svg></span><div class="docs-callout-content"><div class="docs-callout-title">${escapeHtml(title)}</div><div class="docs-callout-body">${innerHtml}</div></div></div>`;
};

const rewriteLinks = (md, cat) => {
  return md
    .replace(/\]\(\.\.\/(guide|tools|tutorials|dev)\/([a-z0-9-]+)\.md(#[^)\s]*)?\)/g, '](/$1/$2$3)')
    .replace(/\]\(\.\/(guide|tools|tutorials|dev)\/([a-z0-9-]+)\.md(#[^)\s]*)?\)/g, '](/$1/$2$3)')
    .replace(/\]\(\/((?:guide|tools|tutorials|dev)\/[a-z0-9-]+)\.md(#[^)\s]*)?\)/g, '](/$1$2)')
    .replace(/\]\((?:\.\/)?([a-z0-9-]+)\.md(#[^)\s]*)?\)/g, (_, f, hash) => `](/${cat}/${f}${hash || ''})`);
};

const slugify = (text, usedIds) => {
  const base = String(text || '')
    .trim()
    .toLowerCase()
    .replace(/<[^>]+>/g, '')
    .replace(/[^\w\u4e00-\u9fa5]+/g, '-')
    .replace(/^-+|-+$/g, '') || 'section';
  let id = base;
  let n = 1;
  while (usedIds.has(id)) {
    id = `${base}-${n++}`;
  }
  usedIds.add(id);
  return id;
};

const renderedDoc = computed(() => {
  const raw = rawContent.value;
  if (!raw || !isValidDoc.value || docLoadError.value) return { html: '', toc: [] };

  let md = stripFrontmatter(raw).trim();
  // 去掉正文中与页头重复的 H1，保证页面唯一 H1 与干净视觉
  md = md.replace(/^#\s+[^\n]+\r?\n+/, '');

  md = rewriteLinks(md, currentCat.value);
  const zhLocale = isZh.value;

  const toc = [];
  const usedIds = new Set();

  const renderer = new marked.Renderer();

  renderer.heading = function ({ tokens, depth }) {
    const inlineHtml = this.parser.parseInline(tokens);
    const plainText = tokens.map((tk) => tk.raw || tk.text || '').join('');
    const textOnly = plainText.replace(/[*_`[\]()]/g, '').trim();
    const id = slugify(textOnly, usedIds);
    if (depth === 2 || depth === 3) {
      toc.push({ id, text: textOnly, depth });
    }
    const anchor = `<a class="docs-anchor" href="#${id}" aria-hidden="true">#</a>`;
    return `<h${depth} id="${id}">${inlineHtml}${anchor}</h${depth}>`;
  };

  renderer.code = function ({ text, lang }) {
    const label = String(lang || '').trim().split(/\s+/)[0] || 'text';
    return `<div class="docs-code"><div class="docs-code-head"><span class="docs-code-lang">${escapeHtml(label)}</span><button type="button" class="docs-code-btn" data-code-copy>${escapeHtml(t('docs.copy'))}</button></div><pre><code>${escapeHtml(text)}</code></pre></div>`;
  };

  renderer.link = function ({ href, title, tokens }) {
    const inner = this.parser.parseInline(tokens);
    const safeHref = escapeHtml(href || '');
    const titleAttr = title ? ` title="${escapeHtml(title)}"` : '';
    if (/^https?:\/\//i.test(href || '')) {
      return `<a href="${safeHref}"${titleAttr} target="_blank" rel="noopener noreferrer">${inner}</a>`;
    }
    return `<a href="${safeHref}"${titleAttr}>${inner}</a>`;
  };

  // 先将 ::: callout 语法转成 HTML（内部 markdown 已预渲染为 HTML，marked 原生 HTML 块原样透传）
  md = md.replace(/:::\s*(\w+)([^\n]*)\r?\n([\s\S]*?)\r?\n\s*:::/g, (_, type, title, body) =>
    '\n\n' + calloutToHtml(type, title, body, zhLocale) + '\n\n'
  );

  let html = marked.parse(md, { gfm: true, renderer, async: false });
  // 宽表格外包一层横向滚动容器，避免撑破移动端视口
  html = html.replace(/<table>[\s\S]*?<\/table>/g, (tbl) => `<div class="docs-table-wrap">${tbl}</div>`);

  return { html, toc };
});

const toc = computed(() => renderedDoc.value.toc);
const activeHeadingId = ref('');

/* ---------------- 异步加载当前篇目（防竞态 + 预取相邻篇） ---------------- */

watch([currentCat, currentFile, isValidDoc], async ([cat, file, valid], _, onCleanup) => {
  activeHeadingId.value = '';
  if (!valid) {
    rawContent.value = '';
    docLoading.value = false;
    docLoadError.value = false;
    return;
  }
  let cancelled = false;
  onCleanup(() => { cancelled = true; });

  docLoadError.value = false;
  if (!docCache.has(`${cat}/${file}`)) {
    docLoading.value = true;
  }

  try {
    const raw = await loadDocRaw(cat, file);
    if (cancelled) return;
    rawContent.value = raw || '';
    docLoadError.value = !raw;
    docLoading.value = false;

    // 后台静默预取上一/下一篇，点击下一篇秒开
    const adj = getAdjacentDocs(cat, file);
    for (const item of [adj.prev, adj.next]) {
      if (item) {
        const [c, f] = item.path.slice(1).split('/');
        loadDocRaw(c, f).catch(() => {});
      }
    }

    nextTick(() => {
      scrollToTop();
      bindScrollSpy();
    });
  } catch {
    if (cancelled) return;
    docLoading.value = false;
    docLoadError.value = true;
    rawContent.value = '';
  }
}, { immediate: true });

// 分类根路径或未带 file 时规范化 URL；窄屏抽屉打开时切换文档自动关闭抽屉
watch(() => route.fullPath, () => {
  if (overlayWidth.value && paneOpen.value) paneOpen.value = false;
  if (route.name === 'docs' && !route.params.file) {
    router.replace({ name: 'docs', params: { cat: currentCat.value, file: defaultFileForCat(currentCat.value) } });
  }
}, { immediate: true });

/* ---------------- 滚动高亮 TOC 与吸顶联动（自定义合成位移吸顶，免疫 contain:content 干扰） ---------------- */

let boundScroller = null;
let scrollRaf = 0;
let cachedHeadings = [];

const getScroller = () =>
  bodyRef.value ? bodyRef.value.querySelector('.win-scroll-viewer-viewport') : null;

const scrollToTop = () => {
  const scroller = getScroller();
  if (scroller) scroller.scrollTop = 0;
};

const cacheHeadingEls = () => {
  const article = bodyRef.value?.querySelector('.docs-article');
  if (!article) {
    cachedHeadings = [];
    return;
  }
  cachedHeadings = toc.value
    .map((item) => article.querySelector(`#${CSS.escape(item.id)}`))
    .filter(Boolean);
};

const updateActiveHeading = () => {
  scrollRaf = 0;
  const scroller = getScroller();
  const article = bodyRef.value?.querySelector('.docs-article');
  if (!scroller || !article) return;
  const topBoundary = scroller.getBoundingClientRect().top + 96;

  if (cachedHeadings.length !== toc.value.length) cacheHeadingEls();

  let currentId = toc.value[0]?.id || '';
  cachedHeadings.forEach((el, idx) => {
    if (el.getBoundingClientRect().top <= topBoundary && toc.value[idx]) {
      currentId = toc.value[idx].id;
    }
  });
  activeHeadingId.value = currentId;

  // 右侧 TOC 吸顶位移（模拟 position: sticky; top: 20px，含文章底部约束）
  const aside = tocAsideRef.value;
  const layout = aside?.parentElement;
  if (aside && layout && aside.getBoundingClientRect().width > 0) {
    const scrollerTop = scroller.getBoundingClientRect().top;
    const asideRect = aside.getBoundingClientRect();
    const layoutBottom = layout.getBoundingClientRect().bottom;
    const gapTop = 32;
    // asideRect.top 已经包含了当前 tocOffsetY 造成的位移，先还原为未偏移时的原始位置
    const naturalAsideTop = asideRect.top;
    const targetVisualTop = scrollerTop + gapTop;
    let offset = Math.max(0, targetVisualTop - naturalAsideTop);
    const maxOffset = Math.max(0, layoutBottom - aside.offsetHeight - naturalAsideTop - gapTop);
    if (offset > maxOffset) offset = maxOffset;
    tocOffsetY.value = Math.round(offset * 10) / 10;
  }
};

const onScrollSpy = () => {
  if (scrollRaf) return;
  scrollRaf = requestAnimationFrame(updateActiveHeading);
};

const bindScrollSpy = () => {
  if (boundScroller) {
    boundScroller.removeEventListener('scroll', onScrollSpy);
    boundScroller = null;
  }
  const scroller = getScroller();
  if (scroller) {
    scroller.addEventListener('scroll', onScrollSpy, { passive: true });
    boundScroller = scroller;
  }
};

const scrollToHeading = (id) => {
  const scroller = getScroller();
  const article = bodyRef.value?.querySelector('.docs-article');
  const el = article?.querySelector(`#${CSS.escape(decodeURIComponent(id))}`);
  if (!el) return;
  const reduce = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
  const behavior = reduce ? 'auto' : 'smooth';
  if (scroller) {
    const top = el.getBoundingClientRect().top - scroller.getBoundingClientRect().top + scroller.scrollTop - 20;
    scroller.scrollTo({ top, behavior });
  } else {
    el.scrollIntoView({ behavior, block: 'start' });
  }
  activeHeadingId.value = decodeURIComponent(id);
};

/* ---------------- 文章内事件委托：复制代码 & 无刷新站内跳转 ---------------- */

const copyText = async (text) => {
  try {
    if (navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(text);
      return true;
    }
  } catch {
    // fall through to execCommand
  }
  try {
    const ta = document.createElement('textarea');
    ta.value = text;
    ta.style.position = 'fixed';
    ta.style.opacity = '0';
    document.body.appendChild(ta);
    ta.select();
    const ok = document.execCommand('copy');
    document.body.removeChild(ta);
    return ok;
  } catch {
    return false;
  }
};

const onArticleClick = (event) => {
  const target = event.target;
  if (!(target instanceof Element)) return;

  const copyBtn = target.closest('[data-code-copy]');
  if (copyBtn) {
    const block = copyBtn.closest('.docs-code');
    const codeText = block?.querySelector('code')?.textContent || '';
    copyText(codeText).then((ok) => {
      if (!ok) return;
      clearTimeout(copyBtn._timer);
      copyBtn.textContent = t('docs.copied');
      copyBtn.classList.add('copied');
      copyBtn._timer = setTimeout(() => {
        if (!document.contains(copyBtn)) return;
        copyBtn.textContent = t('docs.copy');
        copyBtn.classList.remove('copied');
      }, 1600);
    });
    return;
  }

  const anchor = target.closest('a[href]');
  if (!anchor) return;
  const href = anchor.getAttribute('href') || '';
  if (href.startsWith('#')) {
    event.preventDefault();
    scrollToHeading(href.slice(1));
    return;
  }
  // 正文内带 href="#..." 的标题锚点链接由上面的 # 分支处理；站内路径走 router 无刷新跳转
  if (href.startsWith('/') && !href.startsWith('//')) {
    event.preventDefault();
    if (overlayWidth.value) paneOpen.value = false;
    router.push(href).catch(() => {});
  }
};

/* ---------------- 生命周期与 SEO ---------------- */

onMounted(() => {
  if (typeof window !== 'undefined') {
    onWindowResize();
    if (overlayWidth.value) paneOpen.value = false;
    window.addEventListener('resize', onWindowResize, { passive: true });
    nextTick(() => {
      bindScrollSpy();
      updateActiveHeading();
    });
  }
});

onBeforeUnmount(() => {
  if (boundScroller) boundScroller.removeEventListener('scroll', onScrollSpy);
  if (scrollRaf) cancelAnimationFrame(scrollRaf);
  window.removeEventListener('resize', onWindowResize);
});

watch([currentDocTitle, currentCatTitle, isValidDoc, isZh], () => {
  const siteSuffix = isZh.value ? '图吧工具箱CE文档' : 'Tuba Toolbox CE Docs';
  const title = isValidDoc.value
    ? `${currentDocTitle.value} - ${siteSuffix}`
    : `${t('docs.notFound')} - ${siteSuffix}`;
  document.title = title;
  const desc = isValidDoc.value && currentDescription.value
    ? currentDescription.value
    : t('docs.notFoundDesc');
  const canonicalUrl = `https://tubawinui3.cn/${currentCat.value}/${currentFile.value}`;
  const setMeta = (key, content, attr = 'name') => {
    let el = document.head.querySelector(`meta[${attr}="${key}"]`);
    if (!el) {
      el = document.createElement('meta');
      el.setAttribute(attr, key);
      document.head.appendChild(el);
    }
    el.setAttribute('content', content);
  };
  setMeta('description', desc);
  setMeta('og:title', title, 'property');
  setMeta('og:description', desc, 'property');
  setMeta('og:url', canonicalUrl, 'property');
  let canonical = document.head.querySelector('link[rel="canonical"]');
  if (!canonical) {
    canonical = document.createElement('link');
    canonical.setAttribute('rel', 'canonical');
    document.head.appendChild(canonical);
  }
  canonical.setAttribute('href', canonicalUrl);
}, { immediate: true });
</script>

<style scoped>
.docs-page {
  position: relative;
  display: flex;
  width: 100%;
  height: 100%;
  min-width: 0;
  min-height: 0;
  overflow: hidden;
}

.docs-subnav {
  width: 100%;
  height: 100%;
  min-width: 0;
  min-height: 0;
}

.docs-subnav :deep(.win-nav-left-panel) {
  border-right: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
  background: var(--layer-bg, var(--card-bg));
}

.docs-subnav :deep(.win-nav-item-header) {
  padding-left: 16px;
}

.docs-subnav :deep(.win-nav-item-header .win-text-block) {
  font-size: 13px;
  font-weight: 600;
  color: var(--text-primary);
}

/* 正文滚动承载容器 */
.docs-body-wrap {
  width: 100%;
  height: 100%;
  min-width: 0;
  min-height: 0;
  display: flex;
  flex-direction: column;
}

.docs-content-scroll {
  flex: 1 1 auto;
  width: 100%;
  min-width: 0;
  min-height: 0;
}

.docs-layout {
  display: flex;
  align-items: flex-start;
  justify-content: center;
  gap: 40px;
  max-width: 1160px;
  margin: 0 auto;
  padding: 0 20px 0 0;
  box-sizing: border-box;
}

.docs-content {
  flex: 1 1 auto;
  min-width: 0;
  max-width: 820px;
  margin: 0 auto;
  padding: 32px 36px 72px 40px;
  box-sizing: border-box;
}

.docs-layout.has-toc .docs-content {
  margin: 0;
  flex: 0 1 800px;
}

/* ---------- 面包屑与文章头部 ---------- */

.docs-narrow-bar {
  display: none;
}

.docs-drawer-btn {
  display: none;
}

.docs-narrow-crumb {
  display: none;
}

.docs-content-header {
  margin-bottom: 22px;
}

.docs-breadcrumb {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 10px;
  font-size: 12.5px;
  color: var(--text-secondary);
}

.docs-crumb-sep {
  opacity: 0.55;
}

.docs-crumb-current {
  color: var(--text-secondary);
}

.docs-content-header h1 {
  margin: 0;
  font-size: 30px;
  font-weight: 600;
  line-height: 1.3;
  letter-spacing: -0.4px;
  color: var(--text-primary);
}

.docs-lead {
  margin: 12px 0 0 0;
  font-size: 15px;
  line-height: 1.65;
  color: var(--text-secondary);
}

.docs-lang-note {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  margin: 0 0 22px 0;
  padding: 11px 14px;
  border-radius: 6px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.18));
  border-left: 3px solid var(--accent-base);
  background: color-mix(in srgb, var(--accent-base) 6%, var(--card-bg));
  color: var(--text-secondary);
  font-size: 13px;
  line-height: 1.55;
}

.docs-lang-note svg {
  flex: 0 0 auto;
  margin-top: 2px;
  color: var(--accent-base);
}

/* ---------- 内联 TOC（中小屏折叠面板） ---------- */

.docs-toc-inline {
  margin: 0 0 24px 0;
  padding: 10px 16px;
  border-radius: 6px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.18));
  background: var(--card-bg);
}

.docs-toc-inline summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  font-size: 13.5px;
  font-weight: 600;
  color: var(--text-primary);
  cursor: pointer;
  list-style: none;
}

.docs-toc-inline summary::-webkit-details-marker {
  display: none;
}

.docs-toc-count {
  font-size: 12px;
  font-weight: 500;
  color: var(--text-tertiary);
  padding: 0 7px;
  border-radius: 99px;
  background: var(--subtle-secondary);
}

.docs-toc-inline ul {
  list-style: none;
  margin: 10px 0 2px 0;
  padding: 8px 0 0 0;
  border-top: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.12));
}

.docs-toc-inline li {
  margin: 2px 0;
}

.docs-toc-inline li.is-sub {
  padding-left: 16px;
}

.docs-toc-inline a {
  display: block;
  padding: 4px 8px;
  border-radius: 4px;
  font-size: 13px;
  color: var(--text-secondary);
  text-decoration: none;
}

.docs-toc-inline a:hover {
  color: var(--text-primary);
  background: var(--subtle-secondary);
}

.docs-toc-inline a.active {
  color: var(--accent-base);
  font-weight: 600;
}

/* ---------- 右侧吸顶 TOC ---------- */

.docs-toc-aside {
  flex: 0 0 208px;
  width: 208px;
  display: none;
  box-sizing: border-box;
}

.docs-toc-sticky {
  position: relative;
  padding-left: 14px;
  border-left: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
  will-change: transform;
}

.docs-toc-title {
  margin-bottom: 10px;
  font-size: 12px;
  font-weight: 600;
  letter-spacing: 0.4px;
  color: var(--text-primary);
  text-transform: uppercase;
}

.docs-toc-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.docs-toc-list li.is-sub a {
  padding-left: 12px;
  font-size: 12px;
}

.docs-toc-list a {
  position: relative;
  display: block;
  padding: 4px 8px;
  border-radius: 4px;
  font-size: 12.5px;
  line-height: 18px;
  color: var(--text-secondary);
  text-decoration: none;
  overflow: hidden;
  text-overflow: ellipsis;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  transition: color 120ms ease, background-color 120ms ease;
}

.docs-toc-list a:hover {
  color: var(--text-primary);
  background: var(--subtle-secondary);
}

.docs-toc-list a.active {
  color: var(--accent-base);
  font-weight: 600;
}

.docs-toc-list a.active::before {
  content: '';
  position: absolute;
  left: -15px;
  top: 6px;
  bottom: 6px;
  width: 2.5px;
  border-radius: 2px;
  background: var(--accent-base);
}

@media (min-width: 1280px) {
  .docs-layout.has-toc .docs-toc-aside {
    display: block;
  }

  /* 宽屏右侧已常驻本页目录，隐藏正文内联折叠条避免重复 */
  .docs-toc-inline {
    display: none;
  }
}

/* ---------- Markdown 正文排版（Fluent Typography） ---------- */

.docs-markdown {
  color: var(--text-primary);
  font-size: 15px;
  line-height: 1.75;
  word-break: break-word;
  overflow-wrap: anywhere;
}

.docs-markdown :deep(h2) {
  margin: 34px 0 12px 0;
  padding-bottom: 8px;
  border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
  font-size: 21px;
  font-weight: 600;
  line-height: 1.4;
  letter-spacing: -0.2px;
  color: var(--text-primary);
  scroll-margin-top: 24px;
}

.docs-markdown :deep(h3) {
  margin: 26px 0 10px 0;
  font-size: 17px;
  font-weight: 600;
  line-height: 1.45;
  color: var(--text-primary);
  scroll-margin-top: 24px;
}

.docs-markdown :deep(h4) {
  margin: 20px 0 8px 0;
  font-size: 15px;
  font-weight: 600;
  color: var(--text-primary);
}

.docs-markdown :deep(.docs-anchor) {
  margin-left: 8px;
  font-size: 0.85em;
  font-weight: 400;
  color: var(--accent-base);
  opacity: 0;
  text-decoration: none !important;
  transition: opacity 0.15s ease;
}

.docs-markdown :deep(h2:hover .docs-anchor),
.docs-markdown :deep(h3:hover .docs-anchor) {
  opacity: 1;
}

.docs-markdown :deep(p) {
  margin: 12px 0;
}

.docs-markdown :deep(ul),
.docs-markdown :deep(ol) {
  margin: 12px 0;
  padding-left: 24px;
}

.docs-markdown :deep(li) {
  margin: 5px 0;
}

.docs-markdown :deep(li > ul),
.docs-markdown :deep(li > ol) {
  margin: 4px 0;
}

.docs-markdown :deep(a) {
  color: var(--accent-base);
  text-decoration: none;
}

.docs-markdown :deep(a:hover) {
  text-decoration: underline;
  text-underline-offset: 3px;
}

.docs-markdown :deep(strong) {
  font-weight: 600;
}

.docs-markdown :deep(blockquote) {
  margin: 16px 0;
  padding: 8px 16px;
  border-left: 3px solid var(--accent-base);
  border-radius: 0 6px 6px 0;
  background: var(--subtle-secondary);
  color: var(--text-secondary);
}

.docs-markdown :deep(blockquote p) {
  margin: 4px 0;
}

.docs-markdown :deep(:not(pre) > code) {
  padding: 1.5px 6px;
  border-radius: 4px;
  background: var(--subtle-secondary);
  border: 1px solid rgba(128, 128, 128, 0.14);
  color: var(--text-primary);
  font-family: Consolas, 'Cascadia Code', 'JetBrains Mono', monospace;
  font-size: 0.88em;
}

/* ---------- 代码块（带语言标签与复制按钮） ---------- */

.docs-markdown :deep(.docs-code) {
  --docs-code-bg: #f6f8fa;
  --docs-code-head: #eef1f4;
  margin: 16px 0;
  border-radius: 8px;
  overflow: hidden;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.18));
  background: var(--docs-code-bg);
}

:global(html.theme-dark) .docs-markdown :deep(.docs-code) {
  --docs-code-bg: #1e1e1e;
  --docs-code-head: #2a2a2a;
}

@media (prefers-color-scheme: dark) {
  :global(html:not(.theme-light)) .docs-markdown :deep(.docs-code) {
    --docs-code-bg: #1e1e1e;
    --docs-code-head: #2a2a2a;
  }
}

.docs-markdown :deep(.docs-code-head) {
  display: flex;
  align-items: center;
  justify-content: space-between;
  height: 36px;
  padding: 0 8px 0 14px;
  background: var(--docs-code-head);
  border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
}

.docs-markdown :deep(.docs-code-lang) {
  font-family: Consolas, 'Cascadia Code', monospace;
  font-size: 11.5px;
  font-weight: 600;
  letter-spacing: 0.3px;
  color: var(--text-secondary);
  text-transform: lowercase;
}

.docs-markdown :deep(.docs-code-btn) {
  height: 26px;
  padding: 0 10px;
  border-radius: 4px;
  border: 1px solid transparent;
  background: transparent;
  color: var(--text-secondary);
  font: inherit;
  font-size: 12px;
  cursor: pointer;
  transition: background-color 0.15s ease, color 0.15s ease;
}

.docs-markdown :deep(.docs-code-btn:hover) {
  background: rgba(128, 128, 128, 0.14);
  color: var(--text-primary);
}

.docs-markdown :deep(.docs-code-btn.copied) {
  color: var(--SystemFillColorSuccessBrush, #0f7b0f);
  font-weight: 600;
}

.docs-markdown :deep(pre) {
  margin: 0;
  padding: 14px 16px;
  overflow-x: auto;
  background: transparent !important;
  border: 0 !important;
}

.docs-markdown :deep(pre code) {
  padding: 0 !important;
  border: 0 !important;
  background: transparent !important;
  font-family: Consolas, 'Cascadia Code', 'JetBrains Mono', monospace;
  font-size: 13px;
  line-height: 1.65;
  color: var(--text-primary);
  white-space: pre;
}

/* ---------- 表格横滑包裹 ---------- */

.docs-markdown :deep(.docs-table-wrap) {
  margin: 16px 0;
  overflow-x: auto;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.18));
  border-radius: 6px;
}

.docs-markdown :deep(table) {
  width: 100%;
  min-width: 520px;
  margin: 0;
  border-collapse: collapse;
  font-size: 13.5px;
  line-height: 1.5;
}

.docs-markdown :deep(th),
.docs-markdown :deep(td) {
  padding: 9px 14px;
  border-bottom: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
  text-align: left;
  vertical-align: top;
}

.docs-markdown :deep(th) {
  background: var(--subtle-secondary);
  font-weight: 600;
  color: var(--text-primary);
  white-space: nowrap;
}

.docs-markdown :deep(tr:last-child td) {
  border-bottom: 0;
}

.docs-markdown :deep(tbody tr:hover) {
  background: rgba(128, 128, 128, 0.04);
}

.docs-markdown :deep(img) {
  max-width: 100%;
  height: auto;
  border-radius: 8px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.18));
}

.docs-markdown :deep(hr) {
  border: 0;
  border-top: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
  margin: 28px 0;
}

/* ---------- Fluent InfoBar 风格 Callout ---------- */

.docs-markdown :deep(.docs-callout) {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  margin: 16px 0;
  padding: 12px 16px;
  border-radius: 6px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.16));
  border-left: 3px solid var(--callout-accent, var(--accent-base));
  background: var(--card-bg);
}

.docs-markdown :deep(.docs-callout-icon) {
  flex: 0 0 auto;
  display: flex;
  align-items: center;
  justify-content: center;
  margin-top: 1px;
  color: var(--callout-accent, var(--accent-base));
}

.docs-markdown :deep(.docs-callout-content) {
  flex: 1 1 auto;
  min-width: 0;
}

.docs-markdown :deep(.docs-callout-title) {
  font-size: 14px;
  font-weight: 600;
  line-height: 1.45;
  color: var(--text-primary);
}

.docs-markdown :deep(.docs-callout-body) {
  margin-top: 2px;
  font-size: 13.5px;
  line-height: 1.65;
  color: var(--text-secondary);
}

.docs-markdown :deep(.docs-callout-body p) {
  margin: 4px 0;
  color: inherit;
}

.docs-markdown :deep(.docs-callout-tip) {
  --callout-accent: var(--SystemFillColorSuccessBrush, #0f7b0f);
}

.docs-markdown :deep(.docs-callout-warning) {
  --callout-accent: #c27803;
}

:global(html.theme-dark) .docs-markdown :deep(.docs-callout-warning) {
  --callout-accent: #f8c55a;
}

.docs-markdown :deep(.docs-callout-danger) {
  --callout-accent: var(--SystemFillColorCriticalBrush, #c42b1c);
}

.docs-markdown :deep(.docs-callout-info) {
  --callout-accent: var(--accent-base);
}

/* ---------- 上一篇 / 下一篇 ---------- */

.docs-pager {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
  gap: 16px;
  margin-top: 44px;
  padding-top: 24px;
  border-top: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.14));
}

.docs-pager-card {
  display: flex;
  flex-direction: column;
  gap: 6px;
  padding: 14px 18px;
  border-radius: 8px;
  border: 1px solid var(--card-stroke, rgba(128, 128, 128, 0.18));
  background: var(--card-bg);
  text-decoration: none !important;
  transition: border-color 160ms ease, background-color 160ms ease;
}

.docs-pager-card.next {
  text-align: right;
  align-items: flex-end;
}

.docs-pager-card:hover {
  border-color: color-mix(in srgb, var(--accent-base) 45%, transparent);
  background: var(--subtle-secondary);
}

.docs-pager-label {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  font-size: 12px;
  color: var(--text-secondary);
}

.docs-pager-title {
  font-size: 14.5px;
  font-weight: 600;
  color: var(--text-primary);
  transition: color 150ms ease;
}

.docs-pager-card:hover .docs-pager-title {
  color: var(--accent-base);
}

/* ---------- 加载骨架与未找到 ---------- */

.docs-skeleton-line {
  height: 16px;
  border-radius: 4px;
  background: var(--subtle-secondary);
  margin-bottom: 14px;
  opacity: 0.8;
}

.docs-skeleton-line.w-60 { width: 60%; }
.docs-skeleton-line.w-85 { width: 85%; }
.docs-skeleton-line.w-70 { width: 70%; }

.docs-loading {
  padding-top: 8px;
}

.docs-not-found {
  padding: 56px 24px;
  text-align: center;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 12px;
}

.docs-nf-icon {
  width: 64px;
  height: 64px;
  border-radius: 16px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: color-mix(in srgb, var(--accent-base) 10%, transparent);
  color: var(--accent-base);
  margin-bottom: 6px;
}

.docs-not-found h1 {
  margin: 0;
  font-size: 24px;
  font-weight: 600;
  color: var(--text-primary);
}

.docs-not-found p {
  margin: 0 0 12px 0;
  max-width: 440px;
  font-size: 14px;
  line-height: 1.6;
  color: var(--text-secondary);
}

.docs-nf-btn {
  display: inline-flex;
  align-items: center;
  height: 38px;
  padding: 0 20px;
  border-radius: 6px;
  background: var(--accent-base);
  color: var(--accent-text, #fff);
  font-size: 14px;
  font-weight: 600;
  text-decoration: none !important;
}

.docs-nf-btn:hover {
  background: var(--accent-hover, var(--accent-base));
  color: var(--accent-text, #fff);
}

/* ---------- 悬浮抽屉半透明遮罩（位于组件预留的 ContentOverlay 插槽，z-index 10 低于面板 20） ---------- */

.docs-scrim {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  background: rgba(0, 0, 0, 0.32);
  pointer-events: auto;
  cursor: default;
}

.docs-scrim-fade-enter-active,
.docs-scrim-fade-leave-active {
  transition: opacity 0.2s ease;
}

.docs-scrim-fade-enter-from,
.docs-scrim-fade-leave-to {
  opacity: 0;
}

@media (max-width: 720px) {
  .docs-content {
    padding: 20px 20px 56px 20px;
  }

  /* LeftMinimal 模式原生汉堡按钮悬浮在内容左上角，为其留出 58px 顶部空间避免压住面包屑 */
  .docs-content {
    padding-top: 58px;
  }

  .docs-content-header h1 {
    font-size: 25px;
  }

  .docs-pager {
    grid-template-columns: minmax(0, 1fr);
  }

  .docs-pager-spacer {
    display: none;
  }

  .docs-pager-card.next {
    text-align: left;
    align-items: flex-start;
  }

  .docs-pager-card.next .docs-pager-label {
    flex-direction: row-reverse;
  }
}

@media (prefers-reduced-motion: reduce) {
  .docs-scrim-fade-enter-active,
  .docs-scrim-fade-leave-active,
  .docs-pager-card,
  .docs-pager-title {
    transition: none !important;
  }
}
</style>
