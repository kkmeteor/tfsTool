import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatRadioModule } from '@angular/material/radio';
import { MatIconModule } from '@angular/material/icon';
import { ChangesetMergeStatus, STATUS_LABELS, EDITABLE_STATUSES } from '../../models/changeset.model';

@Component({
  selector: 'app-batch-dialog',
  standalone: true,
  imports: [
    FormsModule,
    MatDialogModule,
    MatButtonModule,
    MatRadioModule,
    MatIconModule
  ],
  template: `
    <h2 mat-dialog-title>批量处理变更集</h2>
    <mat-dialog-content>
      <p>已选择 {{ data.count }} 个变更集</p>
      <mat-radio-group [(ngModel)]="selectedStatus">
        @for (status of editableStatuses; track status) {
          <mat-radio-button [value]="status" class="radio-option">
            {{ statusLabels[status] }}
          </mat-radio-button>
        }
      </mat-radio-group>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button (click)="cancel()">取消</button>
      <button mat-raised-button color="primary" (click)="confirm()" [disabled]="selectedStatus === null">
        确认
      </button>
    </mat-dialog-actions>
  `,
  styles: [`
    .radio-option {
      display: block;
      margin: 8px 0;
    }
  `]
})
export class BatchDialogComponent {
  private dialogRef = inject(MatDialogRef<BatchDialogComponent>);
  data: { count: number } = inject(MAT_DIALOG_DATA);

  selectedStatus: ChangesetMergeStatus | null = null;
  editableStatuses = EDITABLE_STATUSES;
  statusLabels = STATUS_LABELS;

  cancel(): void {
    this.dialogRef.close();
  }

  confirm(): void {
    this.dialogRef.close(this.selectedStatus);
  }
}
