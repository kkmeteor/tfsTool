import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { ChangesetInfo, ChangesetMergeStatus } from '../models/changeset.model';
import { ProjectInfo } from '../models/project-info.model';
import { CompareResult } from '../models/compare-result.model';

/**
 * 统一封装所有后端 API 调用
 */
@Injectable({
  providedIn: 'root'
})
export class ApiService {
  private http = inject(HttpClient);

  /**
   * 获取项目配置列表
   */
  getProjects(): Observable<ProjectInfo[]> {
    return this.http
      .get<{ success: boolean; data: ProjectInfo[] }>('/api/config/projects')
      .pipe(map(res => res.data || []));
  }

  /**
   * 比较变更集（含本地状态合并）
   */
  compareWithStatus(request: {
    tfsUrl: string;
    sourceProjectPath: string;
    sourceProjectName: string;
    targetProjectPath: string;
    targetProjectName: string;
    startDate: string | null;
    endDate: string | null;
  }): Observable<CompareResult> {
    return this.http.post<any>('/api/tfs/comparewithstatus', request).pipe(
      map(res => this.mapCompareResult(res))
    );
  }

  /**
   * 查询变更集历史
   */
  getChangesetHistory(request: {
    tfsUrl: string;
    sourcePath: string;
    startDate: string | null;
    endDate: string | null;
  }): Observable<ChangesetInfo[]> {
    return this.http.post<any[]>('/api/changesethistory/query', request).pipe(
      map(res => (res || []).map(item => this.mapChangesetInfo(item)))
    );
  }

  /**
   * 获取合并候选
   */
  getMergeCandidates(request: {
    tfsUrl: string;
    sourcePath: string;
    targetPath: string;
  }): Observable<ChangesetInfo[]> {
    return this.http.post<any[]>('/api/tfs/mergecandidates', request).pipe(
      map(res => (res || []).map(item => this.mapChangesetInfo(item)))
    );
  }

  /**
   * 更新单个变更集状态
   */
  updateStatus(request: {
    changesetId: string;
    sourceProjectPath: string;
    targetProjectPath: string;
    newStatus: number;
    operator: string;
    remark: string;
  }): Observable<{ success: boolean; message: string }> {
    return this.http.post<{ success: boolean; message: string }>(
      '/api/changesetstatus/update',
      request
    );
  }

  /**
   * 批量更新变更集状态
   */
  batchUpdateStatus(request: {
    changesetIds: string[];
    sourceProjectPath: string;
    targetProjectPath: string;
    newStatus: number;
    operator: string;
    remark: string;
  }): Observable<{ success: boolean; data: number; message: string }> {
    return this.http.post<{ success: boolean; data: number; message: string }>(
      '/api/changesetstatus/batchupdate',
      request
    );
  }

  /**
   * 发送钉钉通知
   */
  sendDingTalkNotification(content: string): Observable<{ success: boolean; message: string }> {
    return this.http.post<{ success: boolean; message: string }>(
      '/api/notification/dingtalk',
      { content }
    );
  }

  /**
   * 健康检查
   */
  healthCheck(): Observable<unknown> {
    return this.http.get('/api/tfs/health');
  }

  /**
   * 将后端 PascalCase 的 CompareResult 映射为前端 camelCase 格式
   */
  private mapCompareResult(res: any): CompareResult {
    return {
      merged: (res.Merged || res.merged || []).map((item: any) => this.mapChangesetInfo(item)),
      unmerged: (res.Unmerged || res.unmerged || []).map((item: any) => this.mapChangesetInfo(item))
    };
  }

  /**
   * 将后端 PascalCase 的 ChangesetInfo 映射为前端 camelCase 格式
   */
  private mapChangesetInfo(item: any): ChangesetInfo {
    return {
      id: item.Id ?? item.id ?? '',
      submitter: item.Submitter ?? item.submitter ?? '',
      date: item.Date ?? item.date ?? '',
      description: item.Description ?? item.description ?? '',
      reviewer: item.Reviewer ?? item.reviewer ?? '',
      storyOrBugId: item.StoryOrBugId ?? item.storyOrBugId ?? '',
      mergeStatus: (item.MergeStatus ?? item.mergeStatus ?? 0) as ChangesetMergeStatus
    };
  }
}
