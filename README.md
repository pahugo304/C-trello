# TaskBoard

Gestionnaire de tâches collaboratif inspiré de Trello, développé en ASP.NET Core 8 avec Entity Framework Core, MariaDB/MySQL, JWT, Swagger et SignalR.

## Fonctionnalités incluses

- Authentification JWT : register, login, access token, refresh token stocké en base
- Workspaces : CRUD utilisateur connecté
- Boards : création, lecture, modification, suppression dans un workspace
- Lists : colonnes d'un board, CRUD et réorganisation par position
- Cards : création, lecture, modification, suppression, déplacement entre lists avec persistance de position
- Détail de carte : description, date d'échéance, commentaires, labels, assignations
- SignalR : notifications temps réel sur création/modification/déplacement/suppression
- Swagger/OpenAPI avec bouton Authorize JWT
- Frontend minimal en HTML/CSS/JavaScript dans `wwwroot/index.html`

## Prérequis

- .NET SDK 8+
- MariaDB ou MySQL
- dotnet-ef installé :

```bash
dotnet tool install --global dotnet-ef
```

## Configuration DB

Créer une base :

```sql
CREATE DATABASE taskboard CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

Dans `TaskBoard.API/appsettings.json`, modifier la connection string si besoin :

```json
"DefaultConnection": "server=localhost;database=taskboard;user=root;password=root;"
```

## Installation et lancement

```bash
cd TaskBoard.API
dotnet restore
dotnet ef database update
dotnet run
```

Swagger :

```text
http://localhost:5158/swagger
```

Frontend minimal :

```text
http://localhost:5158/
```

## Test rapide via Swagger

1. `POST /api/Auth/register`
2. Copier `accessToken`
3. Cliquer sur Authorize et entrer : `Bearer <token>`
4. Créer un workspace : `POST /api/Workspace`
5. Créer un board : `POST /api/workspaces/{workspaceId}/boards`
6. Créer des lists : `POST /api/boards/{boardId}/lists`
7. Créer des cards : `POST /api/lists/{listId}/cards`
8. Tester le déplacement : `PUT /api/cards/move`

## Architecture

```text
TaskBoard.API/
├── Controllers/    # endpoints HTTP
├── Services/       # logique applicative
├── Models/
│   ├── DTOs/       # objets d'entrée/sortie API
│   └── Entities/   # entités EF Core
├── Data/           # AppDbContext
├── Hubs/           # SignalR BoardHub
├── Migrations/     # migrations EF Core
└── wwwroot/        # frontend minimal
```

## Modèle relationnel simplifié

```text
User 1--* Workspace(owner)
Workspace *--* User via WorkspaceMember
Workspace 1--* Board
Board 1--* TaskList
TaskList 1--* Card
Card 1--* Comment
Board 1--* Label
Card *--* Label via CardLabel
Card *--* User via CardAssignment
```

## Notes soutenance

Pour démontrer le temps réel, ouvrir deux navigateurs sur le frontend, se connecter avec le même compte, ouvrir le même board, puis créer/déplacer une carte. Les clients reçoivent les événements via SignalR.
