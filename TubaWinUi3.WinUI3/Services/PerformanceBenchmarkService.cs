using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using TubaWinUi3.Models;

namespace TubaWinUi3.Services;

public static class PerformanceBenchmarkService
{
	private static CancellationTokenSource? _cts;
	private static volatile bool _running;
	private static readonly object SessionLock = new();
	internal static bool TryBeginSession()
	{
		lock (SessionLock) { if (_running) return false; _running = true; return true; }
	}
	internal static void EndSession() { lock (SessionLock) _running = false; }
	private const double CpuSingleBaseline = 728.0;
	private const double CpuMultiBaseline = 8351.0;

	private static readonly JsonSerializerOptions s_jsonOpts = new()
	{
		WriteIndented = false,
		Converters = { new LatencyMatrixJsonConverter() }
	};

	public static bool IsRunning => _running;

	public static void Cancel()
	{
		_cts?.Cancel();
	}

	public static async Task<PerformanceBenchmarkResult> RunAllAsync(IProgress<BenchmarkProgress>? progress, CancellationToken ct)
	{
		if (!TryBeginSession())
		{
			throw new InvalidOperationException("测试已在运行中");
		}
		var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		try
		{
			_cts = cts;
			var sw = Stopwatch.StartNew();
			var result = new PerformanceBenchmarkResult
			{
				TestTime = DateTime.Now,
				DurationMode = "Deep"
			};
			try
			{
				await PopulateHardwareInfoAsync(result);
				cts.Token.ThrowIfCancellationRequested();
				result.Cpu = await Task.Run(() => RunCpuBenchmark(60, progress, cts.Token), cts.Token);
				ct.ThrowIfCancellationRequested();
				result.Memory = await Task.Run(() => RunMemoryBenchmark(1, progress, cts.Token), cts.Token);
				ct.ThrowIfCancellationRequested();
				result.Disk = await Task.Run(() => RunDiskBenchmark(120, progress, cts.Token), cts.Token);
				ct.ThrowIfCancellationRequested();
				result.Gpu = await Task.Run(() => RunGpuBenchmarkFurMark(60, progress, cts.Token), cts.Token);
				ct.ThrowIfCancellationRequested();
				result.Browser = new BrowserBenchmarkResult();
				result.GamingScore = ComputeGamingScore(result);
				result.GamingGrade = ComputeGrade(result.GamingScore);
				result.OfficeScore = ComputeOfficeScore(result);
				result.OfficeGrade = ComputeGrade(result.OfficeScore);
				sw.Stop();
				result.TotalDuration = sw.Elapsed;
				SaveHistory(result);
			}
			catch (OperationCanceledException)
			{
				sw.Stop();
				result.TotalDuration = sw.Elapsed;
			}
			finally
			{
				EndSession();
				_cts = null;
			}
			return result;
		}
		finally
		{
			cts.Dispose();
		}
	}

	public static CpuBenchmarkResult RunCpuBenchmark(int durationSec, IProgress<BenchmarkProgress>? progress, CancellationToken ct)
	{
		var sw = Stopwatch.StartNew();
		var cpu = new CpuBenchmarkResult();
		progress?.Report(new BenchmarkProgress
		{
			Phase = "CPU",
			SubPhase = "CPU-Z 基准测试",
			Progress = 0.0
		});
		var (singleRaw, multiRaw) = RunCpuzBenchmark(progress, ct);
		cpu.SingleCoreScore = NormalizeCpuSingle(singleRaw);
		cpu.MultiCoreScore = NormalizeCpuMulti(multiRaw);
		cpu.SingleCoreIterations = singleRaw;
		cpu.MultiCoreIterations = multiRaw;
		BenchmarkResultValidation.Cpu(cpu);
		ct.ThrowIfCancellationRequested();
		cpu.LatencyMatrix = null;
		cpu.LatencyScore = 0; // No measurement: do not substitute a score.
		cpu.TotalScore = (int)((double)cpu.SingleCoreScore * 0.5 + (double)cpu.MultiCoreScore * 0.5);
		cpu.Grade = ComputeGrade(cpu.TotalScore);
		sw.Stop();
		cpu.Duration = sw.Elapsed;
		return cpu;
	}

	private static (int singleCore, int multiCore) RunCpuzBenchmark(IProgress<BenchmarkProgress>? progress, CancellationToken ct)
	{
		string cpuzExe = CpuzInfoService.FindCpuzExe()!;
		if (cpuzExe == null)
		{
			throw new InvalidOperationException("未找到 CPU-Z，无法运行 CPU 基准测试。请确保 Tools/处理器工具/CPUZ/ 目录下存在 cpuz_x64.exe。");
		}
		string cpuzDir = Path.GetDirectoryName(cpuzExe)!;
		string benchFile = Path.Combine(cpuzDir!, Environment.MachineName + ".txt");
		try
		{
			CleanCpuzBenchFiles(cpuzDir);
			using var process = Process.Start(new ProcessStartInfo
			{
				FileName = cpuzExe,
				Arguments = "-bench",
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = ProcessWindowStyle.Hidden,
				WorkingDirectory = cpuzDir
			});
			if (process == null)
			{
				throw new InvalidOperationException("CPU-Z 进程启动失败");
			}
			using var timeoutCts = new CancellationTokenSource(300000);
			try
			{
				while (!process.WaitForExit(2000))
				{
					ct.ThrowIfCancellationRequested();
					if (timeoutCts.Token.IsCancellationRequested)
					{
						try { process.Kill(entireProcessTree: true); } catch { }
						throw new TimeoutException("CPU-Z 基准测试超时");
					}
					progress?.Report(new BenchmarkProgress
					{
						Phase = "CPU",
						SubPhase = "CPU-Z 基准测试中...",
						Progress = 0.05
					});
				}
			}
			catch (OperationCanceledException)
			{
				try { process.Kill(entireProcessTree: true); } catch { }
				throw;
			}
			ct.ThrowIfCancellationRequested();
			if (process.ExitCode != 0) throw new InvalidOperationException("CPU-Z 异常退出，未采用本次结果。");
			int waitMs = 15000;
			int waited = 0;
			while (!File.Exists(benchFile) && waited < waitMs)
			{
				Task.Delay(500, ct).GetAwaiter().GetResult();
				waited += 500;
			}
			if (!File.Exists(benchFile))
			{
				throw new InvalidOperationException("CPU-Z 基准测试结果文件未生成: " + benchFile);
			}
			Thread.Sleep(500);
			string content;
			try
			{
				content = File.ReadAllText(benchFile);
			}
			catch (Exception ex2)
			{
				throw new InvalidOperationException("读取 CPU-Z 基准测试结果失败: " + ex2.Message);
			}
			return ParseCpuzBenchCsv(content);
		}
		finally
		{
			try
			{
				if (File.Exists(benchFile)) File.Delete(benchFile);
			}
			catch { }
			CpuzInfoService.KillCpuzProcesses();
		}
	}

	private static void CleanCpuzBenchFiles(string dir)
	{
		string path = Path.Combine(dir, Environment.MachineName + ".txt");
		if (File.Exists(path)) File.Delete(path);
	}

