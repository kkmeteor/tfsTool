import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import { MatCardModule } from '@angular/material/card';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ConfigService } from '../../services/config.service';
import { ApiService } from '../../services/api.service';
import { ChangesetInfo } from '../../models/changeset.model';

@Component({
  selector: 'app-merge-candidates',
  standalone: true,
  imports: [
    FormsModule,
    MatFormFieldModule,
    MatSelectModule,
    MatButtonModule,
    MatTableModule,
    MatCardModule,
    MatProgressSpinnerModule,
    MatSnackBarModule,
    MatProgressBarModule
  ],
  templateUrl: './merge-candidates.component.html',
  styleUrl: './merge-candidates.component.scss'
})
export class MergeCandidatesComponent implements OnInit {
  private configService = inject(ConfigService);
  private apiService = inject(ApiService);
  private snackBar = inject(MatSnackBar);

  sourcePath = signal('');
  targetPath = signal('');
  candidates = signal<ChangesetInfo[]>([]);
  isLoading = signal(false);
  progressMessage = signal('');

  readonly displayedColumns = ['id', 'submitter', 'date', 'description'];

  projects = computed(() => this.configService.projects());

  ngOnInit(): void {
    const projects = this.projects();
    if (projects.length > 0) {
      this.sourcePath.set(projects[0].path);
      this.targetPath.set(projects[0].path);
    }
  }

  async loadMergeCandidates(): Promise<void> {
    const source = this.sourcePath();
    const target = this.targetPath();

    if (!source || !target) {
      this.snackBar.open('请填写源路径和目标路径', '关闭', { duration: 3000 });
      return;
    }

    this.isLoading.set(true);
    this.progressMessage.set('正在查询合并候选...');

    try {
      const result = await this.apiService.getMergeCandidates({
        tfsUrl: this.configService.tfsUrl,
        sourcePath: source,
        targetPath: target
      }).toPromise();

      this.candidates.set(result || []);
      this.progressMessage.set(`查询完成，找到 ${result?.length || 0} 个合并候选`);
    } catch (error: unknown) {
      const msg = error instanceof Error ? error.message : '未知错误';
      this.progressMessage.set(`查询失败: ${msg}`);
      this.snackBar.open(`查询失败: ${msg}`, '关闭', { duration: 5000 });
    } finally {
      this.isLoading.set(false);
    }
  }
}
