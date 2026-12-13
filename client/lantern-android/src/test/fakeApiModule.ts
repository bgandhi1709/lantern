export const { ApiError } = jest.requireActual('../shared/api/ApiError');
export const api = {
  get: jest.fn().mockResolvedValue({}),
  post: jest.fn(),
  put: jest.fn(),
  delete: jest.fn(),
  source: jest.fn(async (path: string) => ({
    uri: `https://api.test${path}`,
    headers: { Authorization: 'Bearer test-token' },
  })),
};
