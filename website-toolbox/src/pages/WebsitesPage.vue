<template>
  <div class="page-scroll websites-page">
    <div class="gallery-page">
      <header class="gallery-page-head gallery-page-head-row">
        <div>
          <p class="gallery-eyebrow">常用网站</p>
          <h1>官网导航</h1>
          <p>常用硬件、系统、开发与游戏平台官网，一站直达。共 {{ totalSites }} 个站点。</p>
        </div>
        <div class="page-head-actions">
          <label class="site-search">
            <span class="icon site-search-icon" aria-hidden="true">&#xE721;</span>
            <input
              v-model="search"
              type="search"
              placeholder="搜索网站名称或域名"
              aria-label="搜索网站名称或域名"
              spellcheck="false" />
            <button
              v-if="search"
              type="button"
              class="site-search-clear icon"
              aria-label="清空搜索"
              @click="search = ''">&#xE711;</button>
          </label>
        </div>
      </header>

      <div class="websites-layout">
        <aside class="website-categories">
          <button type="button" class="website-category" :class="{ 'is-active': !categoryFilter }" @click="categoryFilter = ''">
            <span class="icon" aria-hidden="true">&#xE71D;</span>
            <span class="website-category-label">全部网站</span>
            <span class="website-category-count">{{ totalSites }}</span>
          </button>
          <button
            v-for="group in websiteCategories"
            :key="group.name"
            type="button"
            class="website-category"
            :class="{ 'is-active': categoryFilter === group.name }"
            @click="categoryFilter = group.name">
            <span class="icon" aria-hidden="true">{{ group.glyph }}</span>
            <span class="website-category-label">{{ group.name }}</span>
            <span class="website-category-count">{{ group.sites.length }}</span>
          </button>
        </aside>

        <div class="website-list">
          <section v-for="group in visibleGroups" :key="group.name" class="website-group">
            <h2 class="website-group-title">
              <span class="icon" aria-hidden="true">{{ group.glyph }}</span>
              {{ group.name }}
              <span class="website-group-count">{{ group.sites.length }}</span>
            </h2>
            <div class="website-rows">
              <div v-for="site in group.sites" :key="site.url" class="website-row" @click="openSite(site.url)">
                <SiteFavicon :url="site.url" :name="site.name" :size="32" />
                <div class="website-row-text">
                  <div class="website-row-title">{{ site.name }}</div>
                  <div class="website-row-desc">{{ site.description }}</div>
                </div>
                <div class="website-row-host">{{ hostOf(site.url) }}</div>
                <div class="website-row-actions" @click.stop>
                  <button type="button" class="row-icon-btn icon" title="复制链接" aria-label="复制链接" @click="copyText(site.url, '链接已复制')">
                    &#xE71B;
                  </button>
                  <button type="button" class="row-icon-btn icon" title="在新标签页打开" aria-label="在新标签页打开" @click="openSite(site.url)">
                    &#xE8A7;
                  </button>
                </div>
              </div>
            </div>
          </section>

          <div v-if="!visibleGroups.length" class="empty-state">
            <span class="empty-glyph icon" aria-hidden="true">&#xE774;</span>
            <p>没有找到匹配的网站</p>
            <p class="empty-sub">试试搜索“显卡”“系统”或域名的一部分。</p>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue';
import SiteFavicon from '../components/toolbox/SiteFavicon.vue';
import { hostOf, websiteCategories } from '../services/data';
import { copyText } from '../services/toast';

const categoryFilter = ref('');
const search = ref('');

const totalSites = computed(() => websiteCategories.reduce((sum, group) => sum + group.sites.length, 0));

const visibleGroups = computed(() => {
  const keyword = search.value.trim().toLowerCase();
  return websiteCategories
    .filter((group) => !categoryFilter.value || group.name === categoryFilter.value)
    .map((group) => ({
      ...group,
      sites: group.sites.filter((site) => {
        if (!keyword) return true;
        return `${site.name} ${site.description} ${site.url}`.toLowerCase().includes(keyword);
      })
    }))
    .filter((group) => group.sites.length > 0);
});

function openSite(url: string) {
  window.open(url, '_blank', 'noopener,noreferrer');
}
</script>
