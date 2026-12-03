# Authentication and live updates

## Refresh tokens

1. Register and login return a short-lived access token in JSON and a refresh token in an `HttpOnly` cookie.
2. The database stores only a SHA-256 hash of the refresh token.
3. Near access-token expiry, Angular calls `POST /api/v1/auth/refresh` with the cookie. The API revokes that token and returns a new access token and refresh cookie.
4. Each refresh token can be used once. Reuse revokes the account's active refresh sessions. Logout revokes the current token; password reset revokes all of the user's refresh tokens.

The access token stays in session storage for the current browser tab. The refresh token is not readable by Angular JavaScript.

## SignalR notifications

The Angular app connects to `/hubs/notifications` with its access token. The hub checks the user's project memberships and joins only those project groups.

- `NotificationReceived` is sent privately to the user for task assignments and status updates.
- `TaskChanged` is sent to the project's group after create, update, status change, or delete. The dashboard reloads its saved task data when it receives this small event.

The API still saves notifications and tasks in SQL first. SignalR only makes already-saved changes appear faster; normal REST endpoints remain the source of data.