	internal static (int singleCore, int multiCore) ParseCpuzBenchCsv(string content)
	{
		// Accept only a complete pair of numeric measurements, never numbers from an error message.
		var match = Regex.Match(content.Trim(), """^"?([0-9]+(?:\.[0-9]+)?)"?\s*,\s*"?([0-9]+(?:\.[0-9]+)?)"?$""");
		if (!match.Success) throw new InvalidDataException("CPU-Z 未返回完整的单核、多核测试数据。");
		double single = double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
		double multi = double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
		BenchmarkResultValidation.RequirePositive(single, "CPU 单核测试");
		BenchmarkResultValidation.RequirePositive(multi, "CPU 多核测试");
		if (single > int.MaxValue || multi > int.MaxValue) throw new InvalidDataException("CPU-Z 返回的数据超出范围。");
		return ((int)Math.Round(single), (int)Math.Round(multi));
	}

	public static void ApplyLatencyResult(CpuBenchmarkResult cpu, InterCoreLatencyMatrix latency)
	{
		BenchmarkResultValidation.Latency(latency);
		cpu.LatencyMatrix = latency;
		cpu.LatencyScore = NormalizeLatency(latency.AverageNs);
		cpu.TotalScore = (int)((double)cpu.SingleCoreScore * 0.5 + (double)cpu.MultiCoreScore * 0.5);
		cpu.Grade = ComputeGrade(cpu.TotalScore);
	}

