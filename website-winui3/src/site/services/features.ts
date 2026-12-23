/**
 * 功能展示页数据。
 * 截图位于 public/screenshots/，元数据按 id 从 i18n 取（features.<id>.title / .desc / .tags）。
 */

export interface FeatureCategory {
  id: string;
  icon: string;
}

export const featureCategories: FeatureCategory[] = [
  { id: 'all', icon: '\uE8FD' },
  { id: 'hardware', icon: '\uE964' },
  { id: 'perf', icon: '\uE9D9' },
  { id: 'maintain', icon: '\uE90F' },
  { id: 'network', icon: '\uE968' },
  { id: 'ai', icon: '\uE99A' },
  { id: 'shell', icon: '\uE790' }
];

export interface FeatureEntry {
  id: string;
  cat: string;
  image: string;
  /** 960w 轻量缩略图（列表卡片使用，减少流量） */
  thumb: string;
  width: number;
  height: number;
  /** 相关文档路径（可选） */
  doc?: string;
}

export const features: FeatureEntry[] = [
  { id: 'home', cat: 'shell', thumb: '/screenshots/home-thumb.webp', image: '/screenshots/home.webp', width: 960, height: 568 },
  { id: 'hardware', cat: 'hardware', thumb: '/screenshots/hardware-thumb.webp', image: '/screenshots/hardware.webp', width: 960, height: 568, doc: '/guide/hardware' },
  { id: 'builtin-tools', cat: 'maintain', thumb: '/screenshots/builtin-tools-thumb.webp', image: '/screenshots/builtin-tools.webp', width: 960, height: 568, doc: '/guide/builtin' },
  { id: 'ai-playground', cat: 'ai', thumb: '/screenshots/ai-playground-thumb.webp', image: '/screenshots/ai-playground.webp', width: 960, height: 568 },
  { id: 'game-monitor', cat: 'perf', thumb: '/screenshots/game-monitor-thumb.webp', image: '/screenshots/game-monitor.webp', width: 960, height: 568 },
  { id: 'game-tunnel', cat: 'network', thumb: '/screenshots/game-tunnel-thumb.webp', image: '/screenshots/game-tunnel.webp', width: 960, height: 568 },
  { id: 'stress-test', cat: 'perf', thumb: '/screenshots/stress-test-thumb.webp', image: '/screenshots/stress-test.webp', width: 960, height: 568 },
  { id: 'gpu-stress-test', cat: 'perf', thumb: '/screenshots/gpu-stress-test-thumb.webp', image: '/screenshots/gpu-stress-test.webp', width: 960, height: 568 },
  { id: 'benchmark-cloud', cat: 'perf', thumb: '/screenshots/benchmark-cloud-thumb.webp', image: '/screenshots/benchmark-cloud.webp', width: 960, height: 568, doc: '/ranking' },
  { id: 'cpu-ranking', cat: 'hardware', thumb: '/screenshots/cpu-ranking-thumb.webp', image: '/screenshots/cpu-ranking.webp', width: 960, height: 568 },
  { id: 'quick-device-check', cat: 'hardware', thumb: '/screenshots/quick-device-check-thumb.webp', image: '/screenshots/quick-device-check.webp', width: 960, height: 568 },
  { id: 'traffic-monitor', cat: 'network', thumb: '/screenshots/traffic-monitor-thumb.webp', image: '/screenshots/traffic-monitor.webp', width: 960, height: 568 },
  { id: 'speed-test', cat: 'network', thumb: '/screenshots/speed-test-thumb.webp', image: '/screenshots/speed-test.webp', width: 960, height: 568 },
  { id: 'port-viewer', cat: 'network', thumb: '/screenshots/port-viewer-thumb.webp', image: '/screenshots/port-viewer.webp', width: 960, height: 568 },
  { id: 'junk-cleaner', cat: 'maintain', thumb: '/screenshots/junk-cleaner-thumb.webp', image: '/screenshots/junk-cleaner.webp', width: 960, height: 568 },
  { id: 'rogue-cleaner', cat: 'maintain', thumb: '/screenshots/rogue-cleaner-thumb.webp', image: '/screenshots/rogue-cleaner.webp', width: 960, height: 568 },
  { id: 'startup-manager', cat: 'maintain', thumb: '/screenshots/startup-manager-thumb.webp', image: '/screenshots/startup-manager.webp', width: 960, height: 568 },
  { id: 'format-converter', cat: 'maintain', thumb: '/screenshots/format-converter-thumb.webp', image: '/screenshots/format-converter.webp', width: 960, height: 568 },
  { id: 'windows-image', cat: 'maintain', thumb: '/screenshots/windows-image-thumb.webp', image: '/screenshots/windows-image.webp', width: 960, height: 568 },
  { id: 'time-sync', cat: 'maintain', thumb: '/screenshots/time-sync-thumb.webp', image: '/screenshots/time-sync.webp', width: 960, height: 568 },
  { id: 'favorites', cat: 'shell', thumb: '/screenshots/favorites-thumb.webp', image: '/screenshots/favorites.webp', width: 960, height: 568 },
  { id: 'community', cat: 'shell', thumb: '/screenshots/community-thumb.webp', image: '/screenshots/community.webp', width: 960, height: 568 },
  { id: 'steam-toolbox', cat: 'network', thumb: '/screenshots/steam-toolbox-thumb.webp', image: '/screenshots/steam-toolbox.webp', width: 960, height: 568 },
  { id: 'website-acceleration', cat: 'network', thumb: '/screenshots/website-acceleration-thumb.webp', image: '/screenshots/website-acceleration.webp', width: 960, height: 568 },
  { id: 'window-manager', cat: 'maintain', thumb: '/screenshots/window-manager-thumb.webp', image: '/screenshots/window-manager.webp', width: 960, height: 568 },
  { id: 'settings', cat: 'shell', thumb: '/screenshots/settings-thumb.webp', image: '/screenshots/settings.webp', width: 960, height: 568 }
];

/** 首页「进阶功能」精选（按顺序取 4 个） */
export const homeSpotlightIds = ['ai-playground', 'game-monitor', 'game-tunnel', 'format-converter'];

export const featureById = (id: string): FeatureEntry | undefined => features.find((item) => item.id === id);
