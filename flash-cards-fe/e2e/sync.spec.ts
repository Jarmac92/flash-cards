import { APIRequestContext, expect, test, Page } from '@playwright/test';

const API_URL = 'http://localhost:5000';

type TestCard = {
  id: string;
  name: string;
  createdAt: string;
  updatedAt: string;
  deletedAt: string | null;
  version: number;
};

function createTestCard(id: string, name: string, version: number): TestCard {
  const now = new Date().toISOString();

  return {
    id,
    name,
    createdAt: now,
    updatedAt: now,
    deletedAt: null,
    version,
  };
}

function createTestBlocks(cardId: string) {
  return [
    {
      id: crypto.randomUUID(),
      cardId: cardId,
      side: 'Front',
      type: 'Text',
      textValue: "I'm the front",
    },
    {
      id: crypto.randomUUID(),
      cardId: cardId,
      side: 'Back',
      type: 'Text',
      textValue: "I'm the back",
    },
  ];
}

async function addServerCard(request: APIRequestContext, card: TestCard): Promise<void> {
  const response = await request.post(`/api/card/create`, {
    data: {
      card,
      blocks: createTestBlocks(card.id),
      deckCards: [],
    },
  });

  expect(response.ok()).toBeTruthy();
}

async function updateServerCard(request: APIRequestContext, card: TestCard): Promise<TestCard> {
  const serverCard: TestCard = {
    ...card,
    name: 'Server Card',
    version: card.version + 1,
    updatedAt: new Date().toISOString(),
  };

  const response = await request.patch(`${API_URL}/test-update-card`, {
    data: {
      card: serverCard,
      blocks: [],
      deckCards: [],
    },
  });

  expect(response.ok()).toBeTruthy();

  return serverCard;
}

async function seedAndLoadCard(
  page: Page,
  request: APIRequestContext,
  card: TestCard,
): Promise<void> {
  await addServerCard(request, card);

  await page.goto('/sync');

  await fullRefresh(page);

  await page.goto('/cards');

  await expect(
    page.getByText(card.name, {
      exact: true,
    }),
  ).toBeVisible();
}

async function createCardConflict(page: Page, request: APIRequestContext): Promise<TestCard> {
  const card = createTestCard(crypto.randomUUID(), 'Seeded Card', 1);

  await seedAndLoadCard(page, request, card);

  await updateServerCard(request, card);

  await editCardName(page, 'Seeded Card', 'Local Card');

  return card;
}

async function editCardName(page: Page, currentName: string, newName: string): Promise<void> {
  const row = page.getByRole('row').filter({
    has: page.getByText(currentName, {
      exact: true,
    }),
  });

  await row
    .getByRole('button', {
      name: 'Edit',
      exact: true,
    })
    .click();

  const dialog = page.getByRole('dialog');

  await dialog.getByTestId('card-name').fill(newName);
  await dialog.getByTestId('front-text').fill('Edited front');
  await dialog.getByTestId('back-text').fill('Edited back');

  await dialog.getByRole('button', { name: 'Save' }).click();

  await expect(dialog).not.toBeVisible();
}

function getQueueRow(page: Page, name: string) {
  return page.getByRole('row').filter({
    has: page.getByText(name, {
      exact: true,
    }),
  });
}

async function fullRefresh(page: Page): Promise<void> {
  const button = page.getByRole('button', {
    name: 'Full Refresh',
  });

  await expect(button).toBeEnabled();

  await button.click();

  await expect(
    page.getByRole('button', {
      name: 'Full Refresh',
    }),
  ).toBeEnabled();
}

