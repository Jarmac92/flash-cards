# Flash Cards

Flash Cards is a flashcard application designed to support spaced-repetition studying and run on a local network. Users can create cards, organize them into decks and deck lists, and track their study progress.

Flash Cards is currently in alpha development. Features and data structures may change between versions. The application is intended for use on trusted local networks.

## Prerequisites

- Docker Engine or Docker Desktop
- Docker Compose v2
- Git

## Installation

1. Clone the repository
```bash
git clone https://github.com/Jarmac92/flash-cards.git
```
2. Navigate to the project directory
```bash
cd flash-cards
```
3. Build and start the application
```bash
docker compose up -d --build
```
4. Open `http://localhost:8080` in your browser, or
   `http://<server-ip>:8080` from another device on the local network

### Stopping the Application:

`docker compose down`

### Resetting the Application:

Warning: Resetting removes Docker-managed volumes and any application data stored in them. Locally stored browser data is not cleared.
1. `docker compose down -v`
2. `docker compose up -d --build`

## Usage

- Create flash cards with front and back content
- Organize cards into decks and deck lists
- Study individual decks or deck lists
- Track review progress and card difficulty
- Synchronize across local devices

## Data Persistence

Flash Cards stores data in two locations:
1. Server: SQLite stores application data, persisted using Docker storage
2. Browser: IndexedDB stores local application data

When the server is available, changes made locally are synchronized with the server.

## Technologies

### Frontend

- Angular 21
- Angular Material
- TypeScript
- RxJS
- Dexie.js

### Backend

- .NET 10 / ASP.NET Core
- FreeMediator
- FluentValidation
- Entity Framework Core
- SQLite

### Testing

- Vitest
- Playwright
- Bruno
- Moq
- xUnit
- Coverlet

### Development and Deployment

- Docker
- Docker Compose
- Nginx
- Prettier

## Planned Features

1. User profiles
2. Enhanced offline support
3. Authentication
4. Image and markup support for cards
5. Deleted card/deck management and recovery
6. Light mode
7. Study progress history
8. Database import and export
9. Expanded study interface
10. Customizable user preferences

These features are subject to change and are not listed in order of implementation.

## Known Limitations

Flash Cards is currently in alpha development.

- Authentication and user profiles are not yet implemented.
- The application is intended for use on trusted local networks
  and should not be exposed directly to the public internet.
- Devices connected to the same application instance share
  application data.
- Offline functionality is currently limited.
- Database import and export through the application are not
  yet supported.
- Breaking changes to functionality and data structures may
  occur between releases.

## Security

For security considerations and vulnerability reporting
instructions, see [SECURITY.md](SECURITY.md).

## License

This project is licensed under the MIT License.
See [LICENSE](LICENSE) for details.

Third-party software licenses and attributions are
documented in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)
