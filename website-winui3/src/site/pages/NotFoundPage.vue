<script setup lang="ts">
import { useRouter } from 'vue-router';
import WinScrollViewer from '../../components/WinScrollViewer.vue';
import WinButton from '../../components/WinButton.vue';
import { useSiteI18n } from '../i18n';

const router = useRouter();
const { t } = useSiteI18n();
</script>

<template>
  <WinScrollViewer class="site-page-scroll notfound-scroll">
    <div class="notfound-wrap">
      <div class="notfound-code">404</div>
      <h1 class="notfound-title">{{ t('notfound.title') }}</h1>
      <p class="notfound-desc">{{ t('notfound.desc') }}</p>
      <div class="notfound-actions">
        <WinButton Style="AccentButtonStyle" @Click="router.push('/')">
          <span class="notfound-btn-icon site-icon" aria-hidden="true">&#xE80F;</span>
          {{ t('notfound.home') }}
        </WinButton>
        <WinButton Style="StandardButtonStyle" @Click="router.push('/download')">{{ t('nav.download') }}</WinButton>
        <WinButton Style="SubtleButtonStyle" @Click="router.push('/guide/getting-started')">{{ t('nav.docs') }}</WinButton>
      </div>
    </div>
  </WinScrollViewer>
</template>

<style scoped>
.notfound-wrap {
  max-width: 720px;
  margin: 0 auto;
  padding: 96px 24px 120px;
  text-align: center;
}

.notfound-code {
  font-size: 96px;
  font-weight: 700;
  line-height: 1;
  letter-spacing: -0.04em;
  background: linear-gradient(135deg, var(--accent-base), #60a5fa);
  -webkit-background-clip: text;
  background-clip: text;
  color: transparent;
  margin-bottom: 20px;
}

.notfound-title {
  font-size: 26px;
  font-weight: 600;
  margin: 0 0 10px;
  color: var(--text-primary);
}

.notfound-desc {
  font-size: 14px;
  line-height: 1.7;
  color: var(--text-secondary);
  margin: 0 auto 30px;
  max-width: 440px;
}

.notfound-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 10px;
}

.notfound-btn-icon {
  margin-right: 6px;
  font-size: 14px;
}
</style>
