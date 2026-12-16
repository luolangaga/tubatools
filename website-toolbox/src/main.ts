import { createApp } from 'vue';
import App from './App.vue';
import router from './router';
import './styles/theme.css';
import './styles/animations.css';
import './styles/app.css';
import { createI18n, i18nKey } from './components/i18n/index';

const i18n = createI18n(navigator.language || 'zh-CN', {});

const app = createApp(App);
app.use(router);
app.provide(i18nKey, i18n);
app.config.globalProperties.$t = i18n.t;
app.mount('#app');
