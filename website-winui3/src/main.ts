import { createApp } from 'vue'
import App from './site/App.vue'
import router from './site/router'
import './styles/theme.css'
import './styles/animations.css'
import './styles/reveal.css'
import './site/styles/site.css'
import manifestTemplate from './manifest.json'
import appIconUrl from './assets/site/logo.png?url'
import appIcon180Url from './assets/site/logo.png?url'
import appIcon192Url from './assets/site/logo.png?url'
import appIcon512Url from './assets/site/logo.png?url'
import { i18nKey } from './components/i18n/index'
import { reactiveI18n } from './site/i18n'
import { reveal, revealGroup } from './site/directives/reveal'

document.documentElement.lang = reactiveI18n.locale

// PWA / Web App Manifest：通过 blob URL 注入并解析为绝对 URL
const manifestResources = manifestTemplate.resources ?? {}
const appTitleKey = manifestResources.title ?? 'app.title'
const appAuthorKey = manifestTemplate.author ?? 'app.author'
const appVersionKey = manifestTemplate.version ?? 'app.version'
const resolveManifestUrl = (value: string) => new URL(value, window.location.origin).href
const manifestIconUrls: Record<string, string> = {
  '@app-icon': appIconUrl,
  '@app-icon-180': appIcon180Url,
  '@app-icon-192': appIcon192Url,
  '@app-icon-512': appIcon512Url
}

const resolvedManifest = {
  ...manifestTemplate,
  name: reactiveI18n.t(manifestResources.name ?? appTitleKey),
  short_name: reactiveI18n.t(manifestResources.shortName ?? 'app.shortTitle'),
  author: reactiveI18n.t(appAuthorKey),
  version: reactiveI18n.t(appVersionKey),
  start_url: resolveManifestUrl(import.meta.env.BASE_URL || '/'),
  icons: manifestTemplate.icons.map((icon) => ({
    ...icon,
    src: resolveManifestUrl(manifestIconUrls[icon.src] ?? icon.src)
  }))
}

const manifestLink = document.createElement('link')
manifestLink.rel = 'manifest'
manifestLink.href = URL.createObjectURL(new Blob(
  [JSON.stringify(resolvedManifest)],
  { type: 'application/manifest+json' }
))
document.head.appendChild(manifestLink)

// 发版后旧标签页引用已失效的异步 chunk 时，自动刷新一次以加载新版本（防白屏）
window.addEventListener('vite:preloadError', (event) => {
  event.preventDefault()
  const key = 'tuba-preload-reload-at'
  const last = Number(sessionStorage.getItem(key) || 0)
  if (Date.now() - last > 60000) {
    sessionStorage.setItem(key, String(Date.now()))
    window.location.reload()
  }
})

const app = createApp(App)
app.directive('reveal', reveal)
app.directive('reveal-group', revealGroup)
app.use(router)
// 注入响应式 i18n：组件库所有 useI18n() 与站点页面统一支持无刷新中英切换
app.provide(i18nKey, reactiveI18n)
app.config.globalProperties.$t = reactiveI18n.t
app.mount('#app')
