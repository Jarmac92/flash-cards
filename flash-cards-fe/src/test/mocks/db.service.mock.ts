export function createMockDbService() {
    return {
        get: vi.fn(),
        getAll: vi.fn(),
        add: vi.fn(),
        bulkAdd: vi.fn(),
        put: vi.fn(),
        bulkPut: vi.fn(),
        delete: vi.fn(),
        bulkDelete: vi.fn(),
        transaction: vi.fn()
    }
}