	public static GpuBenchmarkResult RunGpuBenchmarkFurMark(int durationSec, IProgress<BenchmarkProgress>? progress, CancellationToken ct, int gpuIndex = 0, string? gpuName = null)
	{
		var sw = Stopwatch.StartNew();
		var gpu = new GpuBenchmarkResult { GpuIndex = gpuIndex };
		if (string.IsNullOrWhiteSpace(gpuName))
		{
			var gpus = GetFurMarkGpus();
			gpuName = gpus.FirstOrDefault(adapter => adapter.Index == gpuIndex)?.Name;
		}
		gpu.GpuName = gpuName ?? "";
		string furMarkExe = FindFurMarkExe()!;
		if (furMarkExe == null) throw new InvalidOperationException("未找到 FurMark，请安装完整工具内核后重试。");
		var launch = FurMarkLaunchPath.Prepare(furMarkExe, Path.GetDirectoryName(furMarkExe));
		furMarkExe = launch.ExePath;
		string furMarkDir = launch.WorkingDirectory ?? Path.GetDirectoryName(furMarkExe)!;
		progress?.Report(new BenchmarkProgress
		{
			Phase = "GPU",
			SubPhase = "FurMark 基准测试",
			Detail = "路径: " + furMarkExe,
			Progress = 0.55
		});
		// FurMark queries and stress tests share the default log; isolate this run.
		// 后缀必须短：FurMark 2.11 的引擎按固定 MAX_PATH 栈缓冲区拼日志路径，超长会栈溢出崩溃
		// （0xC0000409，issue #287）。FurMarkLaunchPath.Prepare 同时保证目录本身放得下这个文件名。
		string logSuffix = FurMarkBenchmarkLog.NewLogSuffix();
		string logFileName = FurMarkBenchmarkLog.LogFileName(logSuffix);
		string logFile = Path.Combine(furMarkDir, logFileName);
		if (!FurMarkBenchmarkLog.FitsLegacyPath(furMarkDir, logFileName.Length))
			throw new InvalidOperationException($"FurMark 日志路径过长（{logFile.Length} 字符）：{logFile}。请将工具内核安装到更短的路径后重试。");
		// --no-score-box: FurMark 的分数框会让进程在跑完后继续无限渲染（--duration-ms /
		// --max-time 都停不掉），加上它后引擎写完 [ Demo Quick Stats ] 就正常退出。
		string arguments = BuildFurMarkBenchmarkArguments(durationSec, gpuIndex, logSuffix);
		using var process = Process.Start(new ProcessStartInfo(furMarkExe, arguments)
		{
			WorkingDirectory = furMarkDir,
			UseShellExecute = false,
			CreateNoWindow = true
		});
		if (process == null) throw new InvalidOperationException("FurMark 启动失败。");
		using var cancelProcess = ct.Register(() => { try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { } });
		progress?.Report(new BenchmarkProgress
		{
			Phase = "GPU",
			SubPhase = "FurMark",
			Detail = "等待FurMark运行...",
			Progress = 0.57
		});
		GpuBenchmarkResult? measured = null;
		// 等待自然退出（--no-score-box 正常几秒内就会退）；若引擎仍不退出，日志里出现完整成绩后再
		// 宽限 3 秒收尾，避免额外干等；超时硬上限仍兜住引擎崩溃/卡死的情况。
		bool forced = FurMarkBenchmarkProcess.WaitForExit(process, TimeSpan.FromSeconds(durationSec + 45), ct,
			elapsed => progress?.Report(new BenchmarkProgress
			{
				Phase = "GPU", SubPhase = "FurMark",
				Detail = $"FurMark 已运行 {elapsed.TotalSeconds:F0} 秒，等待成绩写入日志…",
				Progress = 0.58
			}),
			() => FurMarkBenchmarkLog.HasCompleteResult(logFile),
			TimeSpan.FromSeconds(3));
		ct.ThrowIfCancellationRequested();
		string? readError = null;
		for (int i = 0; measured is null && i < 20; i++)
		{
			ct.ThrowIfCancellationRequested();
			try
			{
				using var stream = File.Open(logFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
				using var reader = new StreamReader(stream);
				if (FurMarkBenchmarkLog.TryParse(reader.ReadToEnd(), out var parsed))
				{
					measured = parsed;
					break;
				}
				readError = "日志中未找到完整的分数和帧率";
			}
			catch (IOException) { readError = "日志文件暂时无法读取"; }
			catch (UnauthorizedAccessException) { readError = "没有权限读取 FurMark 日志"; }
			if (i < 19) Task.Delay(500, ct).GetAwaiter().GetResult();
		}
		if (measured is null)
		{
			// 退出码、日志是否存在、是否被超时杀掉分别给不同的可操作提示；不再直接透出
			// FileNotFoundException 这种对用户无意义的异常文本（issue #287）。
			string status = forced ? "已超时终止" : "进程已退出";
			string reason = File.Exists(logFile) ? readError ?? "日志中未找到完整的分数和帧率" : "FurMark 没有写出日志文件";
			string hint = DescribeFurMarkExit(process.ExitCode);
			throw new InvalidOperationException(
				$"FurMark 未取得有效成绩（{hint}，运行 {sw.Elapsed.TotalSeconds:F1} 秒，{status}）：{reason}。{FurMarkFailureAdvice(process.ExitCode)}日志：{logFile}");
		}
		gpu.FurMarkScore = measured.FurMarkScore;
		gpu.MinFps = measured.MinFps;
		gpu.AvgFps = measured.AvgFps;
		gpu.MaxFps = measured.MaxFps;
		progress?.Report(new BenchmarkProgress
		{
			Phase = "GPU", SubPhase = "FurMark",
			Detail = $"分数:{gpu.FurMarkScore} FPS:{gpu.AvgFps:F0}", Progress = 0.6
		});
		// Keep failed logs for diagnosis; successful runs need no persistent extra log.
		try { File.Delete(logFile); } catch (IOException) { } catch (UnauthorizedAccessException) { }
		ct.ThrowIfCancellationRequested();
		BenchmarkResultValidation.Gpu(gpu);
		gpu.RenderScore = NormalizeFurMarkScore(gpu.FurMarkScore);
		gpu.RenderFps = gpu.AvgFps;
		gpu.TotalScore = gpu.RenderScore;
		gpu.Grade = ComputeGrade(gpu.TotalScore);
		sw.Stop();
		gpu.Duration = sw.Elapsed;
		return gpu;
	}

	internal static string BuildFurMarkBenchmarkArguments(int durationSec, int gpuIndex, string logSuffix) =>
		"--demo furmark-vk --width 1920 --height 1080 --benchmark --duration-ms " + durationSec * 1000 +
		" --gpu-index " + gpuIndex + " --vsync 0 --hpgfx 1 --print-render-speed --no-score-box --logfile-suffix " + logSuffix;

	private static string DescribeFurMarkExit(int exitCode)
	{
		string hex = "0x" + unchecked((uint)exitCode).ToString("X8");
		return exitCode switch
		{
			unchecked((int)0xC0000409) => hex + "（栈溢出，通常是日志路径过长）",
			unchecked((int)0xC0000005) => hex + "（访问冲突，通常是日志路径过长）",
			_ => "退出码 " + hex
		};
	}

	private static string FurMarkFailureAdvice(int exitCode) => exitCode switch
	{
		unchecked((int)0xC0000409) or unchecked((int)0xC0000005) =>
			"可尝试把工具内核安装到更短路径（如 C:\\Tools）后重试。",
		_ => "可尝试手动打开 FurMark_GUI.exe 检查该显卡是否可用，或更新显卡驱动后重试。"
	};

	public static string? FindFurMarkExe()
	{
		try
		{
			string toolsRoot = ToolCatalog.ToolsRoot;
			if (!string.IsNullOrEmpty(toolsRoot))
			{
				string dir = Path.Combine(toolsRoot, "烤鸡工具", "FurMark_win64");
				if (Directory.Exists(dir))
				{
					string exe = Path.Combine(dir, "furmark.exe");
					if (File.Exists(exe)) return exe;
				}
			}
		}
		catch { }
		return null;
	}

	public static List<FurMarkGpuInfo> GetFurMarkGpus()
	{
		try
		{
			string? exe = FindFurMarkExe();
			if (exe == null) return [];
			string dir = Path.GetDirectoryName(exe)!;
			return MergeFurMarkGpuInfo(
				RunFurMarkCli(exe, dir, "--gpuinfo"),
				RunFurMarkCli(exe, dir, "--vkinfo --disable-logfile"));
		}
		catch { return []; }
	}

	// --gpuinfo and --vkinfo walk different adapter lists (the former also covers
	// non-Vulkan adapters), so their indices do not describe the same GPU. The
	// benchmark passes --gpu-index to the furmark-vk demo, i.e. the Vulkan index,
	// therefore Vulkan devices define the list and details are paired by deviceID.
	internal static List<FurMarkGpuInfo> MergeFurMarkGpuInfo(string gpuInfoOutput, string vulkanInfoOutput)
	{
		var blocks = ParseFurMarkGpuInfo(gpuInfoOutput);
		var vulkanDevices = ParseFurMarkVulkanDevices(vulkanInfoOutput);
		var result = new List<FurMarkGpuInfo>();
		if (vulkanDevices.Count == 0)
		{
			foreach (var (index, block) in blocks.OrderBy(pair => pair.Key))
			{
				result.Add(new FurMarkGpuInfo
				{
					Index = index,
					Name = "GPU " + index,
					DeviceId = block.DeviceId ?? "",
					Memory = block.Memory ?? "",
					Driver = block.Driver ?? ""
				});
			}
			return result;
		}
		foreach (var (index, device) in vulkanDevices.OrderBy(pair => pair.Key))
		{
			var block = MatchGpuBlock(blocks, index, device.DeviceId);
			result.Add(new FurMarkGpuInfo
			{
				Index = index,
				Name = string.IsNullOrWhiteSpace(device.Name) ? "GPU " + index : device.Name,
				DeviceId = string.IsNullOrWhiteSpace(block.DeviceId) ? NormalizeDeviceId(device.DeviceId) : block.DeviceId,
				Memory = block.Memory ?? "",
				Driver = block.Driver ?? ""
			});
		}
		return result;
	}

	private static FurMarkGpuBlock MatchGpuBlock(Dictionary<int, FurMarkGpuBlock> blocks, int vulkanIndex, string vulkanDeviceId)
	{
		string normalized = NormalizeDeviceId(vulkanDeviceId);
		if (normalized.Length > 0)
		{
			foreach (var block in blocks.Values)
			{
				if (string.Equals(NormalizeDeviceId(block.DeviceId), normalized, StringComparison.OrdinalIgnoreCase))
					return block;
			}
			// Known IDs that do not match mean the lists are ordered differently;
			// borrowing another adapter's details would be wrong, so show none.
			return default;
		}
		return blocks.TryGetValue(vulkanIndex, out var indexed) ? indexed : default;
	}

	private static string NormalizeDeviceId(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw)) return "";
		string value = raw.Trim();
		int space = value.IndexOf(' ');
		return space > 0 ? value[..space] : value;
	}

	internal static Dictionary<int, FurMarkGpuBlock> ParseFurMarkGpuInfo(string output)
	{
		var blocks = new Dictionary<int, FurMarkGpuBlock>();
		int current = -1;
		foreach (var rawLine in output.Split('\n'))
		{
			string line = rawLine.Trim();
			var gpuMatch = Regex.Match(line, @"^GPU\s+(\d+)\s*:$");
			if (gpuMatch.Success)
			{
				current = int.Parse(gpuMatch.Groups[1].Value);
				blocks[current] = default;
				continue;
			}
			if (current < 0) continue;
			var kv = Regex.Match(line, @"^-?\s*([A-Za-z ]+?)\s*:\s*(.+)$");
			if (!kv.Success) continue;
			string key = kv.Groups[1].Value.Trim();
			string value = kv.Groups[2].Value.Trim();
			var block = blocks[current];
			if (key.Equals("deviceID", StringComparison.OrdinalIgnoreCase)) block = block with { DeviceId = value };
			else if (key.Equals("memory", StringComparison.OrdinalIgnoreCase)) block = block with { Memory = value };
			else if (key.Equals("driver", StringComparison.OrdinalIgnoreCase)) block = block with { Driver = value };
			blocks[current] = block;
		}
		return blocks;
	}

	internal static IReadOnlyList<FurMarkGpuInfo> GetFurMarkVulkanDevices()
	{
		var exe = FindFurMarkExe();
		return exe is null ? [] : ReadFurMarkVulkanNames(exe, Path.GetDirectoryName(exe)!)
			.OrderBy(device => device.Key)
			.Select(device => new FurMarkGpuInfo { Index = device.Key, Name = device.Value })
			.ToArray();
	}

	private static Dictionary<int, string> ReadFurMarkVulkanNames(string exe, string dir)
	{
		return ParseFurMarkVulkanNames(RunFurMarkCli(exe, dir, "--vkinfo --disable-logfile"));
	}

	internal static Dictionary<int, string> ParseFurMarkVulkanNames(string output) =>
		ParseFurMarkVulkanDevices(output)
			.Where(pair => !string.IsNullOrWhiteSpace(pair.Value.Name))
			.ToDictionary(pair => pair.Key, pair => pair.Value.Name);

	internal static Dictionary<int, FurMarkVulkanDevice> ParseFurMarkVulkanDevices(string output)
	{
		var devices = new Dictionary<int, FurMarkVulkanDevice>();
		int current = -1;
		foreach (var rawLine in output.Split('\n'))
		{
			var line = rawLine.Trim();
			var device = Regex.Match(line, @"^-?\s*\[device\s+(\d+)\]\s*$", RegexOptions.IgnoreCase);
			if (device.Success)
			{
				current = int.TryParse(device.Groups[1].Value, out var parsed) ? parsed : -1;
				if (current >= 0) devices[current] = default;
				continue;
			}
			if (current < 0) continue;
			var kv = Regex.Match(line, @"^-?\s*([A-Za-z ]+?)\s*:\s*(.+)$");
			if (!kv.Success) continue;
			string key = kv.Groups[1].Value.Trim();
			string value = kv.Groups[2].Value.Trim();
			var entry = devices[current];
			if (key.Equals("name", StringComparison.OrdinalIgnoreCase)) entry = entry with { Name = value };
			else if (key.Equals("deviceID", StringComparison.OrdinalIgnoreCase)) entry = entry with { DeviceId = value };
			devices[current] = entry;
		}
		return devices;
	}

	private static string RunFurMarkCli(string exe, string dir, string arguments)
	{
		try
		{
			var launch = FurMarkLaunchPath.Prepare(exe, dir);
			exe = launch.ExePath;
			dir = launch.WorkingDirectory!;
			using var process = Process.Start(new ProcessStartInfo(exe, arguments)
			{
				WorkingDirectory = dir,
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			});
			if (process == null) return "";
			var readTask = process.StandardOutput.ReadToEndAsync();
			_ = process.StandardError.ReadToEndAsync();
			if (!process.WaitForExit(20000))
			{
				try { process.Kill(entireProcessTree: true); } catch { }
			}
			return readTask.Wait(20000) ? readTask.Result : "";
		}
		catch { return ""; }
	}

	public static MemoryBenchmarkResult RunMemoryBenchmark(int durationSec, IProgress<BenchmarkProgress>? progress, CancellationToken ct)
	{
		var sw = Stopwatch.StartNew();
		var mem = new MemoryBenchmarkResult();
		mem.TotalCapacityGB = HardwareInfoService.GetInstalledMemoryBytes() / (1024f * 1024 * 1024);
		mem.CapacityScore = NormalizeMemCapacity(mem.TotalCapacityGB);
		mem.TotalScore = mem.CapacityScore;
		mem.Grade = ComputeGrade(mem.TotalScore);
		sw.Stop();
		mem.Duration = sw.Elapsed;
		return mem;
	}

	public static DiskBenchmarkResult RunDiskBenchmark(int durationSec, IProgress<BenchmarkProgress>? progress, CancellationToken ct)
	{
		var sw = Stopwatch.StartNew();
		var disk = new DiskBenchmarkResult();
		string diskSpdExe = FindDiskSpdExe()!;
		if (diskSpdExe == null) throw new InvalidOperationException("未找到 DiskSpd，请安装完整工具内核后重试。");
		// Each run owns its file: overlapping processes must not truncate or delete another run's data.
		string tempDir = Path.Combine(Path.GetTempPath(), "TubaWinUi3_Benchmark", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(tempDir);
		try
		{
			string filePath = Path.Combine(tempDir, "bench_temp.dat");
			int halfDuration = Math.Max(durationSec / 2, 3);
			string fileSize = "1G";
			progress?.Report(new BenchmarkProgress { Phase = "硬盘", SubPhase = "顺序读取", Progress = 0.6 });
			disk.SeqReadMBs = RunDiskSpd(diskSpdExe, filePath, fileSize, "1M", 1, 8, 0, halfDuration, ct);
			BenchmarkResultValidation.RequirePositive(disk.SeqReadMBs, "硬盘顺序读取");
			disk.SeqReadScore = NormalizeDiskSeq(disk.SeqReadMBs);
			ct.ThrowIfCancellationRequested();
			progress?.Report(new BenchmarkProgress { Phase = "硬盘", SubPhase = "顺序写入", Progress = 0.65 });
			disk.SeqWriteMBs = RunDiskSpd(diskSpdExe, filePath, fileSize, "1M", 1, 8, 100, halfDuration, ct);
			BenchmarkResultValidation.RequirePositive(disk.SeqWriteMBs, "硬盘顺序写入");
			disk.SeqWriteScore = NormalizeDiskSeq(disk.SeqWriteMBs);
			ct.ThrowIfCancellationRequested();
			progress?.Report(new BenchmarkProgress { Phase = "硬盘", SubPhase = "4K随机读取", Progress = 0.7 });
			disk.Random4KReadIops = RunDiskSpdIops(diskSpdExe, filePath, fileSize, "4K", 1, 32, 0, halfDuration, ct);
			BenchmarkResultValidation.RequirePositive(disk.Random4KReadIops, "硬盘随机读取");
			disk.Random4KReadScore = NormalizeDisk4K(disk.Random4KReadIops);
			ct.ThrowIfCancellationRequested();
			progress?.Report(new BenchmarkProgress { Phase = "硬盘", SubPhase = "4K随机写入", Progress = 0.75 });
			disk.Random4KWriteIops = RunDiskSpdIops(diskSpdExe, filePath, fileSize, "4K", 1, 32, 100, halfDuration, ct);
			BenchmarkResultValidation.RequirePositive(disk.Random4KWriteIops, "硬盘随机写入");
			disk.Random4KWriteScore = NormalizeDisk4K(disk.Random4KWriteIops);
			progress?.Report(new BenchmarkProgress { Phase = "硬盘", SubPhase = "温度", Progress = 0.78 });
			disk.Temperature = HardwareInfoService.ReadDisksWithTemperatures()
				.Select(device => device.Temperature ?? -1f).DefaultIfEmpty(-1f).Max();
			disk.TempScore = disk.Temperature > 0f ? NormalizeDiskTemp(disk.Temperature) : 500;
		}
		finally
		{
			try
			{
				File.Delete(Path.Combine(tempDir, "bench_temp.dat"));
				Directory.Delete(tempDir);
			}
			catch { }
		}
		ct.ThrowIfCancellationRequested();
		BenchmarkResultValidation.Disk(disk);
		disk.TotalScore = (int)((double)disk.SeqReadScore * 0.25 + (double)disk.SeqWriteScore * 0.2 + (double)disk.Random4KReadScore * 0.25 + (double)disk.Random4KWriteScore * 0.2 + (double)disk.TempScore * 0.1);
		disk.Grade = ComputeGrade(disk.TotalScore);
		sw.Stop();
		disk.Duration = sw.Elapsed;
		return disk;
	}

	public static string? FindDiskSpdExe()
	{
		try
		{
			string archSuffix = RuntimeInformation.ProcessArchitecture switch
			{
				Architecture.Arm64 => "A64",
				Architecture.X86 => "32",
				_ => "64",
			};
			string toolsRoot = ToolCatalog.ToolsRoot;
			if (!string.IsNullOrEmpty(toolsRoot))
			{
				string dir = Path.Combine(toolsRoot, "硬盘工具", "CrystalDiskMark", "CdmResource", "DiskSpd");
				if (Directory.Exists(dir))
				{
					string exe = Path.Combine(dir, "DiskSpd" + archSuffix + ".exe");
					if (File.Exists(exe)) return exe;
					exe = Path.Combine(dir, "DiskSpd" + archSuffix + "L.exe");
					if (File.Exists(exe)) return exe;
					exe = Path.Combine(dir, "DiskSpd64.exe");
					if (File.Exists(exe)) return exe;
				}
			}
			string baseDir = Path.Combine(AppContext.BaseDirectory, "Tools", "硬盘工具", "CrystalDiskMark", "CdmResource", "DiskSpd");
			if (Directory.Exists(baseDir))
			{
				string exe = Path.Combine(baseDir, "DiskSpd" + archSuffix + ".exe");
				if (File.Exists(exe)) return exe;
				exe = Path.Combine(baseDir, "DiskSpd64.exe");
				if (File.Exists(exe)) return exe;
			}
		}
		catch { }
		return null;
	}

	private static double RunDiskSpd(string diskSpdPath, string filePath, string fileSize, string blockSize, int threads, int outstanding, int writePct, int durationSec, CancellationToken ct)
	{
		try
		{
			string arguments = "-c" + fileSize + " -b" + blockSize + " -t" + threads + " -o" + outstanding + " -W5 -d" + durationSec + " -w" + writePct + " -Sh \"" + filePath + "\"";
			using var process = Process.Start(new ProcessStartInfo(diskSpdPath, arguments)
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
				CreateNoWindow = true
			});
			if (process == null) throw new InvalidOperationException("DiskSpd 启动失败。");
			string output = ReadDiskSpdOutput(process, durationSec, ct);
			return ParseDiskSpdMeasurement(output, writePct != 0, iops: false);
		}
		catch (OperationCanceledException) { throw; }
		catch (Exception ex) { throw new InvalidOperationException("DiskSpd 测试失败：" + ex.Message, ex); }
	}

	private static double RunDiskSpdIops(string diskSpdPath, string filePath, string fileSize, string blockSize, int threads, int outstanding, int writePct, int durationSec, CancellationToken ct)
	{
		try
		{
			string arguments = "-c" + fileSize + " -b" + blockSize + " -t" + threads + " -o" + outstanding + " -r -W5 -d" + durationSec + " -w" + writePct + " -Sh \"" + filePath + "\"";
			using var process = Process.Start(new ProcessStartInfo(diskSpdPath, arguments)
			{
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
				CreateNoWindow = true
			});
			if (process == null) throw new InvalidOperationException("DiskSpd 启动失败。");
			string output = ReadDiskSpdOutput(process, durationSec, ct);
			return ParseDiskSpdMeasurement(output, writePct != 0, iops: true);
		}
		catch (OperationCanceledException) { throw; }
		catch (Exception ex) { throw new InvalidOperationException("DiskSpd 测试失败：" + ex.Message, ex); }
	}

	private static double ParseDiskSpdMeasurement(string output, bool write, bool iops)
	{
		try { return DiskSpdResultParser.Measurement(output, write, iops); }
		catch (InvalidDataException ex)
		{
			LogService.Error(LogService.App, $"DiskSpd 无效测量（write={write}, iops={iops}）\n{output}", ex);
			throw;
		}
	}

	private static string ReadDiskSpdOutput(Process process, int durationSec, CancellationToken ct)
	{
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
		timeout.CancelAfter(TimeSpan.FromSeconds(durationSec + 90));
		using var cancelProcess = timeout.Token.Register(() => { try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { } });
		try
		{
			var outputTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
			var errorTask = process.StandardError.ReadToEndAsync(timeout.Token);
			process.WaitForExitAsync(timeout.Token).GetAwaiter().GetResult();
			string output = outputTask.GetAwaiter().GetResult();
			string error = errorTask.GetAwaiter().GetResult();
			ct.ThrowIfCancellationRequested();
			try { DiskSpdResultParser.ValidateCompletion(output, error, process.ExitCode, durationSec); }
			catch (InvalidDataException ex)
			{
				LogService.Error(LogService.App, $"DiskSpd 执行失败（exit={process.ExitCode}）\n{error}\n{output}", ex);
				throw;
			}
			return output;
		}
		catch (OperationCanceledException) when (!ct.IsCancellationRequested)
		{
			throw new TimeoutException("DiskSpd 测试超时，本次结果无效。");
		}
	}

	public static string? FindCoreToCoreLatencyExe()
	{
		try
		{
			string[] folders = { ToolCatalog.ToolsRoot, Path.Combine(AppContext.BaseDirectory, "Tools") };
			foreach (string root in folders)
			{
				if (string.IsNullOrEmpty(root)) continue;
				string dir = Path.Combine(root, "处理器工具", "C2CLatency");
				string exe = Path.Combine(dir, "C2CLatency.exe");
				if (File.Exists(exe)) return exe;
				string exeOld = Path.Combine(dir, "core-to-core-latency.exe");
				if (File.Exists(exeOld)) return exeOld;
			}
		}
		catch { }
		return null;
	}

	/// <summary>
	/// Converts the "X to Y: Z ns" lines printed by C2CLatency.exe (on stderr) into
	/// the same CSV matrix format emitted by core-to-core-latency.exe --csv,
	/// so that <see cref="ParseCoreToCoreCsv"/> can consume it unchanged.
	/// </summary>
	public static string ConvertC2CLatencyTextToCsv(string text, int maxCores)
	{
		int coreCount = Math.Max(2, Math.Min(maxCores, Environment.ProcessorCount));
		var rows = new string[coreCount];
		for (int i = 0; i < coreCount; i++)
			rows[i] = string.Join(',', Enumerable.Repeat("", coreCount));
		foreach (string raw in text.Split('\n'))
		{
			var m = Regex.Match(raw.Trim(), @"^(\d+)\s+to\s+(\d+):\s+([\d.]+)\s+ns$");
			if (!m.Success) continue;
			if (!int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int a)) continue;
			if (!int.TryParse(m.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int b)) continue;
			if (a < 0 || a >= coreCount || b < 0 || b >= coreCount) continue;
			if (!double.TryParse(m.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v)) continue;
			var cols = rows[a].Split(',');
			cols[b] = v.ToString("0.######", CultureInfo.InvariantCulture);
			rows[a] = string.Join(',', cols);
		}
		return string.Join('\n', rows);
	}

	public static InterCoreLatencyMatrix ParseCoreToCoreCsv(string csv, int maxCores)
	{
		int coreCount = Math.Min(maxCores, Environment.ProcessorCount);
		if (coreCount < 2) coreCount = 2;
		var latencies = new double[coreCount, coreCount];
		var values = new List<double>();
		for (int i = 0; i < coreCount; i++)
			for (int j = 0; j < coreCount; j++)
				latencies[i, j] = -1.0;
		string[] lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
		int lineCount = Math.Min(lines.Length, maxCores);
		if (lineCount > coreCount) coreCount = lineCount;
		for (int k = 0; k < Math.Min(lines.Length, coreCount); k++)
		{
			string[] cols = lines[k].Split(',');
			for (int l = 0; l < Math.Min(cols.Length, coreCount); l++)
			{
				string val = cols[l].Trim();
				if (!string.IsNullOrEmpty(val) && double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
				{
					latencies[k, l] = num;
					if (k != l) values.Add(num);
				}
			}
		}
		for (int m = 0; m < coreCount; m++)
			latencies[m, m] = 0.0;
		return new InterCoreLatencyMatrix
		{
			CoreCount = coreCount,
			Latencies = latencies,
			AverageNs = values.Count > 0 ? values.Average() : 0.0,
			MinNs = values.Count > 0 ? values.Min() : 0.0,
			MaxNs = values.Count > 0 ? values.Max() : 0.0
		};
	}

	public static string? GenerateLatencyHeatmap(InterCoreLatencyMatrix lm)
	{
		try
		{
			int coreCount = lm.CoreCount;
			if (coreCount < 2) return null;
			int cellSize = Math.Max(28, Math.Min(48, 600 / coreCount));
			int leftMargin = 36;
			int topMargin = 24;
			int rightMargin = 80;
			int width = leftMargin + coreCount * cellSize + rightMargin;
			int height = topMargin + leftMargin + coreCount * cellSize;
			using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
			using var g = Graphics.FromImage(bitmap);
			g.SmoothingMode = SmoothingMode.HighQuality;
			g.TextRenderingHint = TextRenderingHint.AntiAlias;
			bool isDark = ThemeService.IsDarkEffective;
			var bgColor = isDark ? Color.FromArgb(255, 30, 30, 30) : Color.FromArgb(255, 255, 255, 255);
			var titleColor = isDark ? Color.FromArgb(255, 200, 200, 200) : Color.FromArgb(255, 40, 40, 40);
			var labelColor = isDark ? Color.FromArgb(255, 140, 140, 140) : Color.FromArgb(255, 120, 120, 120);
			g.Clear(bgColor);
			using var titleFont = new Font("Segoe UI", 10f, FontStyle.Bold);
			using var labelFont = new Font("Segoe UI", 7f);
			using var cellFont = new Font("Segoe UI", 6.5f);
			using var legendFont = new Font("Segoe UI", 7f);
			g.DrawString("Core-to-Core Latency (ns)", titleFont, new SolidBrush(titleColor), leftMargin, 4f);
			double maxVal = 0.0;
			for (int i = 0; i < coreCount; i++)
				for (int j = 0; j < coreCount; j++)
					if (lm.Latencies[i, j] > maxVal) maxVal = lm.Latencies[i, j];
			if (maxVal <= 0.0) maxVal = 200.0;
			for (int k = 0; k < coreCount; k++)
			{
				int x = leftMargin + k * cellSize;
				int y = topMargin + leftMargin + k * cellSize;
				var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
				g.DrawString(k.ToString(), labelFont, new SolidBrush(labelColor), x + cellSize / 2, topMargin + leftMargin / 2, format);
				g.DrawString(k.ToString(), labelFont, new SolidBrush(labelColor), leftMargin / 2, y + cellSize / 2, format);
			}
			for (int l = 0; l < coreCount; l++)
			{
				for (int m = 0; m < coreCount; m++)
				{
					int x2 = leftMargin + m * cellSize;
					int y2 = topMargin + leftMargin + l * cellSize;
					double val = lm.Latencies[l, m];
					Color cellColor;
					if (l == m)
					{
						cellColor = isDark ? Color.FromArgb(255, 20, 60, 20) : Color.FromArgb(255, 200, 240, 200);
					}
					else if (val < 0.0)
					{
						cellColor = isDark ? Color.FromArgb(255, 50, 50, 50) : Color.FromArgb(255, 230, 230, 230);
					}
					else
					{
						double ratio = Math.Min(val / maxVal, 1.0);
						if (ratio < 0.5)
						{
							double t = ratio * 2.0;
							cellColor = Color.FromArgb(255, (int)(30.0 + t * 200.0), (int)(180.0 - t * 80.0), (int)(30.0 + t * 20.0));
						}
						else
						{
							double t = (ratio - 0.5) * 2.0;
							cellColor = Color.FromArgb(255, (int)(230.0 + t * 25.0), (int)(100.0 - t * 80.0), (int)(50.0 - t * 30.0));
						}
					}
					using var brush = new SolidBrush(cellColor);
					g.FillRectangle(brush, x2 + 1, y2 + 1, cellSize - 2, cellSize - 2);
					if (val >= 0.0 && l != m)
					{
						var textColor = val / maxVal > 0.6 ? Color.White : Color.Black;
						var format2 = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
						g.DrawString(string.Format("{0:F0}", val), cellFont, new SolidBrush(textColor), x2 + cellSize / 2, y2 + cellSize / 2, format2);
					}
				}
			}
			int legendX = leftMargin + coreCount * cellSize + 8;
			int legendY = topMargin + leftMargin;
			int legendH = coreCount * cellSize;
			for (int n = 0; n < legendH; n++)
			{
				double ratio2 = 1.0 - (double)n / (double)legendH;
				Color legendColor;
				if (ratio2 < 0.5)
				{
					double t = ratio2 * 2.0;
					legendColor = Color.FromArgb(255, (int)(30.0 + t * 200.0), (int)(180.0 - t * 80.0), (int)(30.0 + t * 20.0));
				}
				else
				{
					double t = (ratio2 - 0.5) * 2.0;
					legendColor = Color.FromArgb(255, (int)(230.0 + t * 25.0), (int)(100.0 - t * 80.0), (int)(50.0 - t * 30.0));
				}
				using var legendBrush = new SolidBrush(legendColor);
				g.FillRectangle(legendBrush, legendX, legendY + n, 16, 1);
			}
			g.DrawString(string.Format("{0:F0}", maxVal), legendFont, new SolidBrush(labelColor), legendX + 20, legendY - 2);
			g.DrawString("0", legendFont, new SolidBrush(labelColor), legendX + 20, legendY + legendH - 12);
			g.DrawString("ns", legendFont, new SolidBrush(labelColor), legendX + 20, legendY + legendH / 2 - 6);
			string cacheDir = Path.Combine(ConfigManager.GetDataDir(), "BenchmarkCache");
			Directory.CreateDirectory(cacheDir);
			string outputPath = Path.Combine(cacheDir, "latency_heatmap_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
			bitmap.Save(outputPath, ImageFormat.Png);
			return outputPath;
		}
		catch { return null; }
	}

	private static int NormalizeCpuSingle(double rawScore)
	{
		if (rawScore <= 0.0) return 0;
		return Math.Max(0, (int)(rawScore / 728.0 * 100.0));
	}

	private static int NormalizeCpuMulti(double rawScore)
	{
		if (rawScore <= 0.0) return 0;
		return Math.Max(0, (int)(rawScore / 8351.0 * 100.0));
	}

	public static int NormalizeLatency(double ns)
	{
		if (!double.IsFinite(ns) || ns <= 0.0) return 0;
		if (ns <= 20.0) return 100;
		if (ns >= 300.0) return 0;
		return Math.Max(0, (int)((300.0 - ns) / 280.0 * 100.0));
	}

	private static int NormalizeMemCapacity(float gb)
	{
		if (gb <= 0f) return 0;
		return (int)((double)gb / 32.0 * 100.0);
	}

	private static int NormalizeDiskSeq(double mbs)
	{
		if (mbs <= 0.0) return 0;
		return (int)(mbs / 5911.0 * 100.0);
	}

	private static int NormalizeDisk4K(double iops)
	{
		if (iops <= 0.0) return 0;
		return (int)(iops / 99000.0 * 100.0);
	}

	private static int NormalizeDiskTemp(float temp)
	{
		if (temp <= 0f) return 50;
		if (temp <= 30f) return 100;
		if (temp >= 70f) return 0;
		return Math.Max(0, (int)((double)(70f - temp) / 40.0 * 100.0));
	}

	private static int NormalizeFurMarkScore(int furmarkScore)
	{
		if (furmarkScore <= 0) return 0;
		return (int)((double)furmarkScore / 4000.0 * 100.0);
	}

	public static int ComputeGamingScore(PerformanceBenchmarkResult r)
	{
		return (int)((double)r.Cpu.SingleCoreScore * 0.25 + (double)r.Cpu.MultiCoreScore * 0.1 + (double)r.Gpu.RenderScore * 0.35 + (double)r.Memory.CapacityScore * 0.05 + (double)r.Disk.SeqReadScore * 0.05 + (double)r.Disk.SeqWriteScore * 0.03 + (double)r.Disk.Random4KReadScore * 0.05 + (double)r.Disk.Random4KWriteScore * 0.02 + (double)r.Browser.TotalScore * 0.1);
	}

	public static int ComputeOfficeScore(PerformanceBenchmarkResult r)
	{
		return (int)((double)r.Cpu.SingleCoreScore * 0.2 + (double)r.Cpu.MultiCoreScore * 0.05 + (double)r.Gpu.RenderScore * 0.05 + (double)r.Memory.CapacityScore * 0.12 + (double)r.Disk.SeqReadScore * 0.1 + (double)r.Disk.SeqWriteScore * 0.08 + (double)r.Disk.Random4KReadScore * 0.06 + (double)r.Disk.Random4KWriteScore * 0.05 + (double)r.Browser.TotalScore * 0.29);
	}

	public static string ComputeGrade(int score)
	{
		if (score >= 55)
		{
			if (score >= 100)
			{
				if (score >= 130) return "S";
				return "A+";
			}
			if (score >= 75) return "A";
			return "B+";
		}
		if (score >= 20)
		{
			if (score >= 40) return "B";
			return "C";
		}
		if (score >= 10) return "D";
		return "E";
	}

	public static List<PerformanceBenchmarkResult> LoadHistory()
	{
		string path = Path.Combine(ConfigManager.GetDataDir(), "BenchmarkHistory.json");
		if (!File.Exists(path)) return [];
		try
		{
			return JsonSerializer.Deserialize<List<PerformanceBenchmarkResult>>(File.ReadAllText(path), s_jsonOpts) ?? [];
		}
		catch { return []; }
	}

	public static void SaveHistory(PerformanceBenchmarkResult result)
	{
		try
		{
			var list = LoadHistory();
			list.Add(result);
			if (list.Count > 20)
			{
				list = list.TakeLast(20).ToList();
			}
			string path = Path.Combine(ConfigManager.GetDataDir(), "BenchmarkHistory.json");
			File.WriteAllText(path, JsonSerializer.Serialize(list, s_jsonOpts));
		}
		catch { }
	}

	public static void DeleteHistory(int index)
	{
		try
		{
			var list = LoadHistory();
			if (index >= 0 && index < list.Count)
			{
				list.RemoveAt(index);
				string path = Path.Combine(ConfigManager.GetDataDir(), "BenchmarkHistory.json");
				File.WriteAllText(path, JsonSerializer.Serialize(list, s_jsonOpts));
			}
		}
		catch { }
	}

	public static void ClearHistory()
	{
		try
		{
			string path = Path.Combine(ConfigManager.GetDataDir(), "BenchmarkHistory.json");
			if (File.Exists(path)) File.Delete(path);
		}
		catch { }
	}

	/// <summary>
	/// 采集硬件信息快照。数据统一来自 HardwareInfoService（与「硬件信息」页同源，含 CPU-Z 数据源设置），
	/// 不再各自读取 WMI，避免性能测试报告与硬件信息页显示不一致。
	/// </summary>
	public static async Task PopulateHardwareInfoAsync(PerformanceBenchmarkResult result)
	{
		try
		{
			var detail = await HardwareInfoService.LoadDetailForDisplayAsync();

			result.CpuName = detail.Cpu?.Name ?? "";
			result.OsName = HardwareInfoService.GetSystemInfoText(detail.Windows);
			if (detail.Gpus.Count > 0)
			{
				result.GpuName = HardwareInfoService.PickPrimaryGpuName(detail.Gpus.Select(gpu => gpu.Name));
				result.GpuInfo = string.Join(" | ", detail.Gpus.Select(gpu =>
				    HardwareInfoService.FormatGpuDevice(gpu.Name!, gpu.MemorySize ?? gpu.AdapterRAM)));
			}
			if (detail.Motherboard != null)
			{
				var mb = detail.Motherboard;
				result.MotherboardName = (mb.Manufacturer + " " + mb.Model).Trim();
				if (!string.IsNullOrWhiteSpace(mb.Chipset))
				{
					result.MotherboardName = result.MotherboardName + " (" + mb.Chipset + ")";
				}
				if (!string.IsNullOrWhiteSpace(mb.BiosVersion))
				{
					result.MotherboardName = result.MotherboardName + " BIOS " + mb.BiosVersion;
				}
			}
			if (detail.Memory != null)
			{
				var mem = detail.Memory;
				var memParts = new List<string>();
				if (!string.IsNullOrWhiteSpace(mem.TotalCapacity)) memParts.Add(mem.TotalCapacity);
				if (!string.IsNullOrWhiteSpace(mem.MemoryType)) memParts.Add(mem.MemoryType);
				if (!string.IsNullOrWhiteSpace(mem.BusWidth)) memParts.Add(mem.BusWidth);
				foreach (var module in mem.Modules)
				{
					// 空插槽占位条目（无厂商/料号/频率）跳过
					if (string.IsNullOrWhiteSpace(module.Manufacturer) &&
						string.IsNullOrWhiteSpace(module.PartNumber) &&
						string.IsNullOrWhiteSpace(module.Speed))
						continue;
					var modParts = new List<string>();
					if (!string.IsNullOrWhiteSpace(module.Manufacturer)) modParts.Add(module.Manufacturer);
					if (!string.IsNullOrWhiteSpace(module.PartNumber)) modParts.Add(module.PartNumber);
					if (!string.IsNullOrWhiteSpace(module.Capacity)) modParts.Add(module.Capacity);
					if (!string.IsNullOrWhiteSpace(module.Speed)) modParts.Add(module.Speed);
					if (modParts.Count > 0) memParts.Add(string.Join(" ", modParts));
				}
				result.MemoryInfo = string.Join(" | ", memParts);
			}
			if (detail.Disks.Count > 0)
			{
				var diskParts = new List<string>();
				foreach (var disk in detail.Disks)
				{
					var dParts = new List<string>();
					if (!string.IsNullOrWhiteSpace(disk.Model)) dParts.Add(disk.Model);
					if (!string.IsNullOrWhiteSpace(disk.MediaType)) dParts.Add(disk.MediaType);
					if (!string.IsNullOrWhiteSpace(disk.Size)) dParts.Add(disk.Size);
					if (!string.IsNullOrWhiteSpace(disk.InterfaceType)) dParts.Add(disk.InterfaceType);
					if (dParts.Count > 0) diskParts.Add(string.Join(" ", dParts));
				}
				result.DiskInfo = string.Join(" | ", diskParts);
			}
			if (detail.Displays.Count > 0)
			{
				var displayParts = new List<string>();
				foreach (var display in detail.Displays)
				{
					var dParts = new List<string>();
					if (!string.IsNullOrWhiteSpace(display.Name)) dParts.Add(display.Name);
					if (!string.IsNullOrWhiteSpace(display.Resolution)) dParts.Add(display.Resolution);
					if (!string.IsNullOrWhiteSpace(display.RefreshRate)) dParts.Add(display.RefreshRate);
					if (display.IsPrimary) dParts.Add("主显");
					if (dParts.Count > 0) displayParts.Add(string.Join(" ", dParts));
				}
				result.DisplayInfo = string.Join(" | ", displayParts);
			}
		}
		catch { }

	}

	public static string BuildReportJson(PerformanceBenchmarkResult result, string? latencyHeatmapPath = null)
	{
		var lm = result.Cpu.LatencyMatrix;
		double[][]? latArray = null;
		if (lm != null)
		{
			latArray = new double[lm.CoreCount][];
			for (int i = 0; i < lm.CoreCount; i++)
			{
				latArray[i] = new double[lm.CoreCount];
				for (int j = 0; j < lm.CoreCount; j++)
				{
					latArray[i][j] = lm.Latencies[i, j];
				}
			}
		}
		return JsonSerializer.Serialize(new
		{
			testTime = result.TestTime.ToString("yyyy-MM-dd HH:mm:ss"),
			durationMode = result.DurationMode,
			totalDuration = result.TotalDuration.ToString("m\\mss\\s"),
			cpuName = result.CpuName,
			gpuName = result.GpuName,
			gpuInfo = result.GpuInfo,
			osName = result.OsName,
			motherboardName = result.MotherboardName,
			memoryInfo = result.MemoryInfo,
			diskInfo = result.DiskInfo,
			displayInfo = result.DisplayInfo,
			gamingScore = result.GamingScore,
			gamingGrade = result.GamingGrade,
			officeScore = result.OfficeScore,
			officeGrade = result.OfficeGrade,
			winScore = result.Win.FinalScore,
			winGrade = result.Win.Grade,
			winBestAvgMs = result.Win.BestAvgMs,
			cpu = new
			{
				singleCoreScore = result.Cpu.SingleCoreScore,
				singleCoreIterations = result.Cpu.SingleCoreIterations,
				multiCoreScore = result.Cpu.MultiCoreScore,
				multiCoreIterations = result.Cpu.MultiCoreIterations,
				latencyScore = result.Cpu.LatencyScore,
				latencyMatrix = (object?)(lm != null ? new
				{
					coreCount = lm.CoreCount,
					averageNs = lm.AverageNs,
					minNs = lm.MinNs,
					maxNs = lm.MaxNs,
					latencies = latArray,
					heatmapBase64 = latencyHeatmapPath != null && File.Exists(latencyHeatmapPath) ? Convert.ToBase64String(File.ReadAllBytes(latencyHeatmapPath)) : (string?)null
				} : null)
			},
			gpu = new
			{
				gpuName = result.Gpu.GpuName,
				gpuIndex = result.Gpu.GpuIndex,
				renderScore = result.Gpu.RenderScore,
				renderFps = result.Gpu.RenderFps,
				furMarkScore = result.Gpu.FurMarkScore,
				avgFps = result.Gpu.AvgFps,
				minFps = result.Gpu.MinFps,
				maxFps = result.Gpu.MaxFps
			},
			memory = new
			{
				capacityScore = result.Memory.CapacityScore,
				totalCapacityGB = result.Memory.TotalCapacityGB
			},
			disk = new
			{
				seqReadScore = result.Disk.SeqReadScore,
				seqReadMBs = result.Disk.SeqReadMBs,
				seqWriteScore = result.Disk.SeqWriteScore,
				seqWriteMBs = result.Disk.SeqWriteMBs,
				random4KReadScore = result.Disk.Random4KReadScore,
				random4KReadIops = result.Disk.Random4KReadIops,
				random4KWriteScore = result.Disk.Random4KWriteScore,
				random4KWriteIops = result.Disk.Random4KWriteIops,
				tempScore = result.Disk.TempScore,
				temperature = result.Disk.Temperature
			},
			browser = new
			{
				totalScore = result.Browser.TotalScore,
				jsScore = result.Browser.JsScore,
				domScore = result.Browser.DomScore,
				cardScore = result.Browser.CardScore,
				cssScore = result.Browser.CssScore,
				layoutScore = result.Browser.LayoutScore,
				eventScore = result.Browser.EventScore
			},
			filename = "性能测试报告_" + result.TestTime.ToString("yyyyMMdd_HHmmss") + ".pdf",
			appVersion = "1.0.2"
		});
	}
}

internal readonly record struct FurMarkGpuBlock(string DeviceId, string Memory, string Driver);

internal readonly record struct FurMarkVulkanDevice(string Name, string DeviceId);
