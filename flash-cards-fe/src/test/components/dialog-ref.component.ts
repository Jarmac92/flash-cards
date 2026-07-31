import { of } from "rxjs";

export function createDialogRef(result: unknown) {
  return {
    afterClosed: vi.fn(() => of(result)),
    close: vi.fn(),
  };
}