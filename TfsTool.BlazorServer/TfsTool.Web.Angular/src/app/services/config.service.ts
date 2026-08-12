import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { ProjectInfo } from '../models/project-info.model';
import { ApiService } from './api.service';

/**
 * 项目配置服务，缓存项目列表
 */
@Injectable({
  providedIn: 'root'
})
export class ConfigService {
  private apiService = inject(ApiService);

  /** 项目列表信号 */
  projects = signal<ProjectInfo[]>([]);

  /** TFS URL（硬编码，与后端配置一致） */
  readonly tfsUrl = 'http://10.10.10.63:8080/tfs/DefaultCollection';

  /** 是否已加载 */
  loaded = signal(false);

  /**
   * 加载项目配置
   */
  loadProjects(): Observable<ProjectInfo[]> {
    return this.apiService.getProjects().pipe(
      tap(projects => {
        this.projects.set(projects);
        this.loaded.set(true);
      })
    );
  }
}
