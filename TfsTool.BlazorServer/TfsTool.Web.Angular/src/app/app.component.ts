import { Component, inject, OnInit } from '@angular/core';
import { RouterOutlet, RouterLink, RouterLinkActive } from '@angular/router';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatSidenavModule, MatSidenav } from '@angular/material/sidenav';
import { MatListModule } from '@angular/material/list';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { ConfigService } from './services/config.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatToolbarModule,
    MatSidenavModule,
    MatListModule,
    MatIconModule,
    MatButtonModule
  ],
  template: `
    <mat-sidenav-container class="sidenav-container">
      <mat-sidenav #sidenav mode="side" opened class="sidenav">
        <div class="sidenav-header">
          <mat-icon class="logo-icon">compare_arrows</mat-icon>
          <span class="logo-text">TFS Tool</span>
        </div>
        <mat-nav-list>
          <a mat-list-item routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{exact: true}">
            <mat-icon matListItemIcon>home</mat-icon>
            <span matListItemTitle>首页</span>
          </a>
          <a mat-list-item routerLink="/comparison" routerLinkActive="active">
            <mat-icon matListItemIcon>compare_arrows</mat-icon>
            <span matListItemTitle>变更集比较</span>
          </a>
          <a mat-list-item routerLink="/changesethistory" routerLinkActive="active">
            <mat-icon matListItemIcon>history</mat-icon>
            <span matListItemTitle>变更集历史记录</span>
          </a>
          <a mat-list-item routerLink="/mergecandidates" routerLinkActive="active">
            <mat-icon matListItemIcon>merge_type</mat-icon>
            <span matListItemTitle>合并候选</span>
          </a>
        </mat-nav-list>
      </mat-sidenav>
      <mat-sidenav-content>
        <mat-toolbar color="primary" class="toolbar">
          <button mat-icon-button (click)="sidenav.toggle()">
            <mat-icon>menu</mat-icon>
          </button>
          <span>TFS 变更集管理工具</span>
        </mat-toolbar>
        <div class="content">
          <router-outlet />
        </div>
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
  styles: [`
    .sidenav-container {
      height: 100vh;
    }

    .sidenav {
      width: 240px;
      border-right: 1px solid rgba(0, 0, 0, 0.12);
    }

    .sidenav-header {
      display: flex;
      align-items: center;
      padding: 16px;
      gap: 8px;
    }

    .logo-icon {
      font-size: 28px;
      width: 28px;
      height: 28px;
      color: var(--mat-sys-primary);
    }

    .logo-text {
      font-size: 20px;
      font-weight: 500;
    }

    .toolbar {
      position: sticky;
      top: 0;
      z-index: 100;
    }

    .content {
      padding: 24px;
      max-width: 1400px;
    }

    .active {
      background-color: rgba(0, 0, 0, 0.05) !important;
    }
  `]
})
export class AppComponent implements OnInit {
  private configService = inject(ConfigService);

  ngOnInit(): void {
    this.configService.loadProjects().subscribe();
  }
}
