import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const projectRoot = path.resolve(here, '..');
const repoRoot = path.resolve(projectRoot, '..');
const desktopRoot = path.join(repoRoot, 'TubaWinUi3.WinUI3');

const toolsJson = JSON.parse(fs.readFileSync(path.join(desktopRoot, 'Metadata', 'tools.json'), 'utf8'));
const entries = toolsJson.tools ?? toolsJson;

const categoryOrder = [
  '处理器工具',
  '烤鸡工具',
  '内存工具',
  '外设工具',
  '显卡工具',
  '显示器工具',
  '硬盘工具',
  '综合检测',
  '其他工具',
  '系统工具',
  '硬件工具',
  '网络工具',
  '游戏工具',
  '实用工具'
];

const categoryNames = {
  处理器工具: '处理器',
  烤鸡工具: '烤鸡',
  内存工具: '内存',
  外设工具: '外设',
  显卡工具: '显卡',
  显示器工具: '显示器',
  硬盘工具: '硬盘',
  综合检测: '综合检测',
  其他工具: '其他',
  系统工具: '系统工具',
  硬件工具: '硬件工具',
  网络工具: '网络工具',
  游戏工具: '游戏工具',
  实用工具: '实用工具'
};

const categoryGlyphs = {
  处理器工具: '\uE950',
  显卡工具: '\uE7F4',
  内存工具: '\uE964',
  硬盘工具: '\uEDA2',
  显示器工具: '\uE7F4',
  外设工具: '\uE765',
  烤鸡工具: '\uECAD',
  综合检测: '\uE9D9',
  其他工具: '\uE8B7',
  系统工具: '\uE770',
  硬件工具: '\uE950',
  网络工具: '\uE968',
  游戏工具: '\uE7FC',
  实用工具: '\uE8B7'
};

const categoryDescriptions = {
  处理器工具: 'CPU 信息检测、跑分与稳定性验证',
  烤鸡工具: '显卡与整机压力测试，验证散热和稳定性',
  内存工具: '内存信息、时序读取与稳定性测试',
  外设工具: '键鼠测试、回报率检测与按键重映射',
  显卡工具: '显卡信息、驱动清理、超频与视频解码检测',
  显示器工具: '刷新率、运动模糊、坏点与 HDR 校准',
  硬盘工具: 'SMART 健康、速度跑分、分区与数据恢复',
  综合检测: '整机硬件信息、传感器监控与底层读取',
  其他工具: '系统维护、文件工具与常用小工具',
  系统工具: '内置的系统清理、启动项与右键菜单管理',
  硬件工具: '内置的硬件检测与烤机工具',
  网络工具: '网络测速、优化与局域网工具',
  游戏工具: '游戏监控、卡顿分析与联机助手',
  实用工具: '格式转换、镜像下载与实用小工具'
};

