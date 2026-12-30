# HARD RULES: service-pensacomigo

Regra aqui é limite que a máquina cobra, não pedido. Lista de exceção é legado: **só diminui**. Aumentar uma lista é decisão do dono.

## Como a violação é barrada

1. **Não compila:** `.editorconfig` (analisadores em `error`).
2. **Reprova o CI:** testes em `tests/PensaComigo.UnitTests/Arquitetura/`, inclusive a direção das referências entre projetos.
3. **Não entra na `main`:** checks obrigatórios. **Ainda não ligado:** hoje um PR vermelho pode ser mergeado.

Quem edita o repo pode editar a regra. A proteção é a mudança aparecer no diff. Busca por texto pega descuido, não é prova.

## Arquitetura

Clean Architecture, CQRS com MediatR, uma pasta por caso de uso. Teste: `ArquiteturaTests`.

| Regra | Legado congelado |
|---|---|
| Dependência entre projetos aponta para dentro | `Persistence` e `Shared` referenciam camadas que não usam |
| Camadas internas só usam os pacotes listados | `Gridify` no `Domain` |
| `Domain` só usa `System` e a si mesmo | 3 interfaces usam `Gridify` |
| `Application` não conhece EF Core, Npgsql, ASP.NET, `Persistence` nem `Web` | nenhum |
| `Persistence` não conhece `Application` nem `Web` | nenhum |
| Só `Program.cs` conhece `Persistence` e EF Core no `Web` | `GlobalExceptionHandler` |
| `Web` não usa repositório, `IUnitOfWork` nem `DbContext` | nenhum |
| Uma fatia não importa outra (`Behaviors`, `Common`, `Messaging` e `Storage` são de todas) | `Posts` para `Tags` e `Etapas`; `Autores` para `Posts` |
| Só o pipeline grava no banco | contadores em `PostRepository`, fora da transação |
| Contador fora da transação não ganha novos usos | curtir, descurtir, abrir post |
| Entidade não ganha `set` público | 57 propriedades |
| Nenhum diagnóstico suprimido | nenhum |

**Alvo, ainda não é o estado:** entidades que só mudam por método próprio. O `CLAUDE.md` descreve o atual (POCO).

## Defeito conhecido e adiado

Descurtidas simultâneas do mesmo visitante zeram o contador (reproduzido: 0 com 2 curtidas reais). A rota é pública. Correção adiada por decisão do dono em 2026-12-29.

## Quanto está travado

Das 130 práticas, a máquina **pode** cobrar 36. **29 têm trava hoje.** Sem trava:

- `dn-A1`: congelar o contrato HTTP e o JSON de `Bloco`.
- `dn-A7`: propriedades comuns em `Directory.Build.props`.
- `dn-A10`: `.binlog` fora do git.
- `data-28`: `.http` aponta para rota existente.
- `diag-A9` (`CA1310`): 10 violações, uma em `src`.
- `test-R7`: zero testes executados reprova o CI.
- `test-R31`: asserção comentada (a busca ignora comentários).

`test-R8` é parcial: confere solução e CI, não a execução.

`CA1305`, `CA1852` e `SYSLIB1045` estão sem violações e são erro em todo o repo. As regras de desempenho (`CA1846`, `CA1851`, `CA1854`, `CA1861`) valem só fora de `tests/`.

Candidatas, ainda não avaliadas: `xunit.analyzers` (já vem com o `xunit`) no lugar de parte das buscas por texto, e `BannedApiAnalyzers` para relógio e APIs proibidas com checagem por tipo.

Mudança em arquivo de regra aparece com aviso no relatório do PR.

# Catálogo das práticas das skills oficiais

Retrato do levantamento sobre o commit `8e635cc`. Onde divergir de "Quanto está travado", vale a seção de cima.

Legenda: *Barrar já*: 0 violações, vira erro. *Catraca*: violações congeladas, a lista só diminui. *Só revisão*: máquina não decide sem acertar código correto. *Descartar*: não se aplica. `T`: teste que lê o fonte. `G`: busca por texto. `dn`, `data`, `diag`, `test`: plugin de origem; `CR`, `SK`, `TA`, `TR`, `TB`, `TE` abreviam arquivos do plugin.

