import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatGridListModule } from '@angular/material/grid-list';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [
    RouterLink,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatGridListModule
  ],
  template: `
    <h2>欢迎使用 TFS 变更集比较工具</h2>

    <div class="card-grid">
      <mat-card class="feature-card">
        <mat-card-header>
          <mat-icon mat-card-avatar>compare_arrows</mat-icon>
          <mat-card-title>变更集比较</mat-card-title>
        </mat-card-header>
        <mat-card-content>
          <p>比较两个项目之间的变更集，识别已合并和未合并的变更集。</p>
        </mat-card-content>
        <mat-card-actions>
          <a mat-button color="primary" routerLink="/comparison">进入</a>
        </mat-card-actions>
      </mat-card>

      <mat-card class="feature-card">
        <mat-card-header>
          <mat-icon mat-card-avatar>merge_type</mat-icon>
          <mat-card-title>合并候选</mat-card-title>
        </mat-card-header>
        <mat-card-content>
          <p>查看可以合并的变更集候选列表。</p>
        </mat-card-content>
        <mat-card-actions>
          <a mat-button color="primary" routerLink="/mergecandidates">进入</a>
        </mat-card-actions>
      </mat-card>

      <mat-card class="feature-card">
        <mat-card-header>
          <mat-icon mat-card-avatar>history</mat-icon>
          <mat-card-title>变更集历史记录</mat-card-title>
        </mat-card-header>
        <mat-card-content>
          <p>查看指定项目的变更集提交历史记录，支持按日期和提交者筛选。</p>
        </mat-card-content>
        <mat-card-actions>
          <a mat-button color="primary" routerLink="/changesethistory">进入</a>
        </mat-card-actions>
      </mat-card>
    </div>
  `,
  styles: [`
    h2 {
      margin-bottom: 24px;
    }

    .card-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
      gap: 24px;
    }

    .feature-card {
      mat-icon[mat-card-avatar] {
        font-size: 40px;
        width: 40px;
        height: 40px;
        color: var(--mat-sys-primary);
      }
    }
  `]
})
export class HomeComponent {}