const nameOverrides = {
  'CPU-Z': 'CPU-Z',
  'CoreTemp': 'Core Temp',
  'C2CLatency': 'C2C Latency',
  'SuperPI': 'Super PI',
  'xiangqi': 'Fritz Chess',
  'GPU-Z': 'GPU-Z',
  'DXVAChecker': 'DXVA Checker',
  'GpuTest_Windows x64': 'GpuTest',
  'nvidiaInspector': 'NVIDIA Inspector',
  'nvidiaProfileInspector': 'NVIDIA Profile Inspector',
  'FurMark_win64': 'FurMark',
  'CrystalDiskInfo': 'CrystalDiskInfo',
  'CrystalDiskMark': 'CrystalDiskMark',
  'AS SSD': 'AS SSD Benchmark',
  'ATTO': 'ATTO Disk Benchmark',
  'HDTune': 'HD Tune',
  'MyDiskTest': 'MyDiskTest',
  'SUPERPII': 'Super PI',
  'URWTEST': 'URW Test',
  'SSDZ': 'SSD-Z',
  'TxBENCH': 'TxBENCH',
  'WinDirStat': 'WinDirStat',
  'WizTree': 'WizTree',
  '魔方数据恢复': '魔方数据恢复',
  'memtest': 'MemTest',
  'MemTest64': 'MemTest64',
  'memtestpro': 'MemTest Pro',
  'Thaiphoon': 'Thaiphoon Burner',
  'TestMem5': 'TestMem5',
  'tm5': 'TestMem5',
  '魔方内存盘': '魔方内存盘',
  'UFO': 'UFO Test',
  'Windows HDR Calibration': 'Windows HDR 校准',
  'AresonMouseTest': 'Areson Mouse Test',
  'Keyboard Test Utility': 'Keyboard Test Utility',
  'KeyTweak': 'KeyTweak',
  'MOUSERATE': 'MouseRate',
  'MouseTester': 'MouseTester',
  '鼠标单击变双击': '鼠标单击变双击测试',
  'HWiNFO': 'HWiNFO',
  'RWEverything': 'RWEverything',
  'LatencyMon': 'LatencyMon',
  'BatteryInfoView': 'BatteryInfoView',
  'BlueScreenView': 'BlueScreenView',
  'DesktopOK': 'DesktopOK',
  'DirectX Repair': 'DirectX 修复工具',
  'DirectX_Repair': 'DirectX 修复工具',
  'Everything': 'Everything',
  'GifCam': 'GifCam',
  'MSIAfterburner': 'MSI Afterburner',
  'MSIAfterburnerSetup': 'MSI Afterburner',
  'Process Explorer': 'Process Explorer',
  'procexp': 'Process Explorer',
  'UltraISO': 'UltraISO',
  'Ventoy': 'Ventoy',
  'WinDbg': 'WinDbg',
  'FPT64': 'Intel FPT',
  'FanControl': 'FanControl',
  'PowerToys': 'PowerToys',
  'USBDeview': 'USBDeview',
  'USBTreeView': 'USBTreeView',
  'RAMMap': 'RAMMap',
  'Autoruns': 'Autoruns',
  'Procmon': 'Process Monitor',
  'ProcessMonitor': 'Process Monitor',
  'BOOTICE': 'BOOTICE',
  'FreeMove': 'FreeMove',
  'RoboCopyEx': 'RoboCopyEx',
  '360驱动大师': '360 驱动大师',
  'Geek Uninstaller': 'Geek Uninstaller',
  'y-cruncher': 'y-cruncher',
  'HiBit Uninstaller': 'HiBit Uninstaller',
  'DiskGenius': 'DiskGenius',
  'FinalData': 'FinalData',
  'H2testw': 'H2testw',
  'LLFTOOL': 'HDD LLF Tool',
  'SpaceSniffer': 'SpaceSniffer',
  'Prime95': 'Prime95',
  'LinX': 'LinX',
  'ThrottleStop': 'ThrottleStop',
  'wPrime': 'wPrime',
  'DDU': 'Display Driver Uninstaller',
  'AIDA64': 'AIDA64',
  'HWMonitor': 'HWMonitor',
  'Rufus': 'Rufus',
  'SteamToolbox': 'Steam 工具箱'
};

