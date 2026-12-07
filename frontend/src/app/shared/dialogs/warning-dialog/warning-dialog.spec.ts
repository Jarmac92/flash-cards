import { ComponentFixture, TestBed } from '@angular/core/testing';

import { WarningDialog } from './warning-dialog';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { MatButtonHarness } from '@angular/material/button/testing';

describe('WarningDialog', () => {
  let component: WarningDialog;
  let fixture: ComponentFixture<WarningDialog>;

  let dialogRef: { close: ReturnType<typeof vi.fn> };
  let dialogData: { question: string; title: string };

  async function setup() {
    dialogRef = {
      close: vi.fn(),
    };

    dialogData = {
      question: 'Is this a test?',
      title: 'Test',
    };

    await TestBed.configureTestingModule({
      imports: [WarningDialog],
      providers: [
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: MAT_DIALOG_DATA, useValue: dialogData },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(WarningDialog);
    component = fixture.componentInstance;
    fixture.detectChanges();

    return TestbedHarnessEnvironment.loader(fixture);
  }

  it('should create', async () => {
    await setup();

    expect(component).toBeTruthy();
  });

  it('displays the title and question', async () => {
    await setup();

    expect(fixture.nativeElement.textContent).toContain('Test');
    expect(fixture.nativeElement.textContent).toContain('Is this a test?');
  });

  it('closes with no value when No is clicked', async () => {
    const loader = await setup();

    const noButton = await loader.getHarness(MatButtonHarness.with({ text: /no/i }));

    await noButton.click();

    expect(dialogRef.close).toHaveBeenCalled();
  });

  it('closes with true when Ok is clicked', async () => {
    const loader = await setup();

    const okButton = await loader.getHarness(MatButtonHarness.with({ text: /ok/i }));

    await okButton.click();

    expect(dialogRef.close).toHaveBeenCalledWith(true);
  });
});