test.describe('Sync', () => {
  test.beforeEach(async ({ page, request }) => {
    const response = await request.post(`${API_URL}/test-reset`);

    expect(response.ok()).toBeTruthy();
  });

  test('full refresh loads server changes', async ({ page, request }) => {
    const card = createTestCard(crypto.randomUUID(), 'Server Card', 1);

    await addServerCard(request, card);

    await page.goto('/sync');

    await fullRefresh(page);

    await expect(
      page.getByText('Sync queue is empty', {
        exact: true,
      }),
    ).toBeVisible();

    await page.goto('/cards');

    await expect(
      page.getByText('Server Card', {
        exact: true,
      }),
    ).toBeVisible();
  });

  test('conflict displays local/server values', async ({ page, request }) => {
    await createCardConflict(page, request);

    await page.goto('/sync');

    const row = getQueueRow(page, 'Local Card');

    await expect(row).toContainText('Conflict');

    await row
      .getByRole('button', {
        name: 'Resolve',
      })
      .click();

    const dialog = page.getByRole('dialog');

    await expect(
      dialog.getByRole('heading', {
        name: 'Resolve Conflict',
      }),
    ).toBeVisible();

    await expect(
      dialog.getByText('Local', {
        exact: true,
      }),
    ).toBeVisible();

    await expect(
      dialog.getByText('Server', {
        exact: true,
      }),
    ).toBeVisible();

    const nameRow = dialog.locator('.comparison-row').filter({ hasText: 'Name' });

    await expect(nameRow.getByText('Local Card', { exact: true })).toBeVisible();
    await expect(nameRow.getByText('Server Card', { exact: true })).toBeVisible();
  });

  test('resolve conflict using server', async ({ page, request }) => {
    await createCardConflict(page, request);

    await page.goto('/sync');

    const row = getQueueRow(page, 'Local Card');

    await row
      .getByRole('button', {
        name: 'Resolve',
      })
      .click();

    const dialog = page.getByRole('dialog');

    await dialog
      .getByRole('radio', {
        name: 'Keep server',
      })
      .check();

    await dialog
      .getByRole('button', {
        name: 'Ok',
        exact: true,
      })
      .click();

    await expect(dialog).not.toBeVisible();

    await expect(
      page.getByText('Sync queue is empty', {
        exact: true,
      }),
    ).toBeVisible();

    await page.goto('/cards');

    await expect(
      page.getByText('Server Card', {
        exact: true,
      }),
    ).toBeVisible();

    await expect(
      page.getByText('Local Card', {
        exact: true,
      }),
    ).not.toBeVisible();
  });

  test('resolve conflict using local', async ({ page, request }) => {
    await page.clock.install();

    await createCardConflict(page, request);

    await page.goto('/sync');

    const row = getQueueRow(page, 'Local Card');

    await row
      .getByRole('button', {
        name: 'Resolve',
      })
      .click();

    const dialog = page.getByRole('dialog');

    await dialog
      .getByRole('radio', {
        name: 'Keep local',
      })
      .check();

    await dialog
      .getByRole('button', {
        name: 'Ok',
        exact: true,
      })
      .click();

    await expect(dialog).not.toBeVisible();

    await expect(row).toBeVisible();
    await expect(row).toContainText('Pending');

    await page.clock.runFor(60_001);

    await expect(row).toHaveCount(0);

    await expect(
      page.getByText('Sync queue is empty', {
        exact: true,
      }),
    ).toBeVisible();

    await page.goto('/cards');

    await expect(
      page.getByText('Local Card', {
        exact: true,
      }),
    ).toBeVisible();

    await expect(
      page.getByText('Server Card', {
        exact: true,
      }),
    ).not.toBeVisible();
  });

  test('restore local version', async ({ page, request }) => {
    await page.clock.install();

    const card = createTestCard(crypto.randomUUID(), 'Seeded Card', 1);

    await seedAndLoadCard(page, request, card);

    const deletedAt = new Date().toISOString();

    const deleteResponse = await request.patch(`${API_URL}/test-update-card`, {
      data: {
        card: {
          ...card,
          version: 2,
          updatedAt: deletedAt,
          deletedAt,
        },
        blocks: [],
        deckCards: [],
      },
    });

    expect(deleteResponse.ok()).toBeTruthy();

    await editCardName(page, 'Seeded Card', 'Local Card');

    await page.clock.runFor(60_001);

    await page.goto('/sync');

    const row = getQueueRow(page, 'Local Card');

    await expect(row).toContainText('Conflict');

    await row
      .getByRole('button', {
        name: 'Resolve',
      })
      .click();

    const dialog = page.getByRole('dialog');

    await dialog
      .getByRole('radio', {
        name: 'Keep local',
      })
      .check();

    await dialog
      .getByRole('button', {
        name: 'Ok',
        exact: true,
      })
      .click();

    await expect(dialog).not.toBeVisible();

    await expect(row).toBeVisible();
    await expect(row).toContainText('Pending');

    await page.clock.runFor(60_001);

    await expect(page.getByText('Sync queue is empty')).toBeVisible();

    await page.goto('/cards');

    await expect(
      page.getByText('Local Card', {
        exact: true,
      }),
    ).toBeVisible();
  });

  test('cancel conflict resolution leaves conflict in queue', async ({ page, request }) => {
    await createCardConflict(page, request);

    await page.goto('/sync');

    const row = getQueueRow(page, 'Local Card');

    await row
      .getByRole('button', {
        name: 'Resolve',
      })
      .click();

    const dialog = page.getByRole('dialog');

    await dialog
      .getByRole('button', {
        name: 'Cancel',
        exact: true,
      })
      .click();

    await expect(dialog).not.toBeVisible();

    await expect(getQueueRow(page, 'Local Card')).toContainText('Conflict');
  });

  test('removes item from sync queue', async ({ page, request }) => {
    await createCardConflict(page, request);

    await page.goto('/sync');

    const row = getQueueRow(page, 'Local Card');

    await expect(row).toBeVisible();

    await row
      .getByRole('button', {
        name: 'Remove from sync queue',
      })
      .click();

    const dialog = page.getByRole('dialog');

    await expect(dialog).toBeVisible();

    await dialog
      .getByRole('button', {
        name: 'Ok',
        exact: true,
      })
      .click();

    await expect(row).not.toBeVisible();

    await expect(
      page.getByText('Sync queue is empty', {
        exact: true,
      }),
    ).toBeVisible();
  });

  test('cancel remove leaves item in sync queue', async ({ page, request }) => {
    await createCardConflict(page, request);

    await page.goto('/sync');

    const row = getQueueRow(page, 'Local Card');

    await row
      .getByRole('button', {
        name: 'Remove from sync queue',
      })
      .click();

    const dialog = page.getByRole('dialog');

    await dialog
      .getByRole('button', {
        name: 'No',
        exact: true,
      })
      .click();

    await expect(row).toBeVisible();

    await expect(row).toContainText('Conflict');
  });
});
