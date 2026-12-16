<template>
  <div class="page-scroll about-page">
    <div class="page-inner narrow">
      <section class="about-hero">
        <img :src="appLogo" class="about-logo" alt="图吧工具箱 CE" />
        <div>
          <h1>图吧工具箱 CE</h1>
          <p class="about-version">网页版工具导航 · v1.0</p>
          <p class="about-desc">
            按处理器、显卡、硬盘、内存、外设等分类浏览
            {{ toolboxData.stats.external }} 款外部工具。这里只收录有官方网站的工具，点击卡片即可直达对应官网。
          </p>
        </div>
      </section>

      <div class="about-stats">
        <div class="about-stat">
          <strong>{{ toolboxData.stats.external }}</strong>
          <span>外部工具</span>
        </div>
        <div class="about-stat">
          <strong>{{ toolboxData.stats.external }}</strong>
          <span>官网直达</span>
        </div>
        <div class="about-stat">
          <strong>{{ toolboxData.stats.websites }}</strong>
          <span>官网导航</span>
        </div>
        <div class="about-stat">
          <strong>{{ toolboxData.stats.categories }}</strong>
          <span>工具分类</span>
        </div>
      </div>

      <section class="settings-group">
        <h2 class="settings-group-title">说明</h2>
        <div class="about-note">
          <p>网页版只提供工具目录与官网入口，不提供 exe 文件下载，也不能在浏览器中直接运行这些 Windows 程序。需要实际使用工具时，请下载图吧工具箱 CE 桌面版。</p>
          <p>所有第三方工具的名称、图标与商标归各自作者所有；工具数据来自图吧工具箱 CE 的 <code>Metadata/tools.json</code>，并只保留拥有官方网站的工具。</p>
        </div>
      </section>

      <section class="settings-group">
        <h2 class="settings-group-title">相关链接</h2>
        <div class="about-links">
          <WinButton Style="AccentButtonStyle" @Click="openExternal(DOWNLOAD_URL)">
            <span class="icon" aria-hidden="true">&#xE896;</span>
            下载桌面版
          </WinButton>
          <WinButton @Click="openExternal(OFFICIAL_SITE)">
            <span class="icon" aria-hidden="true">&#xE774;</span>
            官方网站
          </WinButton>
          <WinButton @Click="openExternal(GITHUB_URL)">
            <span class="icon" aria-hidden="true">&#xE943;</span>
            GitHub 仓库
          </WinButton>
          <WinButton @Click="copyQqGroup">
            <span class="icon" aria-hidden="true">&#xE902;</span>
            QQ 交流群 {{ QQ_GROUP }}
          </WinButton>
        </div>
      </section>

      <p class="about-footer">Made with WinUIonWeb · 图吧工具箱 CE 社区版</p>
    </div>
  </div>
</template>

<script setup lang="ts">
import WinButton from '../components/WinButton.vue';
import appLogo from '../assets/site/app-logo.png';
import { DOWNLOAD_URL, GITHUB_URL, OFFICIAL_SITE, toolboxData } from '../services/data';
import { QQ_GROUP, copyQqGroup } from '../services/community';

function openExternal(url: string) {
  window.open(url, '_blank', 'noopener,noreferrer');
}
</script>
