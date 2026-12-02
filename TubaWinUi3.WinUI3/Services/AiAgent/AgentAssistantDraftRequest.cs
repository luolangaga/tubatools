namespace TubaWinUi3.Services.AiAgent;

/// <summary>
/// 外部页面「交给 AI 助手分析」的入口参数：打开 AI 助手并新建会话，把分析提示词预填进输入框
/// （不自动发送，由用户确认后发送）。与 "plugin" 草稿入口同一通道，见 AiAssistantPage.OnNavigatedTo。
/// </summary>
public sealed record AgentAssistantDraftRequest(string Draft);
