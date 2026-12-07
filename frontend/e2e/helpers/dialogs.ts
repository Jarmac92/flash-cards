import { expect, Page } from "@playwright/test";

export async function confirmWarning(page: Page) {
  const dialog = page.getByRole('dialog');

  await expect(dialog).toBeVisible();

  await dialog.getByRole('button', { name: 'Ok', exact: true }).click();

  await expect(dialog).not.toBeVisible();
}
