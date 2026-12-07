import { of } from "rxjs";

export function createDialogRef<T>(result: T) {
  return {
    afterClosed: vi.fn(() => of(result)),
    close: vi.fn(),
  };
}