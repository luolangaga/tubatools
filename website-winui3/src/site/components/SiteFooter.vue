<template>
  <footer class="site-footer">
    <div class="site-footer-inner">
      <div class="site-footer-grid">
        <div class="site-footer-brand">
          <div class="site-footer-brand-head">
            <img class="site-footer-logo" :src="logoUrl" alt="Logo" width="28" height="28" />
            <span class="site-footer-brand-name">{{ t('app.name') }}</span>
          </div>
          <p class="site-footer-tagline">{{ t('footer.tagline') }}</p>
          <div class="site-footer-socials">
            <a :href="GITHUB_REPO_URL" target="_blank" rel="noopener noreferrer" :title="t('nav.github')" aria-label="GitHub">
              <span class="github-mark" aria-hidden="true"></span>
            </a>
            <a href="https://gitcode.com/luolangaga/tubatool" target="_blank" rel="noopener noreferrer" title="GitCode" aria-label="GitCode">
              <span class="site-icon" aria-hidden="true">&#xE943;</span>
            </a>
          </div>
        </div>

        <div class="site-footer-col">
          <div class="site-footer-col-title">{{ t('footer.col-product') }}</div>
          <RouterLink to="/download" class="site-footer-link">{{ t('nav.download') }}</RouterLink>
          <RouterLink to="/features" class="site-footer-link">{{ t('nav.features') }}</RouterLink>
          <RouterLink to="/why" class="site-footer-link">{{ t('nav.why') }}</RouterLink>
          <a href="https://toolbox.tubawinui3.cn" target="_blank" rel="noopener noreferrer" class="site-footer-link">{{ t('home.web-toolbox.title') }}</a>
        </div>

        <div class="site-footer-col">
          <div class="site-footer-col-title">{{ t('footer.col-docs') }}</div>
          <RouterLink to="/guide/getting-started" class="site-footer-link">{{ t('footer.getting-started') }}</RouterLink>
          <RouterLink to="/tools/cpu" class="site-footer-link">{{ t('footer.tools-doc') }}</RouterLink>
          <RouterLink to="/dev/index" class="site-footer-link">{{ t('footer.dev-doc') }}</RouterLink>
          <RouterLink to="/ranking" class="site-footer-link">{{ t('nav.ranking') }}</RouterLink>
        </div>

        <div class="site-footer-col">
          <div class="site-footer-col-title">{{ t('footer.col-community') }}</div>
          <RouterLink to="/sponsors" class="site-footer-link">{{ t('nav.sponsors') }}</RouterLink>
          <RouterLink to="/about" class="site-footer-link">{{ t('nav.about') }}</RouterLink>
          <a :href="GITHUB_REPO_URL + '/issues'" target="_blank" rel="noopener noreferrer" class="site-footer-link">{{ t('footer.feedback') }}</a>
          <a href="https://pan.quark.cn/s/6bda8431fd54" target="_blank" rel="noopener noreferrer" class="site-footer-link">{{ t('download.channel.pan') }}</a>
        </div>
      </div>

      <div class="site-footer-bottom">
        <span>{{ t('app.copyright') }}</span>
        <span class="site-footer-credit">
          {{ t('home.footer.credit1') }}
          <a href="https://devtoys.app" target="_blank" rel="noopener noreferrer">DevToys</a>
          · {{ t('home.footer.credit2') }}
          <a href="https://github.com/Furry-Xiyi/WinUIonWeb" target="_blank" rel="noopener noreferrer">{{ t('home.footer.credit-link') }}</a>
        </span>
      </div>
    </div>
  </footer>
</template>

<script setup>
import logoUrl from '../../assets/site/logo.svg';
import { useSiteI18n } from '../i18n';
const { t } = useSiteI18n();
import { GITHUB_REPO_URL } from '../services/releaseService';

</script>

<style scoped>
.site-footer {
  margin-top: 72px;
  padding: 44px 24px 26px;
  border-top: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.16));
  color: var(--text-secondary);
  font-size: 13px;
  background: var(--footer-bg, transparent);
}

