import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatNativeDateModule } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTableModule } from '@angular/material/table';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatDialogModule, MatDialog } from '@angular/material/dialog';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ConfigService } from '../../services/config.service';
import { ApiService } from '../../services/api.service';
import {
  ChangesetInfo,
  ChangesetMergeStatus,
  STATUS_LABELS,
  EDITABLE_STATUSES,
  FILTER_STATUSES
} from '../../models/changeset.model';
import { BatchDialogComponent } from './batch-dialog.component';

@Component({
  selector: 'app-comparison',
  standalone: true,
  imports: [
    FormsModule,
    MatFormFieldModule,
    MatSelectModule,
    MatDatepickerModule,
    MatNativeDateModule,
    MatButtonModule,
    MatTabsModule,
    MatTableModule,
    MatCheckboxModule,
    MatIconModule,
    MatChipsModule,
    MatSnackBarModule,
    MatProgressSpinnerModule,
    MatTooltipModule,
    MatDialogModule,
    MatInputModule,
    MatProgressBarModule
  ],
  templateUrl: './comparison.component.html',
  styleUrl: './comparison.component.scss'
})
export class ComparisonComponent implements OnInit {
  private configService = inject(ConfigService);
  private apiService = inject(ApiService);
  private snackBar = inject(MatSnackBar);
  private dialog = inject(MatDialog);

  selectedSourcePath = signal('');
  selectedTargetPath = signal('');
  startDate: Date | null = new Date(Date.now() - 30 * 24 * 60 * 60 * 1000);
  endDate: Date | null = new Date();

  mergedChangesets = signal<ChangesetInfo[]>([]);
  unmergedChangesets = signal<ChangesetInfo[]>([]);
  selectedMerged = signal<Set<string>>(new Set());
  selectedUnmerged = signal<Set<string>>(new Set());

  unmergedSubmitterFilters = signal<string[]>([]);
  unmergedStatusFilters = signal<ChangesetMergeStatus[]>([]);
  mergedSubmitterFilters = signal<string[]>([]);
  mergedStatusFilters = signal<ChangesetMergeStatus[]>([]);

  isComparing = signal(false);
  isSending = signal(false);
  progressMessage = signal('');

  readonly STATUS_LABELS = STATUS_LABELS;
  readonly EDITABLE_STATUSES = EDITABLE_STATUSES;
  readonly FILTER_STATUSES = FILTER_STATUSES;

  readonly unmergedColumns = ['select', 'status', 'id', 'storyOrBugId', 'submitter', 'reviewer', 'date', 'description'];
  readonly mergedColumns = ['status', 'id', 'storyOrBugId', 'submitter', 'reviewer', 'date', 'description'];

  projects = computed(() => this.configService.projects());

  unmergedSubmitters = computed(() => {
    const submitters = new Set(this.unmergedChangesets().map(c => c.submitter).filter(s => !!s));
    return Array.from(submitters).sort();
  });

  mergedSubmitters = computed(() => {
    const submitters = new Set(this.mergedChangesets().map(c => c.submitter).filter(s => !!s));
    return Array.from(submitters).sort();
  });

  filteredUnmerged = computed(() => {
    let items = this.unmergedChangesets();
    const sf = this.unmergedSubmitterFilters();
    const stf = this.unmergedStatusFilters();
    if (sf.length > 0) {
      items = items.filter(c => sf.includes(c.submitter));
    }
    if (stf.length > 0) {
      items = items.filter(c => stf.includes(c.mergeStatus));
    }
    return items;
  });

  filteredMerged = computed(() => {
    let items = this.mergedChangesets();
    const sf = this.mergedSubmitterFilters();
    const stf = this.mergedStatusFilters();
    if (sf.length > 0) {
      items = items.filter(c => sf.includes(c.submitter));
    }
    if (stf.length > 0) {
      items = items.filter(c => stf.includes(c.mergeStatus));
    }
    return items;
  });

  ngOnInit(): void {
    const projects = this.projects();
    if (projects.length > 0) {
      this.selectedSourcePath.set(projects[0].path);
      this.selectedTargetPath.set(projects[0].path);
    }
  }

  async executeComparison(): Promise<void> {
    const sourcePath = this.selectedSourcePath();
    const targetPath = this.selectedTargetPath();

    if (!sourcePath || !targetPath) {
      this.snackBar.open('请选择源项目和目标项目', '关闭', { duration: 3000 });
      return;
    }

    this.isComparing.set(true);
    this.progressMessage.set('开始比较...');

    const sourceProject = this.projects().find(p => p.path === sourcePath);
    const targetProject = this.projects().find(p => p.path === targetPath);

    try {
      const result = await this.apiService.compareWithStatus({
        tfsUrl: this.configService.tfsUrl,
        sourceProjectPath: sourcePath,
        sourceProjectName: sourceProject?.displayName || '',
        targetProjectPath: targetPath,
        targetProjectName: targetProject?.displayName || '',
        startDate: this.startDate ? this.startDate.toISOString() : null,
        endDate: this.endDate ? this.endDate.toISOString() : null
      }).toPromise();

      if (result) {
        this.mergedChangesets.set(result.merged || []);
        this.unmergedChangesets.set(result.unmerged || []);
        this.selectedMerged.set(new Set());
        this.selectedUnmerged.set(new Set());
        this.progressMessage.set(
          `比较完成！已合并: ${result.merged?.length || 0}, 未合并: ${result.unmerged?.length || 0}`
        );
      }
    } catch (error: unknown) {
      const msg = error instanceof Error ? error.message : '未知错误';
      this.progressMessage.set(`错误: ${msg}`);
      this.snackBar.open(`比较失败: ${msg}`, '关闭', { duration: 5000 });
    } finally {
      this.isComparing.set(false);
    }
  }

