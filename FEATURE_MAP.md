# Mapa de funcionalidades

O que a API oferece, quem pode chamar e onde está o código. O `id` é o vocabulário comum: use em issue, PR e conversa com agente.

`MapaDeFuncionalidadesTests` confere este arquivo contra as rotas reais da aplicação. Rota nova, removida ou com acesso diferente reprova o CI.

## Funcionalidades

| id | O que faz | Código | Testes |
|---|---|---|---|
| `auth` | Login com Google, sessão e logout | `src/PensaComigo.Application/Auth`, `src/PensaComigo.Web/Auth`, `src/PensaComigo.Web/Controllers/AuthController.cs` | `AuthFluxoTests` |
| `autores` | Lista pública de autores | `src/PensaComigo.Application/Autores`, `src/PensaComigo.Web/Controllers/AutoresController.cs` | `AutoresTests` |
| `comentarios` | Comentar sem conta, listar e moderar | `src/PensaComigo.Application/Comentarios`, `src/PensaComigo.Web/Controllers/ComentariosController.cs` | `ComentariosTests`, `LimiteDeComentariosPropriedadesTests`, `JornadasTests` |
| `curtidas` | Curtir e descurtir sem conta | `src/PensaComigo.Application/Curtidas`, `src/PensaComigo.Web/Visitantes`, `src/PensaComigo.Web/Controllers/CurtidasController.cs` | `CurtidasTests`, `JornadasTests` |
| `etapas` | Catálogo público da trilha de leitura | `src/PensaComigo.Application/Etapas`, `src/PensaComigo.Web/Controllers/EtapasController.cs` | `EditorTests` |
| `imagens` | Upload de imagem | `src/PensaComigo.Application/Imagens`, `src/PensaComigo.Web/Storage`, `src/PensaComigo.Web/Controllers/ImagensController.cs` | `ImagensTests` |
| `links` | Prévia de link externo | `src/PensaComigo.Application/Links`, `src/PensaComigo.Web/Links`, `src/PensaComigo.Web/Controllers/LinksController.cs` | `BuscadorPaginaExternaTests`, `ExtratorOpenGraphTests`, `GuardaSsrfTests`, `GuardaSsrfPropriedadesTests`, `JornadasTests` |
| `posts` | Feed, leitura e edição de posts | `src/PensaComigo.Application/Posts`, `src/PensaComigo.Web/Controllers/PostsController.cs` | `PostsTests`, `EditorTests`, `JornadasTests` |
| `tags` | Listar, criar e apagar tags | `src/PensaComigo.Application/Tags`, `src/PensaComigo.Web/Controllers/TagsController.cs` | `TagsTests` |
| `tempo-real` | Avisos ao vivo por SignalR | `src/PensaComigo.Web/Realtime` | `EventoDeCurtidaTests`, `EventoDePostTests`, `JornadasTests` |
| `usuarios` | Perfil de quem está logado | `src/PensaComigo.Application/Usuarios`, `src/PensaComigo.Web/Controllers/UsuariosController.cs` | `UsuariosTests` |

## Rotas

Acesso: `público` (sem token), `logado` (autor cadastrado) ou `admin` (claim `is_admin`).

| id | Método | Rota | Acesso |
|---|---|---|---|
| `auth` | POST | `/api/v1/auth/login` | público |
| `auth` | GET | `/api/v1/auth/google/iniciar` | público |
| `auth` | GET | `/api/v1/auth/google/callback` | público |
| `auth` | POST | `/api/v1/auth/logout` | público |
| `autores` | GET | `/api/v1/autores` | público |
| `comentarios` | POST | `/api/v1/posts/{postId:guid}/comentarios` | público |
| `comentarios` | GET | `/api/v1/posts/{postId:guid}/comentarios` | público |
| `comentarios` | PATCH | `/api/v1/posts/{postId:guid}/comentarios/{id:guid}/ocultar` | admin |
| `comentarios` | PATCH | `/api/v1/posts/{postId:guid}/comentarios/{id:guid}/reexibir` | admin |
| `comentarios` | DELETE | `/api/v1/posts/{postId:guid}/comentarios/{id:guid}` | admin |
| `curtidas` | POST | `/api/v1/posts/{postId:guid}/curtidas` | público |
| `curtidas` | DELETE | `/api/v1/posts/{postId:guid}/curtidas` | público |
| `etapas` | GET | `/api/v1/etapas` | público |
| `imagens` | POST | `/api/v1/imagens` | logado |
| `links` | GET | `/api/v1/links/preview` | logado |
| `posts` | GET | `/api/v1/posts` | público |
| `posts` | GET | `/api/v1/posts/{slug}` | público |
| `posts` | GET | `/api/v1/posts/id/{id:guid}` | logado |
| `posts` | POST | `/api/v1/posts` | logado |
| `posts` | PUT | `/api/v1/posts/{id:guid}` | logado |
| `posts` | DELETE | `/api/v1/posts/{id:guid}` | logado |
| `tags` | GET | `/api/v1/tags` | público |
| `tags` | POST | `/api/v1/tags` | logado |
| `tags` | DELETE | `/api/v1/tags/{id:guid}` | logado |
| `tempo-real` | HUB | `/hubs/tempo-real` | público |
| `usuarios` | GET | `/api/v1/usuarios/me` | logado |

## Ao mudar uma rota

1. Declare o acesso no código com `[Authorize]`, `[Authorize(Policy = "Admin")]` ou `[AllowAnonymous]`. Sem declaração, o teste reprova.
2. Não ponha `[AllowAnonymous]` no controller que também tem rota protegida: ele anula o `[Authorize]` das ações.
3. Atualize a tabela de rotas.
4. Rode `dotnet test tests/PensaComigo.IntegrationTests --filter "FullyQualifiedName~MapaDeFuncionalidades"`.

`JornadasTests` é a prova ponta a ponta: a API em processo próprio, por HTTP e WebSocket. Não cobre `auth`, `autores`, `etapas`, `imagens`, `tags` nem `usuarios`; o login real com o Google não tem prova automática.

Achado conhecido: `/links/preview` responde 500, e não 422, quando o site recusa a conexão.

Fora do mapa: Swagger e arquivos de `wwwroot`, que são públicos e servidos por middleware, não por rota.
