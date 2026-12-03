export const environment = {
  production: true,
  // Production should proxy these same-origin paths to the API.
  apiBaseUrl: '/api/v1',
  signalRBaseUrl: '',
  pagination: { tasksPageSize: 12, projectsPageSize: 100 }
};
