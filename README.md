## TvShowTracker API

Stack: .NET 9, Minimal APIs, EF Core + SQLite, JWT, Swagger.

### Setup
- Requisitos: .NET SDK 9
- Restaurar pacotes: `dotnet restore`
- Build: `dotnet build`
- Executar: `dotnet run --project TvShowTracker.API`

### Executar
- API: `dotnet run --project TvShowTracker.API`
- Swagger: `http://localhost:5042/swagger`

### Autenticação
- Registro: `POST /auth/register` (email, password)
- Login: `POST /auth/login` retorna `access_token` (Bearer)

### Endpoints
- `GET /shows` - lista shows com filtros e paginação
- `GET /shows/{id}` - detalhes do show
- `GET /shows/{id}/actors` - atores do show
- `POST /favorites/{showId}` - adicionar favorito
- `DELETE /favorites/{showId}` - remover favorito
- `GET /favorites` - listar favoritos

### Background Service
- Worker importa dados do Episodate automaticamente

### Abordagem
1. Criei entidades simples para shows, episódios, atores e usuários
2. Usei EF Core com SQLite para persistência
3. Separei interfaces no Core e implementações no Infrastructure
4. Implementei autenticação JWT para proteger favoritos
5. Adicionei filtros, ordenação e paginação nos endpoints
6. Criei um BackgroundService para importar dados do Episodate
7. Usei Minimal APIs para simplicidade

