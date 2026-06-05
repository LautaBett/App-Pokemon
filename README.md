# Pokemon Anil Progress Tracker

MVP para sincronizar el progreso de partidas locales de Pokemon Anil entre un grupo de amigos.

## Estructura

- `backend/`: API REST en Go preparada para MongoDB.
- `client/PokemonAnilTracker/`: cliente Windows WPF en .NET 8.
- `client/PokemonAnilTracker/Parser/parse_save.rb`: parser Ruby para archivos `Game.rxdata`.

## Backend

Variables de entorno:

- `PORT`: puerto HTTP, por defecto `8080`.
- `MONGODB_URI`: conexion MongoDB.
- `MONGODB_DATABASE`: nombre de la base, por defecto `pokemon_tracker`.
- `API_KEY`: opcional. Si se define, el cliente debe enviar `X-API-Key`.

Comandos:

```bash
cd backend
go mod tidy
go run ./cmd/api
```

Endpoints:

- `GET /health`
- `POST /api/progress`
- `GET /api/groups/{groupId}/progress`

## Cliente Windows

Requisitos:

- Windows 10/11
- .NET 8 SDK
- Ruby portable junto a la app, o Ruby instalado en el sistema

Compilacion:

```powershell
cd client\PokemonAnilTracker
dotnet build
dotnet run
```

El archivo `appsettings.json` permite configurar API, grupo, jugador, ruta del guardado y ruta de Ruby.

## Parser .rxdata

Primero usar modo inspeccion para entender la estructura real del save:

```bash
ruby client/PokemonAnilTracker/Parser/parse_save.rb /ruta/Game.rxdata
```

Luego ajustar los campos en `extract_progress` segun las clases y variables concretas del save de Pokemon Anil.

