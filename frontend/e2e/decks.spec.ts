import { expect, test } from '@playwright/test';
import { createDeck, saveDeckDialog } from './helpers/decks';
import { confirmWarning } from './helpers/dialogs';

test.describe('Decks', () => {
  test.beforeEach(async ({ page, request }) => {
    const response = await request.post('http://localhost:5000/test-reset');

    expect(response.ok()).toBeTruthy();
    await page.goto('/decks');
  });

  test('creates a deck', async ({ page }) => {
    await page.getByRole('button', { name: 'Add', exact: true }).click();

    await saveDeckDialog(page, {
      name: 'Playwright Deck',
      description: 'Deck created by Playwright',
    });

    const row = page.getByRole('row').filter({
      hasText: 'Playwright Deck',
    });

    await expect(row).toBeVisible();

    await expect(
      page.getByRole('cell', {
        name: 'Playwright Deck',
        exact: true,
      }),
    ).toBeVisible();

    await expect(
      page.getByRole('cell', {
        name: 'Deck created by Playwright',
        exact: true,
      }),
    ).toBeVisible();
  });

  test('edits a deck', async ({ page }) => {
    await createDeck(page, 'Deck To Edit', 'Original description');

    const row = page.getByRole('row').filter({
      hasText: 'Deck To Edit',
    });

    await row.getByRole('button', { name: 'Edit', exact: true }).click();

    const dialog = page.getByRole('dialog');

    await expect(dialog.getByTestId('deck-name')).toHaveValue('Deck To Edit');

    await expect(dialog.getByTestId('deck-description')).toHaveValue('Original description');

    await dialog.getByTestId('deck-name').fill('Edited Deck');

    await dialog.getByTestId('deck-description').fill('Edited description');

    await dialog.getByRole('button', { name: 'Save' }).click();

    await expect(dialog).not.toBeVisible();

    await expect(
      page.getByRole('cell', {
        name: 'Edited Deck',
        exact: true,
      }),
    ).toBeVisible();

    await expect(
      page.getByRole('cell', {
        name: 'Deck To Edit',
      }),
    ).toHaveCount(0);

    await expect(
      page.getByRole('cell', {
        name: 'Edited description',
        exact: true,
      }),
    ).toBeVisible();
  });

  test('deletes a deck', async ({ page }) => {
    await createDeck(page, 'Deck To Delete');

    const row = page.getByRole('row').filter({
      hasText: 'Deck To Delete',
    });

    await row.getByRole('checkbox').check();

    const deleteButton = page.getByRole('button', {
      name: 'Delete',
      exact: true,
    });

    await expect(deleteButton).toBeEnabled();

    await deleteButton.click();

    await confirmWarning(page);

    await expect(
      page.getByRole('cell', {
        name: 'Deck To Delete',
      }),
    ).toHaveCount(0);
  });
});
