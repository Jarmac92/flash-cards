import { expect, Page } from '@playwright/test';

export async function saveCardDialog(
  page: Page,
  {
    name,
    front,
    back,
    decks = [],
  }: {
    name: string;
    front: string;
    back: string;
    decks?: string[];
  },
) {
  const dialog = page.getByRole('dialog');

  await dialog.getByTestId('card-name').fill(name);
  await dialog.getByTestId('front-text').fill(front);
  await dialog.getByTestId('back-text').fill(back);

  if (decks.length) {
    await dialog.getByTestId('deck-select').click();

    for (const deck of decks) {
      await page.getByRole('option', { name: deck, exact: true }).click();
    }

    await page.keyboard.press('Escape');
  }

  await dialog.getByRole('button', { name: 'Save' }).click();

  await expect(dialog).not.toBeVisible();
}

export async function createCard(
  page: Page,
  name: string,
  front = 'Front text',
  back = 'Back text',
  decks: string[] = [],
) {
  await page.getByRole('button', { name: 'Add', exact: true }).click();

  await saveCardDialog(page, {
    name,
    front,
    back,
    decks,
  });

  const row = page.getByRole('row').filter({
    hasText: name,
  });

  await expect(row).toBeVisible();
}
