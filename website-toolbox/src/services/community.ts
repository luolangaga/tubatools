import { copyText } from './toast';

/** 与桌面版 DashboardPage 保持一致。 */
export const QQ_GROUP = '1124067964';

export function copyQqGroup(): Promise<boolean> {
  return copyText(QQ_GROUP, `QQ 群号 ${QQ_GROUP} 已复制，打开 QQ 搜索即可加入`);
}
