export function createMockHttpService() {
    return {
        post: vi.fn(),
        get: vi.fn(),
        patch: vi.fn(),
        put: vi.fn(),
        delete: vi.fn(),
        request: vi.fn()
    }
}