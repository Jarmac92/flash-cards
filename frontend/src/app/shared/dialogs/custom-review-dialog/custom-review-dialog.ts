import { Component, inject, signal } from '@angular/core';
import { form, FormField, max, min, required } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import {
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ReviewInterval } from '../../../features/card-progress/models';

interface CustomReview {
  interval: number;
  intervalUnit: 'Days' | 'Hours' | 'Minutes';
}

@Component({
  selector: 'app-custom-review-dialog',
  imports: [
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatButtonModule,
    MatInputModule,
    FormField,
    MatFormFieldModule,
    MatSelectModule,
  ],
  templateUrl: './custom-review-dialog.html',
  styleUrl: './custom-review-dialog.scss',
})
export class CustomReviewDialog {
  private readonly dialogRef = inject(MatDialogRef);

  reviewModel = signal<CustomReview>({
    interval: 1,
    intervalUnit: 'Minutes',
  });

  reviewForm = form(this.reviewModel, (schemaPath) => {
    required(schemaPath.interval, { message: 'Interval is required.' });
    min(schemaPath.interval, 1, { message: 'Interval must be greater than 0.' });
    max(schemaPath.interval, 10000, {message: 'Interval must be less than 10000.'});
    required(schemaPath.intervalUnit, { message: 'Interval unit is required.' });
  });

  save(): void {
    const form = this.reviewForm();
    form.markAsTouched();

    if (form.invalid()) {
      return;
    }

    const data = this.reviewModel();
    const reviewInterval: ReviewInterval = {
      interval: data.interval,
      intervalUnit: data.intervalUnit,
    };

    this.dialogRef.close(reviewInterval);
  }
}
