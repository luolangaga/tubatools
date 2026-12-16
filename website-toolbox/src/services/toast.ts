import { ref } from 'vue';

export const toastMessage = ref('');
let toastTimer: number | undefined;

export function showToast(message: string, duration = 2200): void {
  toastMessage.value = message;
  if (toastTimer) window.clearTimeout(toastTimer);
  toastTimer = window.setTimeout(() => {
    toastMessage.value = '';
  }, duration);
}

export async function copyText(text: string, successMessage = '已复制到剪贴板'): Promise<boolean> {
  try {
    await navigator.clipboard.writeText(text);
    showToast(successMessage);
    return true;
  } catch {
    const textarea = document.createElement('textarea');
    textarea.value = text;
    textarea.style.position = 'fixed';
    textarea.style.opacity = '0';
    document.body.appendChild(textarea);
    textarea.select();
    try {
      const copied = document.execCommand('copy');
      showToast(copied ? successMessage : '复制失败，请手动选择复制');
      return copied;
    } catch {
      showToast('复制失败，请手动选择复制');
      return false;
    } finally {
      document.body.removeChild(textarea);
    }
  }
}
