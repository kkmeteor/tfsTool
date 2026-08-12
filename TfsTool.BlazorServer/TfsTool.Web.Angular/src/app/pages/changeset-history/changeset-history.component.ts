import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatNativeDateModule } from '@angular/material/core';
import { MatButtonModule } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ConfigService } from '../../services/config.service';
import { ApiService } from '../../services/api.service';
import { ChangesetInfo } from '../../models/changeset.model';

@Component({
  selector: 'app-changeset-history',
  standalone: true,
  imports: [
    FormsModule,
    MatFormFieldModule,
    MatSelectModule,
    MatDatepickerModule,
    MatNativeDateModule,
    MatButtonModule,
    MatTableModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatSnackBarModule,
    MatInputModule,
    MatProgressBarModule
  ],
  templateUrl: './changeset-history.component.html',
  styleUrl: './changeset-history.component.scss'
})
export class ChangesetHistoryComponent implements OnInit {
  private configService = inject(ConfigService);
  private apiService = inject(ApiService);
  private snackBar = inject(MatSnackBar);

  selectedSourcePath = signal('');
  startDate: Date | null = new Date(Date.now() - 30 * 24 * 60 * 60 * 1000);
  endDate: Date | null = new Date();

  changesets = signal<ChangesetInfo[]>([]);
  isQuerying = signal(false);
  progressMessage = signal('');
  submitterFilter = signal('');

  readonly displayedColumns = ['id', 'storyOrBugId', 'submitter', 'reviewer', 'date', 'description'];

  projects = computed(() => this.configService.projects());

  submitters = computed(() => {
    const subs = new Set(this.changesets().map(c => c.submitter).filter(s => !!s));
    return Array.from(subs).sort();
  });

  filteredChangesets = computed(() => {
    const filter = this.submitterFilter();
    if (!filter) return this.changesets();
    return this.changesets().filter(c =>
      c.submitter?.toLowerCase().includes(filter.toLowerCase())
    );
  });

  ngOnInit(): void {
    const projects = this.projects();
    if (projects.length > 0) {
      this.selectedSourcePath.set(projects[0].path);
    }
  }

  async executeQuery(): Promise<void> {
    const sourcePath = this.selectedSourcePath();
    if (!sourcePath) {
      this.snackBar.open('请选择源路径', '关闭', { duration: 3000 });
      return;
    }

    this.isQuerying.set(true);
    this.progressMessage.set('开始查询...');

    try {
      const result = await this.apiService.getChangesetHistory({
        tfsUrl: this.configService.tfsUrl,
        sourcePath: sourcePath,
        startDate: this.startDate ? this.startDate.toISOString() : null,
        endDate: this.endDate ? this.endDate.toISOString() : null
      }).toPromise();

      this.changesets.set(result || []);
      this.submitterFilter.set('');
      this.progressMessage.set(`查询完成！共找到 ${result?.length || 0} 个变更集`);
    } catch (error: unknown) {
      const msg = error instanceof Error ? error.message : '未知错误';
      this.progressMessage.set(`错误: ${msg}`);
      this.snackBar.open(`查询失败: ${msg}`, '关闭', { duration: 5000 });
    } finally {
      this.isQuerying.set(false);
    }
  }

  clearFilter(): void {
    this.submitterFilter.set('');
  }
}