const homepageOverrides = {
  'CPU-Z': 'https://www.cpuid.com/softwares/cpu-z.html',
  'GPU-Z': 'https://www.techpowerup.com/gpuz/',
  'CrystalDiskInfo': 'https://crystalmark.info/en/software/crystaldiskinfo/',
  'CrystalDiskMark': 'https://crystalmark.info/en/software/crystaldiskmark/',
  'AIDA64': 'https://www.aida64.com/',
  'HWiNFO': 'https://www.hwinfo.com/',
  'HWMonitor': 'https://www.cpuid.com/softwares/hwmonitor.html',
  'FurMark': 'https://geeks3d.com/furmark/',
  'Prime95': 'https://www.mersenne.org/download/',
  'wPrime': 'https://www.wprime.net/',
  'ThrottleStop': 'https://www.techpowerup.com/download/techpowerup-throttlestop/',
  'Core Temp': 'https://www.alcpu.com/CoreTemp/',
  'Display Driver Uninstaller': 'https://www.wagnardsoft.com/',
  'GpuTest': 'https://www.geeks3d.com/gputest/',
  'DXVA Checker': 'https://bluesky23.yukishigure.com/en/DXVAChecker.html',
  'NVIDIA Inspector': 'https://www.techpowerup.com/download/nvidia-inspector/',
  'NVIDIA Profile Inspector': 'https://github.com/Orbmu2k/nvidiaProfileInspector',
  'ATTO Disk Benchmark': 'https://www.atto.com/products/software/',
  'DiskGenius': 'https://www.diskgenius.cn/',
  'HD Tune': 'https://www.hdtune.com/',
  'H2testw': 'https://www.heise.de/download/product/h2testw-50598',
  'SpaceSniffer': 'https://www.uderzo.it/main_products/space_sniffer/',
  'WinDirStat': 'https://windirstat.net/',
  'WizTree': 'https://diskanalyzer.com/',
  'MemTest64': 'https://www.techpowerup.com/memtest64/',
  'UFO Test': 'https://testufo.com/',
  'ZenTimings': 'https://github.com/irusanov/ZenTimings',
  'BatteryInfoView': 'https://www.nirsoft.net/utils/battery_information_view.html',
  'BlueScreenView': 'https://www.nirsoft.net/utils/blue_screen_view.html',
  'DesktopOK': 'https://www.softwareok.com/?seite=Microsoft/DesktopOK',
  'Everything': 'https://www.voidtools.com/',
  'HiBit Uninstaller': 'https://www.hibitsoft.ir/Uninstaller.html',
  'GifCam': 'https://blog.bahraniapps.com/gifcam/',
  'MSI Afterburner': 'https://www.msi.com/Landing/afterburner/graphics-cards',
  'Process Explorer': 'https://learn.microsoft.com/sysinternals/downloads/process-explorer',
  'Rufus': 'https://rufus.ie/',
  'UltraISO': 'https://www.ezbsystems.com/ultraiso/',
  'Ventoy': 'https://www.ventoy.net/',
  'WinDbg': 'https://learn.microsoft.com/windows-hardware/drivers/debugger/',
  'FanControl': 'https://getfancontrol.com/',
  'PowerToys': 'https://github.com/microsoft/PowerToys',
  'USBDeview': 'https://www.nirsoft.net/utils/usb_devices_view.html',
  'RAMMap': 'https://learn.microsoft.com/sysinternals/downloads/rammap',
  'Autoruns': 'https://learn.microsoft.com/sysinternals/downloads/autoruns',
  'Process Monitor': 'https://learn.microsoft.com/sysinternals/downloads/procmon',
  'FreeMove': 'https://github.com/imDema/FreeMove',
  'Geek Uninstaller': 'https://geekuninstaller.com/',
  'y-cruncher': 'https://www.numberworld.org/y-cruncher/',
  'Windows HDR 校准': 'https://apps.microsoft.com/detail/9n7f2sm5d1lr',
  'RWEverything': 'http://rweverything.com/',
  'LatencyMon': 'https://www.resplendence.com/latencymon',
  'MouseTester': 'https://github.com/microe1/MouseTester',
  'HDD LLF Tool': 'https://hddguru.com/software/HDD-LLF-Low-Level-Format-Tool/',
  'FinalData': 'https://www.finaldata.com/',
  'DDU': 'https://www.wagnardsoft.com/'
};

const extraDescriptions = {
  'y-cruncher': '多线程计算 π 与压力测试工具，常用于 CPU 稳定性验证和性能对比。',
  'TestMem5': '第五代内存稳定性测试工具（TM5），支持多种测试配置和极限压力测试。',
  'Geek Uninstaller': '轻量级软件卸载工具，支持强制卸载与残留清理。',
  'FanControl': '开源风扇曲线控制工具，支持自定义风扇转速策略和多风扇联动控制。',
  'PowerToys': '微软官方系统增强工具集，包含窗口管理、颜色拾取、批量重命名等实用功能。'
};

function slugify(name, id) {
  const ascii = name
    .toLowerCase()
    .replace(/\+/g, '-plus')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '');
  if (ascii.length >= 2) return ascii.slice(0, 40);
  return 'tool-' + crypto.createHash('sha1').update(id).digest('hex').slice(0, 8);
}

function parseGcPath(url) {
  const m = /^gc:Tools\/([^/]+)\/(.+)$/.exec(url ?? '');
  if (!m) return null;
  return { category: m[1], dir: m[2] };
}

function cleanName(match) {
  if (nameOverrides[match]) return nameOverrides[match];
  return match.replace(/_/g, ' ').replace(/\s+/g, ' ').trim();
}

function normaliseKey(value) {
  return (value ?? '').toLowerCase().replace(/\s+/g, ' ').trim();
}

function isBuiltin(entry) {
  return typeof entry.builtin === 'string' && entry.builtin.length > 0;
}

