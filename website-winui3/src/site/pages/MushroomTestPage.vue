<template>
  <div class="mush-page">
    <!-- 点击后开始：挂载 iframe 前不创建 WebGL 上下文，不空耗 GPU -->
    <div
      v-if="!started"
      class="mush-gate"
      role="button"
      tabindex="0"
      :aria-label="t('mushroom.start')"
      @click="start"
      @keydown.enter.prevent="start"
      @keydown.space.prevent="start">
      <div class="mush-gate-card">
        <span class="mush-gate-icon" aria-hidden="true">{{ '\uE9F5' }}</span>
        <h1 class="mush-gate-title">{{ t('mushroom.title') }}</h1>
        <p class="mush-gate-sub">{{ t('mushroom.subtitle') }}</p>
        <span class="mush-gate-btn">{{ t('mushroom.start') }}</span>
        <span class="mush-gate-hint">{{ t('mushroom.hint-esc') }}</span>
      </div>
    </div>
    <template v-else>
      <iframe
        class="mush-frame"
        :src="shaderUrl"
        :title="t('mushroom.title')"
        allow="fullscreen"
        loading="eager"
        frameborder="0"></iframe>
      <button type="button" class="mush-exit-btn" @click="stop">
        <span class="mush-exit-icon" aria-hidden="true">{{ '\uE711' }}</span>
        <span>{{ t('mushroom.exit') }}</span>
        <kbd>Esc</kbd>
      </button>
    </template>
  </div>
</template>

<script setup>
import { ref, onMounted, onBeforeUnmount } from 'vue';
import { useSiteI18n } from '../i18n';

const { t } = useSiteI18n();

/* 与桌面版毒蘑菇测试完全相同的渲染页面（public/volume-shader/） */
const shaderUrl = `${import.meta.env.BASE_URL}volume-shader/index.html`;

const started = ref(false);
const start = () => { started.value = true; };
const stop = () => { started.value = false; };

function onKeydown(e) {
  if (e.key === 'Escape' && started.value) {
    // 若焦点在 iframe 内部，浏览器原生 Esc 优先；外层按键用于焦点在外层时退出
    stop();
  }
}

onMounted(() => window.addEventListener('keydown', onKeydown));
onBeforeUnmount(() => window.removeEventListener('keydown', onKeydown));
</script>

<style scoped>
.mush-page {
  position: relative;
  width: 100%;
  height: 100%;
  min-width: 0;
  min-height: 0;
  background: #000;
}

.mush-frame {
  display: block;
  width: 100%;
  height: 100%;
  border: 0;
  background: #000;
}

/* ---------- 点击开始遮罩（只盖内容区，保留顶栏导航） ---------- */
.mush-gate {
  position: absolute;
  inset: 0;
  z-index: 10;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
  background:
    radial-gradient(600px 320px at 50% 40%, rgba(76, 194, 255, 0.09), transparent 70%),
    #090c10;
  cursor: pointer;
  animation: mush-gate-in 0.2s ease-out;
}

@keyframes mush-gate-in {
  from { opacity: 0; }
  to { opacity: 1; }
}

.mush-gate-card {
  display: flex;
  flex-direction: column;
  align-items: center;
  max-width: 460px;
  padding: 40px 48px 30px;
  text-align: center;
  background: rgba(28, 32, 40, 0.72);
  -webkit-backdrop-filter: blur(24px) saturate(130%);
  backdrop-filter: blur(24px) saturate(130%);
  border: 1px solid rgba(255, 255, 255, 0.09);
  border-radius: 16px;
  box-shadow: 0 18px 40px rgba(0, 0, 0, 0.45);
  transition: border-color 0.16s ease, transform 0.16s ease;
}
.mush-gate:hover .mush-gate-card {
  border-color: rgba(76, 194, 255, 0.32);
}

.mush-gate-icon {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 60px;
  height: 60px;
  margin-bottom: 20px;
  border-radius: 14px;
  background: rgba(76, 194, 255, 0.12);
  border: 1px solid rgba(76, 194, 255, 0.18);
  font-family: 'WinUIOnWebIcons';
  font-size: 30px;
  color: #4cc2ff;
}

.mush-gate-title {
  margin: 0;
  font-size: 24px;
  font-weight: 600;
  letter-spacing: 0.5px;
  color: #ffffff;
}

.mush-gate-sub {
  margin: 12px 0 24px;
  font-size: 13.5px;
  line-height: 1.7;
  color: rgba(230, 236, 245, 0.68);
  max-width: 340px;
}

.mush-gate-btn {
  padding: 10px 36px;
  border-radius: 6px;
  background: #4cc2ff;
  color: #06131c;
  font-size: 14px;
  font-weight: 600;
  transition: background 0.15s ease;
}
.mush-gate:hover .mush-gate-btn,
.mush-gate:focus-visible .mush-gate-btn {
  background: #6fd0ff;
}
.mush-gate:active .mush-gate-btn { transform: scale(0.985); }

.mush-gate-hint {
  margin-top: 18px;
  font-size: 12px;
  color: rgba(230, 236, 245, 0.45);
}

.mush-gate:focus-visible {
  outline: none;
}
.mush-gate:focus-visible .mush-gate-card {
  outline: 2px solid #4cc2ff;
  outline-offset: 3px;
}

.mush-exit-btn {
  position: absolute;
  right: 20px;
  bottom: 20px;
  z-index: 20;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 8px 14px;
  border-radius: 8px;
  border: 1px solid rgba(255, 255, 255, 0.14);
  background: rgba(24, 28, 34, 0.68);
  -webkit-backdrop-filter: blur(16px);
  backdrop-filter: blur(16px);
  color: rgba(255, 255, 255, 0.88);
  font-size: 12.5px;
  font-family: inherit;
  cursor: pointer;
  opacity: 0.55;
  transition: opacity 0.15s ease, background 0.15s ease;
}
.mush-exit-btn:hover,
.mush-exit-btn:focus-visible {
  opacity: 1;
  background: rgba(36, 42, 52, 0.9);
}
.mush-exit-btn kbd {
  font-family: inherit;
  font-size: 11px;
  padding: 1px 5px;
  border-radius: 4px;
  background: rgba(255, 255, 255, 0.1);
  color: rgba(255, 255, 255, 0.7);
}
.mush-exit-icon { font-family: 'WinUIOnWebIcons'; font-size: 12px; }

@media (max-width: 520px) {
  .mush-gate-card { padding: 30px 24px 24px; }
  .mush-exit-btn { right: 12px; bottom: 12px; }
  .mush-exit-btn kbd { display: none; }
}

@media (prefers-reduced-motion: reduce) {
  .mush-gate { animation: none; }
  .mush-gate-card, .mush-gate-btn { transition: none; }
}
</style>
