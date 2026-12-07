import { TestBed } from '@angular/core/testing';

import { ToastService } from './toast.service';
import { MatSnackBar } from '@angular/material/snack-bar';

describe('Toast', () => {
  let service: ToastService;
  let snackBar: {
    open: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    snackBar = {
      open: vi.fn(),
    };

    TestBed.configureTestingModule({
      providers: [
        ToastService,
        {
          provide: MatSnackBar,
          useValue: snackBar,
        },
      ],
    });
    service = TestBed.inject(ToastService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should display an error toast', () => {
    service.error('Something went wrong.');

    expect(snackBar.open).toHaveBeenCalledWith('Something went wrong.', 'Close', {
      duration: 5000,
      horizontalPosition: 'center',
      verticalPosition: 'top'
    });
  });

  it('should display a success toast', () => {
    service.success('Card added!');

    expect(snackBar.open).toHaveBeenCalledWith('Card added!', 'Close', {
      duration: 3000,
      horizontalPosition: 'center',
      verticalPosition: 'top'
    });
  });
});
