import { ChangesetInfo } from './changeset.model';

/**
 * 比较结果
 */
export interface CompareResult {
  merged: ChangesetInfo[];
  unmerged: ChangesetInfo[];
}