Fonte: plugins de `dotnet/skills`. Os mecanismos são proposta nossa: os plugins não citam analisadores.

## Barrar já (30 práticas, 28 linhas)

| IDs | Regra | Fonte | Mecanismo | Violações hoje (comando) | Risco de falso positivo |
|---|---|---|---|---|---|
| dn-A1 | Preserve nomes externos (jsonb, JSON, configuração). | dn: refac, breaking/public-api | Teste novo: payload `Bloco`/enums gravado como literal; snapshot OpenAPI | 0 (não há teste com literal; o teste é a trava) | baixo |
| dn-A5, dn-A11 | Não suprima diagnóstico nem desligue analisador. | dn: refac/operation-catalog, breaking/public-api, msbuild/build-perf-diagnostics | T | 0: `G '#pragma warning disable\|NoWarn\|SuppressMessage\|#nullable disable\|RunAnalyzers' '*.cs' '*.csproj' '*.yml'` | baixo |
| dn-A8 | Não divirja a versão de um pacote entre projetos. | dn: msbuild/antipatterns | T lê os `.csproj` | 0: `git grep -h PackageReference -- '*.csproj'` | baixo |
| dn-A10 | Não versione `.binlog`. | dn: msbuild/binlog-generation | CI: `git ls-files '*.binlog'` vazio; incluir nos dois ignores | 0: o mesmo comando | baixo |
| dn-A12 | Sem `HintPath`, `Compile Include`, caminho absoluto ou target sem revisão. | dn: msbuild/antipatterns | T lê os `.csproj` | 0: `G 'HintPath\|<Target \|<Exec \|Compile Include\|[A-Z]:\\' '*.csproj'` | baixo |
| data-1 | Não habilite lazy loading. | data: EF | T | 0: `G 'UseLazyLoadingProxies\|EntityFrameworkCore\.Proxies' src` | baixo |
| data-2 | Não chame `EnsureCreated`; use migrations. | data: SCAF | T (só a chamada; seed no `Program.cs` fica em revisão) | 0: `G EnsureCreated src tests` | baixo |
| data-3 | SQL cru só interpolado. | data: EF | T proíbe `FromSqlRaw`, `ExecuteSqlRaw`, `SqlQueryRaw` | 0: `G 'SqlRaw\|SqlQueryRaw' src` | baixo |
| data-4 | Não sobreponha operações no mesmo `DbContext`. | data: EF | T proíbe `Task.WhenAll` em Persistence (static/singleton fica em revisão) | 0: `G 'Task\.WhenAll' src` | baixo |
| diag-A1 | Nunca bloqueie código assíncrono. | diag: CR, async-patterns | T por texto (CA1849 não cobre tudo) | 0: `G '\.Result\b\|\.Wait\(\)\|GetAwaiter\(\)\.GetResult' src tests tools` | médio: propriedade chamada `Result` |
| diag-A2 | Não use `async void`. | diag: async-patterns | T | 0: `G 'async void' src tests tools` | baixo |
| diag-A3 | Não crie `new HttpClient()` por chamada. | diag: CR, SK | T que ignora comentários, só em `src` | 0 reais: `G 'new HttpClient\(' src` acha 1 comentário | baixo |
| diag-A4 | Cacheie `JsonSerializerOptions`. | diag: CR | CA1869 = error | 0: build com a regra ligada | baixo |
| diag-A5 | Use `[GeneratedRegex]` em regex literal. | diag: CR, SK | SYSLIB1045 = error | 0 hoje (eram 7 em tests): build com a regra ligada | baixo |
| diag-A7 | Não dê `await` duas vezes no mesmo `ValueTask`. | diag: CR | CA2012 = error | 0: idem | baixo |
| diag-A8 | Sem `stackalloc` em laço. | diag: CR | CA2014 = error | 0: idem | baixo |
| diag-A10 | Use `TryGetValue`, não `ContainsKey` + indexador. | diag: CR | CA1854 = error | 0: idem | baixo |
| diag-B1 | Fatie com `AsSpan`, não `Substring`. | diag: CR | CA1846 = error | 0: idem | baixo |
| diag-B5 | Não enumere o mesmo `IEnumerable` duas vezes. | diag: CR | CA1851 = error | 0: build `latest-all` | médio: `IEnumerable` já materializado |
| diag-B21 | Sem `unsafe`. | diag: SK | T: sem `AllowUnsafeBlocks` nos `.csproj` | 0: `G 'AllowUnsafeBlocks\|\bunsafe\b' .` | baixo |
| test-R1 | Não sincronize teste com `Thread.Sleep` (`Task.Delay` em polling com prazo: revisão). | test: TA/test-code-changes, TR/anti-patterns | T | 0: `G 'Thread\.Sleep' tests` | baixo |
| test-R2 | Não pule teste para ficar verde. | test: TA | T proíbe `Skip=` (teste apagado fica em revisão) | 0: `G 'Skip *=' tests` | baixo |
| test-R4 | Sempre `await` em asserção assíncrona. | test: TA/test-code-changes, TR/anti-patterns | T | 0: `G '^\s*Assert\.Throws(Any)?Async' tests` | baixo |
| test-R5 | Não asserte `Exception` genérica. | test: TR/anti-patterns | T | 0: `G 'Throws(Async\|Any\|AnyAsync)?<(System\.)?Exception>' tests` | baixo |
| test-R6 | Sem `Console.Write` em teste. | test: TR/anti-patterns | T | 0: `G 'Console\.Write' tests` | baixo |
| test-R7 | Zero testes executados reprova o CI. | test: runner, TA | Passo no CI lê o total do TRX | não medido nos TRX; há 134 métodos de teste | baixo |
| test-R8 | Todo projeto de teste entra no `.slnx` e no `ci.yml`. | test: TA | T | 0: os 2 projetos estão nos dois | baixo |
| test-R30, test-R31 | Sem asserção trivial ou comentada. | test: TR/anti-patterns | T | 0: `G 'Assert\.True\(true\)\|//\s*Assert\.' tests` | baixo |

