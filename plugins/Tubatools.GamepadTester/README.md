# 手柄测试

图吧工具箱插件：用一页完成手柄体检。不需要额外安装驱动，XInput 手柄即插即测；其他 HID 手柄可以在「原始数据」里确认系统是否收到输入。

## 能测什么

- **按键**：Xbox 布局手柄图实时点亮，16 项检查清单（ABXY、LB/RB、视图/菜单、L3/R3、十字键、LT/RT），按过一次就记录，不要求顺序。
- **摇杆**：实时轨迹盘、松手偏移、最大推满、圆度误差与 36 扇区覆盖。松手偏移超过 10% 记为疑似漂移；覆盖 24 个扇区以上才计算圆度。
- **扳机**：LT/RT 实时行程、最大/静止值，自动区分模拟扳机与数字扳机，并提示「按不到底」或「松手不回零」。
- **震动**：左右马达独立滑块（低频/高频）、轻震/重震/左强右弱/爆发脉冲预设。切页或关窗自动停止。
- **回报率**：XInput 状态包变化速率、平均间隔、抖动、间隔范围与最近 60 秒折线。
- **原始数据**：XInput 数据包/按键位/原始轴值，以及 Windows.Gaming.Input 枚举到的 HID 手柄按键、轴、八向开关与电量。

## 使用

1. 连接手柄，按任意键唤醒。
2. 在顶部选择 P1–P4 槽位；「重新扫描」会重新读取设备。
3. 按标签页逐项测试；「复制测试报告」会把当前结果复制到剪贴板，方便发群或留档。

## 口径说明

- XInput 只提供状态包。回报率是 Windows 驱动合并后的观测值，通常低于手柄物理回报率，也不代表「按下到画面响应」的端到端延迟。
- Guide / Home 键由系统保留，XInput 不提供状态，因此不在检查清单里。
- 部分第三方手柄需要厂商驱动才会震动；设备能力页会显示 XInput 是否报告了马达。
- HID 列表来自 `Windows.Gaming.Input.RawGameController`，精简系统或相关服务被禁用时可能枚举失败，此时 XInput 测试仍然可用。

## 构建

```powershell
dotnet build .\plugins\Tubatools.GamepadTester\Tubatools.GamepadTester.csproj -c Release
dotnet pack .\plugins\Tubatools.GamepadTester\Tubatools.GamepadTester.csproj -c Release -o .\artifacts
```
