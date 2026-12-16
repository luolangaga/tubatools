<template>
  <div class="page-scroll gallery-home">
    <section class="gallery-hero">
      <div class="gallery-hero-media" aria-hidden="true"></div>

      <div class="gallery-hero-copy">
        <p class="gallery-eyebrow">
          <span class="gallery-eyebrow-mark" aria-hidden="true"></span>
          图吧工具箱 CE · 网页版
        </p>
        <h1 class="gallery-hero-title">PC 硬件工具图库</h1>
        <p class="gallery-hero-sub">
          只收录有官方网站的工具 · 点击卡片直接前往对应官网
        </p>

        <div class="gallery-hero-actions">
          <a class="gallery-hero-action is-primary" :href="DOWNLOAD_URL" target="_blank" rel="noopener noreferrer">
            <span class="icon" aria-hidden="true">&#xE896;</span>
            下载桌面版
          </a>
          <button
            type="button"
            class="gallery-hero-action is-qq"
            :class="{ 'is-copied': qqCopied }"
            :aria-label="`复制 QQ 交流群群号 ${QQ_GROUP}`"
            @click="onCopyQq">
            <img class="gallery-qq-icon" src="/assets/community/qq.svg" alt="" aria-hidden="true" />
            <span class="gallery-qq-text">
              <span class="gallery-qq-label">QQ 交流群</span>
              <span class="gallery-qq-number">{{ qqCopied ? '群号已复制' : QQ_GROUP }}</span>
            </span>
            <span class="gallery-qq-copy icon" aria-hidden="true">&#xE8C8;</span>
          </button>
          <a class="gallery-hero-action is-ghost" :href="GITHUB_URL" target="_blank" rel="noopener noreferrer">
            <span class="icon" aria-hidden="true">&#xE943;</span>
            GitHub 开源
          </a>
        </div>
      </div>

      <div class="gallery-feature-wrap">
        <div ref="featureStrip" class="gallery-feature-strip" aria-label="推荐工具">
          <a
            v-for="tool in featuredTools"
            :key="tool.id"
            class="gallery-hero-card"
            :href="tool.homepage"
            target="_blank"
            rel="noopener noreferrer"
            :aria-label="`${tool.name}，打开官方网站`">
            <span class="gallery-hero-card-icon">
              <ToolIcon :tool="tool" :size="40" />
            </span>
            <span class="gallery-hero-card-text">
              <span class="gallery-hero-card-title">{{ tool.name }}</span>
              <span class="gallery-hero-card-desc">{{ tool.publisher }} · {{ tool.category }}</span>
            </span>
            <span class="gallery-hero-card-arrow icon" aria-hidden="true">&#xE8A7;</span>
          </a>
        </div>
        <button
          type="button"
          class="gallery-feature-next icon"
          aria-label="查看更多推荐工具"
          @click="scrollFeatures">&#xE76C;</button>
      </div>
    </section>

    <div class="gallery-body">
      <div class="gallery-switch" role="tablist" aria-label="工具筛选">
        <button
          type="button"
          role="tab"
          :class="{ 'is-active': activeTab === 'all' }"
          :aria-selected="activeTab === 'all'"
          @click="activeTab = 'all'">
          <span class="icon" aria-hidden="true">&#xE8FD;</span>
          全部工具
          <span class="gallery-switch-count">{{ externalTools.length }}</span>
        </button>
        <button
          type="button"
          role="tab"
          :class="{ 'is-active': activeTab === 'favorites' }"
          :aria-selected="activeTab === 'favorites'"
          @click="activeTab = 'favorites'">
          <span class="icon" aria-hidden="true">&#xE734;</span>
          收藏
          <span class="gallery-switch-count">{{ favoriteCount }}</span>
        </button>
      </div>

      <section class="gallery-section">
        <div class="gallery-section-head">
          <div>
            <h2>{{ activeTab === 'all' ? '全部工具' : '我的收藏' }}</h2>
            <p v-if="activeTab === 'all'">共 {{ externalTools.length }} 款，点击卡片直接打开对应官方网站。</p>
            <p v-else>你收藏的工具会显示在这里，点击同样直接前往官网。</p>
          </div>
          <button type="button" class="gallery-text-link" @click="router.push('/tools')">
            按分类浏览
            <span aria-hidden="true">›</span>
          </button>
        </div>

        <div v-if="visibleTools.length" class="gallery-grid">
          <GalleryToolCard
            v-for="tool in visibleTools"
            :key="tool.id"
            :tool="tool"
            @favorite="onFavorite" />
        </div>

        <div v-else class="empty-state">
          <span class="empty-glyph icon" aria-hidden="true">&#xE734;</span>
          <p>还没有收藏任何工具</p>
          <p class="empty-sub">悬停工具卡片，点右上角的星标就能收藏到这里。</p>
          <WinButton @Click="activeTab = 'all'">去挑选工具</WinButton>
        </div>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, ref } from 'vue';
import { useRouter } from 'vue-router';
import WinButton from '../components/WinButton.vue';
import GalleryToolCard from '../components/toolbox/GalleryToolCard.vue';
import ToolIcon from '../components/toolbox/ToolIcon.vue';
import { DOWNLOAD_URL, GITHUB_URL, externalTools, getTool } from '../services/data';
import type { ToolLink } from '../services/data';
import { favoriteCount, favoriteIds, isFavorite, toggleFavorite } from '../services/favorites';
import { showToast } from '../services/toast';
import { QQ_GROUP, copyQqGroup } from '../services/community';

const router = useRouter();
const activeTab = ref<'all' | 'favorites'>('all');
const featureStrip = ref<HTMLElement | null>(null);
const qqCopied = ref(false);
let qqTimer: number | undefined;

async function onCopyQq() {
  const copied = await copyQqGroup();
  if (!copied) return;
  qqCopied.value = true;
  if (qqTimer) window.clearTimeout(qqTimer);
  qqTimer = window.setTimeout(() => {
    qqCopied.value = false;
  }, 2400);
}

onBeforeUnmount(() => {
  if (qqTimer) window.clearTimeout(qqTimer);
});

function scrollFeatures() {
  featureStrip.value?.scrollBy({ left: 488, behavior: 'smooth' });
}

const featuredIds = ['tool:cpuz', 'tool:gpuz', 'tool:aida64', 'tool:crystaldiskinfo', 'tool:hwinfo'];
const featuredTools = featuredIds
  .map((id) => getTool(id))
  .filter((tool): tool is ToolLink => Boolean(tool?.homepage));

const visibleTools = computed(() => {
  if (activeTab.value === 'favorites') {
    void favoriteIds.value.length;
    return externalTools.filter((tool) => isFavorite(tool.id));
  }
  return externalTools;
});

function onFavorite(id: string) {
  const added = toggleFavorite(id);
  showToast(added ? '已加入收藏' : '已取消收藏');
}
</script>