## Catraca (6 práticas)

| IDs | Regra | Fonte | Mecanismo | Violações hoje (comando) | Risco de falso positivo |
|---|---|---|---|---|---|
| diag-A9 | Informe `StringComparison` em comparação não linguística. | diag: CR | CA1310, ainda sem trava (não usar CA1307) | 10 (src 1, tests 5, tools 4): build `latest-all` | baixo: não dispara no predicado EF |
| dn-A7 | Declare propriedades comuns só em `Directory.Build.props`. | dn: msbuild/antipatterns | T com lista dos `.csproj` atuais | 8: `G '<TargetFramework>' '*.csproj'` | baixo |
| data-28 | Todo `.http` aponta para rota existente. | data: SCAF | T compara `.http` com as rotas, como o do `FEATURE_MAP` | 1 (`/weatherforecast/`): `grep GET src/PensaComigo.Web/PensaComigo.Web.http` | baixo |
| test-R3 | Sem estado estático mutável em teste. | test: TR/anti-patterns | T por reflexão, lista com os 2 campos | 2: `FakeGoogle.Email`, `StorageFake.UltimoContentType` | médio: cache estático legítimo |
| test-R29 | Não engula exceção em teste. | test: TR/anti-patterns | T: `catch` só em lista revisada | 1 válido: `G '\bcatch\b' tests` | médio: por isso há lista |
| test-R22 | Não leia o relógio ambiente em código novo. | test: TB | T: contagem em `src` não sobe; `TimeProvider` ou parâmetro | 9: `G 'DateTime(Offset)?\.(Utc)?Now' src` | médio: leitura na borda Web é correta |

## Só revisão (89 práticas, 36 linhas; linhas com vários IDs estão fundidas)