// ---------- external tools ----------
const externalMap = new Map();
let order = 0;
for (const entry of entries) {
  if (isBuiltin(entry)) continue;
  order += 1;
  const gc = parseGcPath(entry.downloadUrl);
  const dir = entry.dir || gc?.dir || '';
  const category =
    entry.category ||
    gc?.category ||
    (entry.categories && entry.categories[0]) ||
    '';
  const key = normaliseKey(dir || gc?.dir || entry.match);
  const existing = externalMap.get(key);
  const item = {
    match: entry.match,
    dir,
    category,
    categories: entry.categories ?? [],
    description: entry.description ?? '',
    publisher: entry.publisher ?? '',
    tags: entry.tags ?? [],
    tutorialUrl: entry.tutorialUrl ?? '',
    downloadUrl: entry.downloadUrl ?? '',
    wingetId: entry.wingetId ?? '',
    launch: entry.launch ?? null,
    order: entry.order ?? order
  };
  if (!existing) {
    externalMap.set(key, item);
  } else {
    for (const field of ['description', 'publisher', 'tutorialUrl', 'downloadUrl', 'wingetId', 'dir', 'category']) {
      if (!existing[field] && item[field]) existing[field] = item[field];
    }
    existing.categories = [...new Set([...(existing.categories ?? []), ...(item.categories ?? [])])];
    existing.tags = [...new Set([...(existing.tags ?? []), ...(item.tags ?? [])])];
    if (!existing.launch && item.launch) existing.launch = item.launch;
    existing.order = Math.min(existing.order, item.order);
  }
}

const externalTools = [];
for (const item of externalMap.values()) {
  let category = item.category || '';
  if (!category && item.tags?.includes('显示器')) category = '显示器工具';
  if (!category) category = '其他工具';
  if (!categoryOrder.includes(category)) category = '其他工具';
  const name = cleanName(item.match);
  const id = 'tool:' + normaliseKey(item.dir || item.match).replace(/\s+/g, '-');
  externalTools.push({
    id,
    kind: 'external',
    name,
    description: item.description || extraDescriptions[name] || '外部工具，点击查看详情。',
    publisher: item.publisher || '第三方',
    version: '',
    tags: item.tags ?? [],
    category,
    categories: [...new Set([category, ...(item.categories ?? []).filter((c) => categoryOrder.includes(c))])],
    tutorialUrl: item.tutorialUrl || '',
    homepage: homepageOverrides[name] || '',
    icon: `/icons/tools/${slugify(name, id)}.png`,
    glyph: categoryGlyphs[category] || '\uE8B7',
    dir: item.dir,
    downloadUrl: item.downloadUrl,
    wingetId: item.wingetId,
    launch: item.launch,
    order: item.order
  });
}

// ---------- builtin tools ----------
const builtinMounts = new Map();
for (const entry of entries) {
  if (!isBuiltin(entry)) continue;
  const id = entry.builtin;
  const mount = builtinMounts.get(id) ?? { categories: [], match: entry.match };
  mount.match = mount.match || entry.match;
  mount.categories = [...new Set([...(mount.categories ?? []), ...(entry.categories ?? [])])];
  builtinMounts.set(id, mount);
}

const builtinDir = path.join(desktopRoot, 'Services', 'BuiltinTools');
const builtinFiles = fs.existsSync(builtinDir) ? fs.readdirSync(builtinDir).filter((f) => f.endsWith('.cs')) : [];
const builtinInfo = new Map();
for (const file of builtinFiles) {
  const text = fs.readFileSync(path.join(builtinDir, file), 'utf8');
  const id = text.match(/public\s+string\s+Id\s*=>\s*"([^"]+)"/)?.[1];
  if (!id) continue;
  const name =
    text.match(/public\s+string\s+Name\s*=>\s*LocalizationService\.L\([^,]+,\s*"([^"]*)"/)?.[1] ??
    text.match(/public\s+string\s+Name\s*=>\s*"([^"]*)"/)?.[1] ??
    '';
  const description =
    text.match(/public\s+string\s+Description\s*=>\s*LocalizationService\.L\([^,]+,\s*"([^"]*)"/)?.[1] ??
    text.match(/public\s+string\s+Description\s*=>\s*"([^"]*)"/)?.[1] ??
    '';
  const glyphRaw = text.match(/public\s+string\s+Glyph\s*=>\s*"([^"]*)"/)?.[1] ?? '\\uE8B7';
  const category = text.match(/public\s+string\s+Category\s*=>\s*"([^"]*)"/)?.[1] ?? '';
  const glyph = glyphRaw.replace(/\\u([0-9a-f]{4})/gi, (_, hex) => String.fromCharCode(parseInt(hex, 16)));
  builtinInfo.set(id, { id, name, description, glyph, category, file });
}