  async onStatusChange(item: ChangesetInfo, newStatus: ChangesetMergeStatus): Promise<void> {
    const sourcePath = this.selectedSourcePath();
    const targetPath = this.selectedTargetPath();

    if (!sourcePath || !targetPath) {
      this.snackBar.open('请先选择源项目和目标项目', '关闭', { duration: 3000 });
      return;
    }

    try {
      const result = await this.apiService.updateStatus({
        changesetId: item.id,
        sourceProjectPath: sourcePath,
        targetProjectPath: targetPath,
        newStatus: newStatus,
        operator: 'angular-user',
        remark: '通过单行修改标记'
      }).toPromise();

      if (result?.success) {
        item.mergeStatus = newStatus;
        this.snackBar.open(
          `变更集 ${item.id} 状态已更新为: ${STATUS_LABELS[newStatus]}`,
          '关闭',
          { duration: 3000 }
        );
      } else {
        this.snackBar.open(`变更集 ${item.id} 状态更新失败`, '关闭', { duration: 3000 });
      }
    } catch (error: unknown) {
      const msg = error instanceof Error ? error.message : '未知错误';
      this.snackBar.open(`状态更新异常: ${msg}`, '关闭', { duration: 3000 });
    }
  }

  openBatchDialog(): void {
    const selectedIds = Array.from(this.selectedUnmerged());
    const items = this.unmergedChangesets().filter(c => selectedIds.includes(c.id));

    const dialogRef = this.dialog.open(BatchDialogComponent, {
      width: '400px',
      data: { count: items.length }
    });

    dialogRef.afterClosed().subscribe(async (result: ChangesetMergeStatus | undefined) => {
      if (result !== undefined) {
        await this.executeBatchUpdate(items, result);
      }
    });
  }

  private async executeBatchUpdate(items: ChangesetInfo[], newStatus: ChangesetMergeStatus): Promise<void> {
    const sourcePath = this.selectedSourcePath();
    const targetPath = this.selectedTargetPath();

    try {
      const result = await this.apiService.batchUpdateStatus({
        changesetIds: items.map(i => i.id),
        sourceProjectPath: sourcePath,
        targetProjectPath: targetPath,
        newStatus: newStatus,
        operator: 'angular-user',
        remark: '通过批量处理标记'
      }).toPromise();

      if (result?.success) {
        items.forEach(item => item.mergeStatus = newStatus);
        this.selectedUnmerged.set(new Set());
        this.snackBar.open(
          `成功批量处理 ${result.data} 个变更集: ${STATUS_LABELS[newStatus]}`,
          '关闭',
          { duration: 3000 }
        );
      }
    } catch (error: unknown) {
      const msg = error instanceof Error ? error.message : '未知错误';
      this.snackBar.open(`批量处理失败: ${msg}`, '关闭', { duration: 3000 });
    }
  }

  async sendDingTalkNotification(): Promise<void> {
    const selectedIds = Array.from(this.selectedUnmerged());
    if (selectedIds.length === 0) {
      this.snackBar.open('请先选择要发送通知的变更集', '关闭', { duration: 3000 });
      return;
    }

    const targetPath = this.selectedTargetPath();
    const targetProject = this.projects().find(p => p.path === targetPath);
    const targetName = targetProject?.displayName || targetPath || '目标项目';

    this.isSending.set(true);
    let successCount = 0;
    let failCount = 0;

    const items = this.unmergedChangesets().filter(c => selectedIds.includes(c.id));

    for (const item of items) {
      try {
        const content = `变更集 ID: ${item.id} | 时间: ${item.date} | 注释: ${item.description} | 提交者：${item.submitter} | 需合并到 ${targetName}，请及时处理！`;
        await this.apiService.sendDingTalkNotification(content).toPromise();
        successCount++;
        this.progressMessage.set(`正在发送... (${successCount}/${items.length})`);
      } catch {
        failCount++;
      }
    }

    if (failCount === 0) {
      this.progressMessage.set(`钉钉通知发送成功！共发送 ${successCount} 条`);
    } else {
      this.progressMessage.set(`通知发送完成：成功 ${successCount} 条，失败 ${failCount} 条`);
    }

    this.isSending.set(false);
  }

  clearUnmergedFilters(): void {
    this.unmergedSubmitterFilters.set([]);
    this.unmergedStatusFilters.set([]);
  }

  clearMergedFilters(): void {
    this.mergedSubmitterFilters.set([]);
    this.mergedStatusFilters.set([]);
  }

  isUnmergedSelected(id: string): boolean {
    return this.selectedUnmerged().has(id);
  }

  toggleUnmergedSelection(id: string, checked: boolean): void {
    const current = new Set(this.selectedUnmerged());
    if (checked) {
      current.add(id);
    } else {
      current.delete(id);
    }
    this.selectedUnmerged.set(current);
  }
}
