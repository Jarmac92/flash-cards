import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogActions, MatDialogClose, MatDialogContent, MatDialogTitle } from '@angular/material/dialog';

@Component({
  selector: 'app-warning-dialog',
  imports: [
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatButtonModule
  ],
  templateUrl: './warning-dialog.html',
  styleUrl: './warning-dialog.scss',
})
export class WarningDialog {
  data = inject<{
    question: string,
    title: string
  }>(MAT_DIALOG_DATA);
}
