import { expect, Page } from "@playwright/test";

export async function saveDeckDialog(
  page: Page,
  {
    name,
    description,
  }: {
    name: string;
    description: string;
  },
) {
  const dialog = page.getByRole('dialog');

  await dialog.getByTestId('deck-name').fill(name);
  await dialog.getByTestId('deck-description').fill(description);

  await dialog.getByLabel('Deck Type').click();
  await page.getByRole('option', { name: 'Deck', exact: true }).click();

  await dialog.getByRole('button', { name: 'Save' }).click();

  await expect(dialog).not.toBeVisible();
}

export async function createDeck(page: Page, name: string, description = 'Deck description') {
  await page.getByRole('button', { name: 'Add', exact: true }).click();

  await saveDeckDialog(page, {
    name,
    description,
  });

  const row = page.getByRole('row').filter({
    hasText: name,
  });

  await expect(row).toBeVisible();
}