| IDs | Regra | Fonte | Mecanismo | Violações hoje (comando) | Risco de falso positivo |
|---|---|---|---|---|---|
| dn-A2 | Não use `null!`, cast, catch genérico ou fire-and-forget para esconder erro. | dn: expert | parcial: CA1031, diag-A2 | 16 `null!` (idioma EF), 2 `catch (Exception)`: `G '(null\|default)!' src` | alto |
| dn-A3 | Preserve assinatura, serialização, cancelamento e descarte. | dn: expert | parcial: CA2016, dn-A1 | não contado | - |
| dn-A4 | Não suba SDK, pacote ou analisador só para compilar; não edite gerado. | dn: expert | CI marca o PR, sem bloquear | 0 gerados `*.g.cs` | alto se bloquear |
| dn-A6, data-25 | Siga o padrão existente; não imponha estilo por gosto. | dn: refac/operation-catalog; data: SCAF | parcial: `dotnet format` (já no CI) | não contado | - |
| dn-A9 | `PrivateAssets="all"` em dependência só de build. | dn: msbuild/antipatterns, private-assets | - | 0 conhecidas | alto |
| dn-B1, dn-B3, dn-B4, dn-B10 | Refatore em passo separado, por binding, sem wrapper novo, confirmando a premissa. | dn: refac, breaking | template de PR | - | - |
| dn-B2 | Não altere teste para mascarar mudança. | dn: refac | CI destaca refactor que mexe em `tests/` | - | - |
| dn-B5, data-29, test-R25, test-R26 | Só diga "pronto" com comando, contagem e resultado. | dn: refac; data: SCAF; test: TA, runner | CI e template já cobrem parte | - | - |
| dn-B6, test-R27, test-R28 | Declare o não verificado; "pré-existente" só reproduzido na base. | dn: refac; test: TA | template "Não verificado" | - | - |
| dn-B7 | Em código gerado, altere o gerador. | dn: breaking/source-generation | - | - | - |
| dn-B8, test-R12, test-R24 | Correção tem teste durável, visto falhar antes. | dn: expert; test: TE/test-value-evidence, TA | template de PR | - | - |
| dn-B9 | Não traga gate de API pública de carona. | dn: breaking/public-api | - | - | - |
| dn-B11, data-23, data-24, diag-B22 | Meça antes de otimizar; não invente achado. | dn: msbuild/build-performance; data: EF; diag: agent optimizing-dotnet-performance | - | - | - |
| data-5 | Não aplique migration sem aprovação (banco local liberado). | data: EF | permissão do agente | não mensurável no código | - |
| data-6 | Pagine com ordem estável e única. | data: EF | teste de paginação após a correção | **defeito**: 2 de 3 ordens sem desempate: `G 'consulta\.OrderBy = ' src` | - |
| data-10 | Limite o tamanho da página. | data: EF | teste após a correção | **defeito**: 0 tetos em 3 listagens: `G PageSize src` | - |
| data-8, data-9, data-11, data-12, data-13 | Consulta: `AnyAsync`, filtrar no SQL, tracking e `Include` conscientes. | data: EF | - | 0 violações lidas; 3 `Include` a medir | alto se automatizar |
| data-14, data-15, data-18, data-19, data-20 | Índice, query compilada e parametrização só com evidência. | data: EF | - | 0 usos de `EF.Constant`/`Expression.Constant` | alto: uso justificado é correto |
| data-16 | `ExecuteUpdate`/`Delete` só em volume comprovado. | data: EF | - | 0 | - |
| data-26 | Sem pacote além do necessário. | data: SCAF | diff de `.csproj` | - | - |
| data-27 | Descreva cada endpoint no OpenAPI. | data: SCAF | teste do Swagger (futuro) | não medido | médio |
| data-30 | CRUD novo cobre entidades-pai. | data: SCAF | - | - | - |
| diag-A6 | Sem quantificador aninhado em regex. | diag: CR, SK | propriedade CsCheck com timeout | 0 (inspeção) | - |
| diag-B2, diag-B3, diag-B4, diag-B7, diag-B13, diag-B14, diag-B15, diag-B20 | Alocação, LINQ e strings: só em caminho quente. | diag: CR, SK, collections-and-linq, memory-and-strings, regex-patterns | - | 1 `new byte[8192]` | alto |
| diag-B6, diag-B11, diag-B12 | Source generator de JSON e coleções congeladas quando couber. | diag: CR, collections-and-linq, SK | - | 3 candidatos a `Frozen*` | alto |
| diag-B8, diag-B9, diag-B17 | Sem wrapper `Task.Run`; `ValueTask`/`useAsync` só se couber. | diag: async-patterns, SK, io-and-serialization | - | 0 `Task.Run` | alto |
| diag-B10 | Não exija `ConfigureAwait(false)` na aplicação. | diag: SK | CA2007 = none | 0: `G 'ConfigureAwait\(' src` | - |
| diag-B16, diag-B19 | Stream em download grande; `static readonly`. | diag: io-and-serialization | parcial: CA1835, CA1810 = error | 0 avisos | - |
| diag-B18 | Sele classes folha. | diag: structural-patterns | parcial: CA1852 (só não públicas) | 7 seladas de 101 classes em `src` | alto: há herança |
| diag-C1, diag-C2, diag-C3, diag-C4, diag-C5, diag-C6, diag-C7 | Regras de BenchmarkDotNet, se um dia houver. | diag: microbenchmarking/writing-benchmarks, microbenchmarking/SKILL, microbenchmarking/project-setup-and-running | - | 0 projetos | - |
| diag-C8, diag-C9, diag-C11, diag-C12 | Diagnóstico e dumps com alvo, segurança e LGPD; nunca em produção. | diag: dotnet-trace-collect/SKILL, dotnet-monitor, dump-collect/SKILL | - | - | - |
| test-R9 | Todo teste asserta algo. | test: TR/anti-patterns | - | 0 após inspeção | alto: 2 falsos positivos em 134 |
| test-R10, test-R11, test-R13, test-R32 | Asserte o valor exato, derivado do requisito. | test: TR/assertion-quality, TA, TR/anti-patterns, TE/test-value-evidence | mutation testing (futuro) | 4 `Assert.NotNull` a rever | alto |
| test-R14, test-R15, test-R16, test-R19 | Cubra fronteiras e a porta de entrada; um comportamento por teste. | test: TA, TA/unit-test-generation | - | 2 testes com mais de 30 linhas | alto |
| test-R17, test-R18, test-R21, test-R23, test-R33 | Sem acoplar a interno; fakes; não mude produção só para testar. | test: TR/anti-patterns, TA, TA/SKILL, TB, TA/web-and-ui-harnesses | - | 0 `InternalsVisibleTo` | médio |
| test-R20 | Nome em pt-BR com `_` descreve cenário e resultado. | test: TA/unit-test-generation | - | rótulos com `\n` não reconferidos | - |

