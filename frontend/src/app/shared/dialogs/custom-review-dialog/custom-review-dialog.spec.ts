import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CustomReviewDialog } from './custom-review-dialog';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { MatButtonHarness } from '@angular/material/button/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { MatInputHarness } from '@angular/material/input/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { MatErrorHarness } from '@angular/material/form-field/testing';

describe('CustomReviewDialog', () => {
  let component: CustomReviewDialog;
  let fixture: ComponentFixture<CustomReviewDialog>;

  let dialogRef: { close: ReturnType<typeof vi.fn> };

  async function setup() {
    dialogRef = {
      close: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [CustomReviewDialog],
      providers: [{ provide: MatDialogRef, useValue: dialogRef }],
    }).compileComponents();

    fixture = TestBed.createComponent(CustomReviewDialog);
    component = fixture.componentInstance;
    fixture.detectChanges();

    return TestbedHarnessEnvironment.loader(fixture);
  }

  it('should create', async () => {
    await setup();

    expect(component).toBeTruthy();
  });

  it('closes with no value when No is clicked', async () => {
    const loader = await setup();

    const noButton = await loader.getHarness(MatButtonHarness.with({ text: /cancel/i }));

    await noButton.click();

    expect(dialogRef.close).toHaveBeenCalled();
  });

  it('closes with review interval when Ok is clicked with valid values', async () => {
    const loader = await setup();

    const intervalInput = await loader.getHarness(
      MatInputHarness.with({ selector: '[data-testid="review-input"]' }),
    );

    await intervalInput.setValue('5');

    const unitSelect = await loader.getHarness(
      MatSelectHarness.with({ selector: '[data-testid="review-select"]' }),
    );

    await unitSelect.clickOptions({ text: 'Days' });

    const okButton = await loader.getHarness(MatButtonHarness.with({ text: /ok/i }));

    await okButton.click();

    expect(dialogRef.close).toHaveBeenCalledWith({
      interval: 5,
      intervalUnit: 'Days',
    });
  });

  it('shows an error and does not close when interval is less than 1', async () => {
    const loader = await setup();

    const intervalInput = await loader.getHarness(
      MatInputHarness.with({ selector: '[data-testid="review-input"]' }),
    );

    await intervalInput.setValue('0');

    const okButton = await loader.getHarness(MatButtonHarness.with({ text: /ok/i }));

    await okButton.click();

    const error = await loader.getHarness(MatErrorHarness);

    expect(await error.getText()).toBe('Interval must be greater than 0.');
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
