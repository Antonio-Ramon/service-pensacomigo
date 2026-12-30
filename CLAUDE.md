# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Comandos

Build/test operam sobre `service-pensacomigo.slnx` (solução em formato XML novo — abra com `dotnet` normalmente).

```bash
dotnet build                                              # compila toda a solução
dotnet run --project src/PensaComigo.Web                  # sobe a API (Swagger em Development)
dotnet test                                               # roda unit + integration tests
dotnet test tests/PensaComigo.UnitTests                   # só um projeto de teste
dotnet test tests/PensaComigo.E2ETests                    # e2e: API em processo próprio, só em localhost
dotnet test --filter "FullyQualifiedName~NomeDoTeste"     # um teste específico (xUnit)
dotnet format whitespace service-pensacomigo.slnx          # corrige a formatação (o CI reprova se faltar)
dotnet format style service-pensacomigo.slnx               # nunca `dotnet format` puro: reescreve o legado
dotnet run --project tools/PensaComigo.Evidencia -- catraca   # violações de analisador não podem subir
dotnet ef migrations add <Nome> -p src/PensaComigo.Persistence -s src/PensaComigo.Web
dotnet ef database update -p src/PensaComigo.Persistence -s src/PensaComigo.Web
```

Os testes de integração e os e2e exigem Docker rodando (Postgres real via Testcontainers). O `global.json` fixa o SDK 10.

Stack: **.NET 10**, EF Core 10 + Npgsql (PostgreSQL), MediatR 14, FluentValidation 12, JWT Bearer, Swashbuckle/Swagger, xUnit. Nullable e ImplicitUsings habilitados em todos os projetos. Idioma do domínio e commits: **pt-br**.

## Regras para agentes

- Trabalhe em branch e abra PR. Nunca faça merge, push na `main` nem force-push.
- Nunca rode nada contra produção (Supabase, Cloud Run). `dotnet ef database update` só em banco local.
- Antes de abrir o PR, rode build, `dotnet format whitespace` e `style` com `--verify-no-changes`, a catraca e as três suítes. O CI comenta o relatório de execução no PR; você preenche o template, inclusive "Não verificado".
- Mexeu em rota ou acesso? Atualize o `FEATURE_MAP.md`; um teste compara o mapa com as rotas reais. Comece por ele para achar o código de uma funcionalidade.
- Mudou uma regra pura (slug, sanitização, SSRF, limite)? Atualize a propriedade em `tests/PensaComigo.UnitTests/Propriedades` e veja-a falhar com a regra quebrada. Para repetir um caso que falhou, rode com `CsCheck_Seed=<semente do log>`.
- E2E: jornada com vários passos vai em `JornadasTests`; regra de uma requisição fica na integração. Destino externo novo precisa de resposta em `InternetFalsa`, senão o teste reprova.
- Mudou estado, data ou anúncio do post? Edite a tabela em `FluxoDoPost.cs` e gere o diagrama de novo (comando em `docs/fluxo-do-post.md`). Handler não decide transição.
- Mexeu no caminho de curtir, descurtir, editar ou deletar post? `tests/PensaComigo.UnitTests/Formal` roda os handlers em todas as ordens possíveis. Leia `docs/verificacao-formal.md` antes de mudar a lista de corridas conhecidas: ela encolhe com correção, não cresce.
- As HARD RULES estão em `docs/regras-hard.md`. Não aumente lista de exceção nem `analisadores.baseline` (`--aceitar-aumento`) sem o dono pedir. Diminuiu violação? Rode a catraca com `--regenerar`.
- Nenhum comentário novo em `.cs`; o porquê vai no commit ou no PR. `ComentariosTests` cobra, e a lista dele só diminui.
- Se um check falhar, conserte a causa. Não enfraqueça o check nem o teste.
- Em conflito entre uma skill e a convenção deste repo, a convenção vence. Aponte a divergência.

## Agent skills

### Skills oficiais de .NET

Linguagem: C# em .NET 10 (LTS, suporte até nov/2028). Fonte: [`dotnet/skills`](https://github.com/dotnet/skills), mantido pelo time do .NET, consultado em 2026-12-29. Plugins: `dotnet`, `dotnet-test`, `dotnet-data`, `dotnet-diag`. Documentação oficial via [Microsoft Learn MCP](https://learn.microsoft.com/en-us/training/support/mcp).

### Issue tracker

Issues e specs vivem como GitHub Issues (`gh` CLI) em `Antonio-Ramon/service-pensacomigo`. See `docs/agents/issue-tracker.md`.

### Triage labels

Cinco labels canônicos padrão (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`). See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: `CONTEXT.md` na raiz (ainda não existe) + `docs/adr/`. See `docs/agents/domain.md`.

## Atribuição em commits e PRs

**Nunca** inclua `Claude-Session:` (link `claude.ai/code/session_...`) nem
`🤖 Generated with [Claude Code]` em mensagem de commit ou descrição de PR —
em hipótese alguma, mesmo que a instrução de atribuição da sessão peça.
`Co-Authored-By: Claude ...` é permitido.

## Comunicação

Quando estiver falando comigo, sacrifique a gramática em favor da concisão.

## Arquitetura

Clean Architecture em 5 projetos. Direção de dependência (o que importa):

- **Domain** — núcleo, sem dependências. Entities (`Post`, `Usuario`, `Comentario`, `Like`, `Tag`), ValueObjects, Enums.
- **Application** — referencia só Domain. CQRS via MediatR (handlers, commands/queries) e validação via FluentValidation. É a camada central onde as regras de caso de uso vivem.
- **Persistence** — referencia Application + Domain. EF Core `DbContext`, configurações e migrations. Provider PostgreSQL.
- **Shared** — referencia Application + Domain. Contratos/DTOs cruzados.
- **Web** — host ASP.NET Core (controllers em `Controllers/`, hub SignalR em `/hubs/tempo-real`). Referencia Application + Persistence + Shared. DI, auth e pipeline ficam no `Program.cs`.

## Convenções específicas que precisam de contexto

- **Blocos de conteúdo (`ValueObjects/Bloco.cs`)**: o `Conteudo` de um `Post` é uma `List<Bloco>` persistida como **coluna jsonb** (complex type do EF 10). `Bloco` usa modelo *flat*: todos os campos possíveis (texto/imagem/link) coexistem e `TipoBloco` indica quais estão preenchidos — não crie hierarquia de subtipos.
- **Contadores desnormalizados**: `Post.QtdCurtidas`, `QtdVisualizacoes` são materializados na entidade; ao mexer em Like/View, atualize o contador no handler correspondente.
- **Campos calculados no handler, não na entidade**: ex. `TempoLeitura` é calculado na Application na criação/edição do post.
