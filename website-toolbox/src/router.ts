import { createRouter, createWebHistory } from 'vue-router';
import type { RouteRecordRaw } from 'vue-router';

const routes: RouteRecordRaw[] = [
  { path: '/', name: 'home', component: () => import('./pages/DashboardPage.vue') },
  { path: '/tools', name: 'tools', component: () => import('./pages/ToolsPage.vue') },
  { path: '/category/:category', name: 'category', component: () => import('./pages/ToolsPage.vue') },
  { path: '/builtin', redirect: '/tools' },
  { path: '/websites', name: 'websites', component: () => import('./pages/WebsitesPage.vue') },
  { path: '/settings', name: 'settings', component: () => import('./pages/SettingsPage.vue') },
  { path: '/about', name: 'about', component: () => import('./pages/AboutPage.vue') },
  { path: '/:pathMatch(.*)*', redirect: '/' }
];

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes,
  scrollBehavior: () => ({ top: 0 })
});

router.afterEach((to) => {
  const names: Record<string, string> = {
    home: '图吧工具箱 CE · 网页版工具导航',
    tools: '全部工具 · 图吧工具箱 CE',
    category: '工具分类 · 图吧工具箱 CE',
    websites: '官网导航 · 图吧工具箱 CE',
    settings: '设置 · 图吧工具箱 CE',
    about: '关于 · 图吧工具箱 CE'
  };
  document.title = names[String(to.name)] ?? names.home;
});

export default router;
