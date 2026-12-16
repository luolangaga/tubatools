<template>
  <div class="page-scroll settings-page">
    <div class="page-inner narrow">
      <header class="page-head">
        <div class="page-head-main">
          <div class="page-title-row">
            <span class="page-title-icon icon" aria-hidden="true">&#xE713;</span>
            <h1>设置</h1>
          </div>
          <p class="page-subtitle">调整网页版的外观与浏览偏好。所有设置只保存在当前浏览器。</p>
        </div>
      </header>

      <section class="settings-group">
        <h2 class="settings-group-title">外观</h2>
        <WinSettingsCard Header="主题" Description="跟随系统，或固定为浅色 / 深色。" HeaderIcon="&#xE790;">
          <div class="segmented">
            <button
              v-for="option in themeOptions"
              :key="option.value"
              type="button"
              :class="{ 'is-active': themeSetting === option.value }"
              @click="themeSetting = option.value">
              {{ option.label }}
            </button>
          </div>
        </WinSettingsCard>
        <WinSettingsCard Header="默认工具视图" Description="打开分类页时使用卡片还是紧凑列表。" HeaderIcon="&#xE80A;">
          <div class="segmented">
            <button type="button" :class="{ 'is-active': defaultView === 'card' }" @click="setDefaultView('card')">卡片</button>
            <button type="button" :class="{ 'is-active': defaultView === 'compact' }" @click="setDefaultView('compact')">紧凑列表</button>
          </div>
        </WinSettingsCard>
      </section>

      <section class="settings-group">
        <h2 class="settings-group-title">收藏与数据</h2>
        <WinSettingsCard Header="收藏的工具" :Description="`当前收藏 ${favoriteCount} 个工具，收藏状态保存在浏览器本地。`" HeaderIcon="&#xE734;">
          <WinButton :IsEnabled="favoriteCount > 0" @Click="onClearFavorites">清空收藏</WinButton>
        </WinSettingsCard>
        <WinSettingsCard Header="重置网页设置" Description="恢复默认主题、视图与导航展开状态，不会影响收藏。" HeaderIcon="&#xE777;">
          <WinButton @Click="resetAll">恢复默认</WinButton>
        </WinSettingsCard>
      </section>

      <section class="settings-group">
        <h2 class="settings-group-title">链接</h2>
        <WinSettingsCard
          Header="官方网站"
          Description="图吧工具箱 CE 的下载、教程与更新日志。"
          HeaderIcon="&#xE774;"
          IsClickEnabled
          @Click="openExternal(OFFICIAL_SITE)">
          <span class="settings-link">tubawinui3.cn</span>
        </WinSettingsCard>
        <WinSettingsCard
          Header="GitHub 仓库"
          Description="源代码、Issue 与版本发布。"
          HeaderIcon="&#xE943;"
          IsClickEnabled
          @Click="openExternal(GITHUB_URL)">
          <span class="settings-link">luolangaga/TubaWinUi3</span>
        </WinSettingsCard>
        <WinSettingsCard Header="关于本项目" Description="版本信息、数据来源与致谢。" HeaderIcon="&#xE946;" IsClickEnabled @Click="router.push('/about')">
          <span class="settings-link">查看关于页</span>
        </WinSettingsCard>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue';
import { useRouter } from 'vue-router';
import WinSettingsCard from '../components/WinSettingsCard.vue';
import WinButton from '../components/WinButton.vue';
import { DOWNLOAD_URL, GITHUB_URL, OFFICIAL_SITE } from '../services/data';
import { themeSetting } from '../services/theme';
import { clearFavorites, favoriteCount } from '../services/favorites';
import { showToast } from '../services/toast';

const router = useRouter();
const themeOptions = [
  { label: '跟随系统', value: 'system' as const },
  { label: '浅色', value: 'light' as const },
  { label: '深色', value: 'dark' as const }
];

const defaultView = ref(localStorage.getItem('tuba-web-view') === 'compact' ? 'compact' : 'card');

function setDefaultView(view: 'card' | 'compact') {
  defaultView.value = view;
  localStorage.setItem('tuba-web-view', view);
  showToast(view === 'card' ? '默认视图已设为卡片' : '默认视图已设为紧凑列表');
}

function onClearFavorites() {
  clearFavorites();
  showToast('已清空收藏');
}

function resetAll() {
  localStorage.removeItem('tuba-web-theme');
  localStorage.removeItem('tuba-web-view');
  themeSetting.value = 'system';
  defaultView.value = 'card';
  showToast('已恢复默认设置');
}

function openExternal(url: string) {
  window.open(url, '_blank', 'noopener,noreferrer');
}
</script>
