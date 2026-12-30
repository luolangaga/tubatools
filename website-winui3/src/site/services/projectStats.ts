import { reactive } from 'vue';
import generated from '../generated/projectStats.json';

export interface ProjectStats {
  version: string;
  bundledTools: number;
  builtinTools: number;
  totalTools: number;
  dotnetVersion: string;
  platform: string;
  stars: number;
  githubDownloads: number;
  gitcodeDownloads: number;
  downloads: number;
}

/**
 * 项目版本与工具条目的构建期基准快照：
 * 由 scripts/update-readme-badges.ps1 依据 tools.json、BuiltinToolRegistry.cs、csproj
 * 以及最新 Release 自动生成并提交，GitHub Actions 定时/发版时自动刷新。
 * 运行时 ensureSiteStats() 拉取 /api/site/stats 后还会进一步实时更新此对象。
 */
export const projectStats = reactive<ProjectStats>({ ...generated });