## Descartar (3 práticas)

| IDs | Regra | Fonte | Mecanismo | Violações hoje (comando) | Risco de falso positivo |
|---|---|---|---|---|---|
| data-21 | Importações: não repetir inspeção do ChangeTracker. | data: EF | - | não há importação | - |
| data-22 | Keyset no lugar de `Skip`/`Take`. | data: EF | - | conflita com página/total do Gridify | - |
| diag-C10 | Disparo de PerfView. | diag: dotnet-trace-collect/SKILL | - | PerfView é Windows; imagem é Linux | - |

**Delegadas às regras de arquitetura (2):** data-7 (contador gravado na hora e `Like` salvo depois, sem transação em `CurtirPost` e `DescurtirPost`: **defeito reproduzido em 2026-12-29**) e data-17 (`SaveChanges` só no `DbContext`; 0 violações).

Fora das 130, já descartados nos relatórios: blocos "não se aplica" (compatibilidade de biblioteca, multi-targeting, targets MSBuild, NativeAOT, .NET Framework, MSTest, Blazor).

## Triagem dos analisadores

Contagem: (ID, arquivo, linha, coluna) únicos com `AnalysisLevel=latest-all`, sem `Migrations`, separados por pasta.

| ID | src | tests | tools | Total | Veredito | Motivo |
|---|---|---|---|---|---|---|
| CA2007 | 98 | 38 | 0 | 136 | descartar | ASP.NET Core não tem SynchronizationContext |
| CA1707 | 0 | 134 | 0 | 134 | barrar já fora de tests | os 134 são nomes de teste; `none` em `tests/` |
| CA1062 | 53 | 1 | 3 | 57 | descartar | ignora os nullable reference types já ativos |
| CA2234 | 2 | 46 | 0 | 48 | descartar | URI relativa em string com `BaseAddress` é correta |
| CA1725 | 34 | 2 | 0 | 36 | descartar | convenção do repo usa `cmd`, `q`, `ct` |
| CA1515 | 27 | 2 | 7 | 36 | descartar | controller `internal` não é descoberto pelo MVC |
| CA1307 | 1 | 35 | 0 | 36 | descartar | quase só `Assert.*`; a correção é CA1310 |
| CA1002 | 18 | 0 | 0 | 18 | descartar | DTO e command com `List<T>` são corretos |
| CA2000 | 1 | 14 | 0 | 15 | só revisão | posse transferida (HttpClient, testes) gera falso positivo |
| CA1054 | 14 | 0 | 0 | 14 | descartar | URL em DTO é contrato externo |
| CA1056 | 13 | 0 | 0 | 13 | descartar | idem |
| CA1310 | 1 | 5 | 4 | 10 | catraca | comparação dependente de cultura |
| CA2227 | 8 | 0 | 0 | 8 | descartar | EF e jsonb usam o setter |
| CA1308 | 4 | 2 | 0 | 6 | descartar | slug e extensão precisam de minúsculas |
| CA1305 | 0 | 0 | 6 | 6 | catraca | só em `tools/`; error em `src` |
| CA1848 | 4 | 0 | 0 | 4 | só revisão | desempenho sem medição |
| CA1716 | 4 | 0 | 0 | 4 | descartar | `Like` é nome do domínio |
| CA1032 | 4 | 0 | 0 | 4 | descartar | exceções de domínio exigem mensagem |
| CA1873 | 3 | 0 | 0 | 3 | só revisão | desempenho sem medição |
| CA1040 | 3 | 0 | 0 | 3 | descartar | `ICommand` é marcador intencional |
| CA1859 | 1 | 1 | 0 | 2 | só revisão | desempenho |
| CA1852 | 0 | 2 | 0 | 2 | barrar já em src; catraca em tests | correto e barato |
| CA1849 | 2 | 0 | 0 | 2 | descartar | os 2 são `MemoryStream.Write`, correto |
| CA1822 | 0 | 2 | 0 | 2 | só revisão | cosmético |
| CA1819 | 0 | 0 | 2 | 2 | descartar | record de ferramenta |
| CA1812 | 0 | 2 | 0 | 2 | descartar | fake criado pelo DI |
| CA1724 | 2 | 0 | 0 | 2 | descartar | `DependencyInjection` é convenção .NET |
| CA2213 | 0 | 1 | 0 | 1 | barrar já em src; `none` em tests | conferido: `_postgres` é descartado em `IAsyncLifetime.DisposeAsync` |
| CA1303 | 0 | 0 | 1 | 1 | descartar | sem localização |
| CA1031 | 1 | 0 | 0 | 1 | catraca | o hit é a fronteira do `AuthController`; impede novos |
| CA1861 | 0 | 0 | 0 | 0 (+3 em Migrations) | barrar já | excluir código gerado |
| CA1825 | 0 | 0 | 0 | 0 (+1 em Migrations) | barrar já | excluir código gerado |
| CA1001, CA1810, CA1835, CA1846, CA1851, CA1854, CA1869, CA2012, CA2014, CA2016 | 0 | 0 | 0 | 0 | barrar já | build com a severidade ligada ou `latest-all` |
| SYSLIB1045 | 0 | 3 | 0 | 3 | barrar já em src; catraca em tests | correto |

**IDs verificados** em learn.microsoft.com (página do ID; SYSLIB1045 em `syslib-diagnostics/syslib1040-1049`). **Sem ID por não confirmar no Learn:** `BannedApiAnalyzers`, `VSTHRD`, analisador de SQL do EF e xUnit; no lugar, teste T.

## Totais

Das **130** práticas, a máquina pode cobrar **36** (30 barrar já, 6 em catraca); 29 têm trava hoje. Só revisão: 89. Descartar: 3. Delegadas: 2.
"Barrar já" baseado em grep pega o texto, não o tipo: é trava contra descuido, não prova.
