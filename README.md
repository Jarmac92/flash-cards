# Flash Cards
Flash Cards is a flashcard application designed to support spaced-repetition studying and run on a local network. Users can create cards, organize them into decks and deck lists, and track their study progress.

The application is under active development. Features and data structures may change between versions.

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
- Typescript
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
- FluentAssertions
- Coverlet

### Development and Deployment
- Docker
- Docker Compose
- Prettier

## Roadmap for Future Development
1. User profiles
2. Authentication
3. Image and Markup support for cards
4. Deleted card/deck management and recovery
5. Light Mode
6. Study progress history