const builtinTools = [];
for (const [id, mount] of builtinMounts) {
  const info = builtinInfo.get(id);
  if (!info && !mount.match) continue;
  const primaryCategory = mount.categories[0] || info?.category || '实用工具';
  const name = info?.name || mount.match || id;
  builtinTools.push({
    id: 'builtin:' + id,
    kind: 'builtin',
    name,
    description: info?.description || '图吧工具箱桌面版内置工具。',
    publisher: '图吧工具箱',
    version: '',
    tags: [categoryNames[primaryCategory] || primaryCategory],
    category: primaryCategory,
    categories: mount.categories.length ? mount.categories : [primaryCategory],
    tutorialUrl: '',
    homepage: '',
    icon: '',
    glyph: info?.glyph || '\uE8B7',
    builtinId: id,
    dir: '',
    downloadUrl: '',
    wingetId: '',
    launch: null,
    order: 1000 + builtinTools.length
  });
}

// ---------- websites ----------
function unescapeGlyph(value) {
  return value.replace(/\\u([0-9a-f]{4})/gi, (_, hex) => String.fromCharCode(parseInt(hex, 16)));
}

const catalogText = fs.readFileSync(path.join(desktopRoot, 'Services', 'OfficialWebsiteCatalog.cs'), 'utf8');
const websites = [];
const categoryRegex = /new\("([^"]+)",\s*"(\\u[0-9a-fA-F]{4})",\s*\[/g;
let match;
while ((match = categoryRegex.exec(catalogText))) {
  const start = match.index + match[0].length;
  const endMatch = /\r?\n\s{8}\]\)/.exec(catalogText.slice(start));
  const end = endMatch ? start + endMatch.index : -1;
  const block = catalogText.slice(start, end === -1 ? catalogText.length : end);
  const sites = [];
  const siteRegex = /new\("([^"]+)",\s*"([^"]+)",\s*"([^"]*)"\)/g;
  let site;
  while ((site = siteRegex.exec(block))) {
    sites.push({ name: site[1], url: site[2], description: site[3] });
  }
  websites.push({ name: match[1], glyph: unescapeGlyph(match[2]), sites });
}

// ---------- categories ----------
// 网页版只发布有官网的外部工具；没有 homepage 的条目与桌面版内置工具都不进入数据。
const publishedExternalTools = externalTools.filter((tool) => Boolean(tool.homepage));
const allTools = [...publishedExternalTools];

const categories = ['处理器工具', '烤鸡工具', '内存工具', '外设工具', '显卡工具', '显示器工具', '硬盘工具', '综合检测', '其他工具']
  .map((id) => ({
    id,
    name: categoryNames[id],
    glyph: categoryGlyphs[id],
    description: categoryDescriptions[id],
    kind: 'external',
    count: publishedExternalTools.filter((t) => t.category === id || t.categories.includes(id)).length
  }))
  .filter((category) => category.count > 0);

const data = {
  generatedAt: new Date().toISOString(),
  stats: {
    external: publishedExternalTools.length,
    builtin: 0,
    total: publishedExternalTools.length,
    websites: websites.reduce((sum, c) => sum + c.sites.length, 0),
    categories: categories.length
  },
  categories,
  tools: allTools.sort((a, b) => {
    const ac = categoryOrder.indexOf(a.category);
    const bc = categoryOrder.indexOf(b.category);
    if (ac !== bc) return ac - bc;
    if (a.kind !== b.kind) return a.kind === 'external' ? -1 : 1;
    return a.order - b.order || a.name.localeCompare(b.name, 'zh-CN');
  }),
  websites
};

fs.mkdirSync(path.join(projectRoot, 'src', 'data'), { recursive: true });
fs.writeFileSync(path.join(projectRoot, 'src', 'data', 'toolbox.json'), JSON.stringify(data, null, 2) + '\n');

// icon extraction plan (absolute paths are resolved by the PowerShell helper)
const plan = publishedExternalTools
  .filter((tool) => tool.dir || tool.downloadUrl)
  .map((tool) => {
    const gc = parseGcPath(tool.downloadUrl);
    const dir = tool.dir || gc?.dir || '';
    const category = tool.category;
    const launchPaths = tool.launch ? Object.values(tool.launch) : [];
    return {
      slug: path.basename(tool.icon, '.png'),
      name: tool.name,
      dir,
      category,
      launchPaths
    };
  });

fs.mkdirSync(path.join(projectRoot, 'scripts'), { recursive: true });
fs.writeFileSync(path.join(projectRoot, 'scripts', 'icon-plan.json'), JSON.stringify(plan, null, 2) + '\n');

console.log(`external=${publishedExternalTools.length} builtin=0 websites=${data.stats.websites}`);
console.log(`categories=${categories.length}; icon plan=${plan.length}`);
