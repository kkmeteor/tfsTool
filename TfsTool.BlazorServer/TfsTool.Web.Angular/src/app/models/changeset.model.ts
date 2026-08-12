/**
 * 变更集合并状态枚举
 */
export enum ChangesetMergeStatus {
  /** 待处理（默认状态） */
  Pending = 0,
  /** 需要合并 */
  NeedMerge = 1,
  /** 不需要合并 */
  NoNeedMerge = 2,
  /** 稍后需要合并 */
  LaterMerge = 3,
  /** 已手动合并 */
  ManuallyMerged = 4
}

/**
 * 变更集信息
 */
export interface ChangesetInfo {
  id: string;
  submitter: string;
  date: string;
  description: string;
  reviewer: string;
  storyOrBugId: string;
  mergeStatus: ChangesetMergeStatus;
}

/**
 * 状态显示文本映射
 */
export const STATUS_LABELS: Record<ChangesetMergeStatus, string> = {
  [ChangesetMergeStatus.Pending]: '待处理',
  [ChangesetMergeStatus.NeedMerge]: '需合并',
  [ChangesetMergeStatus.NoNeedMerge]: '不合并',
  [ChangesetMergeStatus.LaterMerge]: '延迟合并',
  [ChangesetMergeStatus.ManuallyMerged]: '已手动合并'
};

/**
 * 可选的状态列表（用于下拉框，不含 Pending）
 */
export const EDITABLE_STATUSES: ChangesetMergeStatus[] = [
  ChangesetMergeStatus.NeedMerge,
  ChangesetMergeStatus.NoNeedMerge,
  ChangesetMergeStatus.LaterMerge,
  ChangesetMergeStatus.ManuallyMerged
];

/**
 * 所有筛选状态列表
 */
export const FILTER_STATUSES: ChangesetMergeStatus[] = [
  ChangesetMergeStatus.NeedMerge,
  ChangesetMergeStatus.NoNeedMerge,
  ChangesetMergeStatus.LaterMerge,
  ChangesetMergeStatus.ManuallyMerged,
  ChangesetMergeStatus.Pending
];
