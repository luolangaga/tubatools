import type { Directive } from 'vue';

/**
 * 滚动入场指令（配合 src/styles/reveal.css）
 *
 * - v-reveal                 默认 12px 上浮 + 淡入
 * - v-reveal="i"             显式序号（v-for 列表），同批不再自动分配
 * - v-reveal="{ y, fade, delay, stagger }"  变体：位移 / 仅淡入 / 基础延迟 / 错峰步进
 * - v-reveal-group="40"      容器：仅设置组内错峰步进（默认 40ms）
 *
 * 只有 JS 加上的 .rv-pending 会隐藏元素，基础样式不隐藏，
 * 因此脚本失败、无 IntersectionObserver 或用户开启“减少动态效果”时内容始终可见。
 */

const PENDING_CLASS = 'rv-pending';
const IN_CLASS = 'rv-in';
const FADE_CLASS = 'rv-fade';

interface RevealOptions {
  /** 入场位移（px），默认 12 */
  y?: number;
  /** 只淡入，不位移 */
  fade?: boolean;
  /** 基础延迟（ms） */
  delay?: number;
  /** 错峰步进（ms），默认 40 */
  stagger?: number;
}

type RevealValue = number | RevealOptions | null | undefined;

const explicitIndex = new WeakMap<HTMLElement, number>();
const pending = new Set<HTMLElement>();
let observer: IntersectionObserver | null = null;

const canAnimate = () =>
  typeof window !== 'undefined'
  && typeof IntersectionObserver === 'function'
  && !(typeof window.matchMedia === 'function'
    && window.matchMedia('(prefers-reduced-motion: reduce)').matches);

const getObserver = () => {
  if (observer) return observer;
  observer = new IntersectionObserver((entries) => {
    const batch: HTMLElement[] = [];
    for (const entry of entries) {
      if (!entry.isIntersecting) continue;
      const el = entry.target as HTMLElement;
      if (!pending.has(el)) continue;
      pending.delete(el);
      observer?.unobserve(el);
      batch.push(el);
    }
    if (batch.length) revealBatch(batch);
  }, {
    root: null,
    rootMargin: '0px 0px -20px 0px',
    threshold: 0.05
  });
  return observer;
};

/** 同批元素按 DOM 顺序错峰；显式序号优先，其余依次分配 */
const revealBatch = (elements: HTMLElement[]) => {
  elements.sort((a, b) => (a.compareDocumentPosition(b) & Node.DOCUMENT_POSITION_FOLLOWING ? -1 : 1));
  let auto = 0;
  for (const el of elements) {
    const fixed = explicitIndex.get(el);
    el.style.setProperty('--rv-index', String(fixed ?? auto++));
    el.classList.remove(PENDING_CLASS);
    el.classList.add(IN_CLASS);
  }
};

export const reveal: Directive<HTMLElement, RevealValue> = {
  mounted(el, binding) {
    if (!canAnimate()) return;

    const value = binding.value;
    const options: RevealOptions = typeof value === 'object' && value !== null ? value : {};

    if (typeof value === 'number' && Number.isFinite(value)) {
      explicitIndex.set(el, value);
      el.style.setProperty('--rv-index', String(Math.min(Math.max(value, 0), 6)));
    }
    if (typeof options.y === 'number') el.style.setProperty('--rv-y', `${options.y}px`);
    if (typeof options.delay === 'number') el.style.setProperty('--rv-base-delay', `${options.delay}ms`);
    if (typeof options.stagger === 'number') el.style.setProperty('--rv-stagger', `${options.stagger}ms`);
    if (options.fade) el.classList.add(FADE_CLASS);

    // 同步加 pending（同 tick、早于首次绘制），避免先可见后隐藏的闪烁
    el.classList.add(PENDING_CLASS);
    pending.add(el);
    getObserver().observe(el);
  },
  updated(el, binding) {
    if (!canAnimate()) return;
    if (typeof binding.value === 'number' && Number.isFinite(binding.value)) {
      explicitIndex.set(el, binding.value);
      if (pending.has(el)) {
        el.style.setProperty('--rv-index', String(Math.min(Math.max(binding.value, 0), 6)));
      }
    }
  },
  unmounted(el) {
    if (!pending.has(el)) return;
    pending.delete(el);
    observer?.unobserve(el);
  }
};

export const revealGroup: Directive<HTMLElement, number | null | undefined> = {
  mounted(el, binding) {
    const stagger = typeof binding.value === 'number' && Number.isFinite(binding.value) ? binding.value : 24;
    el.style.setProperty('--rv-stagger', `${stagger}ms`);
  }
};

declare module 'vue' {
  interface GlobalDirectives {
    vReveal: typeof reveal;
    vRevealGroup: typeof revealGroup;
  }
}