.site-footer-inner {
  max-width: var(--site-container, 1120px);
  margin: 0 auto;
}

.site-footer-grid {
  display: grid;
  grid-template-columns: minmax(220px, 1.6fr) repeat(3, minmax(120px, 1fr));
  gap: 32px;
}

.site-footer-brand-head {
  display: flex;
  align-items: center;
  gap: 10px;
}

.site-footer-logo {
  width: 28px;
  height: 28px;
}

.site-footer-brand-name {
  font-size: 15px;
  font-weight: 600;
  color: var(--text-primary);
}

.site-footer-tagline {
  margin: 12px 0 16px;
  font-size: 12.5px;
  line-height: 1.7;
  max-width: 300px;
  color: var(--text-secondary);
}

.site-footer-socials {
  display: flex;
  gap: 8px;
}

.site-footer-socials a {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 32px;
  height: 32px;
  border-radius: 6px;
  border: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.18));
  color: var(--text-secondary);
  text-decoration: none;
  transition: background-color 0.15s ease, color 0.15s ease;
}

.site-footer-socials a:hover {
  background: var(--subtle-secondary, rgba(128, 128, 128, 0.08));
  color: var(--text-primary);
}

.site-footer-socials .site-icon {
  font-size: 15px;
}

.github-mark {
  width: 16px;
  height: 16px;
  background: currentColor;
  -webkit-mask: url('data:image/svg+xml;utf8,<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><path d="M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12"/></svg>') no-repeat center / contain;
  mask: url('data:image/svg+xml;utf8,<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><path d="M12 .297c-6.63 0-12 5.373-12 12 0 5.303 3.438 9.8 8.205 11.385.6.113.82-.258.82-.577 0-.285-.01-1.04-.015-2.04-3.338.724-4.042-1.61-4.042-1.61C4.422 18.07 3.633 17.7 3.633 17.7c-1.087-.744.084-.729.084-.729 1.205.084 1.838 1.236 1.838 1.236 1.07 1.835 2.809 1.305 3.495.998.108-.776.417-1.305.76-1.605-2.665-.3-5.466-1.332-5.466-5.93 0-1.31.465-2.38 1.235-3.22-.135-.303-.54-1.523.105-3.176 0 0 1.005-.322 3.3 1.23.96-.267 1.98-.399 3-.405 1.02.006 2.04.138 3 .405 2.28-1.552 3.285-1.23 3.285-1.23.645 1.653.24 2.873.12 3.176.765.84 1.23 1.91 1.23 3.22 0 4.61-2.805 5.625-5.475 5.92.42.36.81 1.096.81 2.22 0 1.606-.015 2.896-.015 3.286 0 .315.21.69.825.57C20.565 22.092 24 17.592 24 12.297c0-6.627-5.373-12-12-12"/></svg>') no-repeat center / contain;
}

.site-footer-col {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.site-footer-col-title {
  font-size: 12px;
  font-weight: 600;
  color: var(--text-primary);
  letter-spacing: 0.03em;
  margin-bottom: 4px;
}

.site-footer-link {
  font-size: 12.5px;
  color: var(--text-secondary);
  text-decoration: none;
  width: fit-content;
  transition: color 0.14s ease;
}

.site-footer-link:hover {
  color: var(--accent-text, var(--accent-base));
}

.site-footer-bottom {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 8px 24px;
  margin-top: 34px;
  padding-top: 18px;
  border-top: 1px solid var(--stroke-divider, rgba(128, 128, 128, 0.12));
  font-size: 12px;
}

.site-footer-credit a {
  color: inherit;
  text-decoration: none;
  margin: 0 3px;
}

.site-footer-credit a:hover {
  color: var(--accent-text, var(--accent-base));
  text-decoration: underline;
}

@media (max-width: 860px) {
  .site-footer {
    padding: 32px 20px 24px;
  }
  .site-footer-grid {
    grid-template-columns: repeat(2, 1fr);
    gap: 28px 20px;
  }
  .site-footer-brand {
    grid-column: 1 / -1;
  }
}
</style>
