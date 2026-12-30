# Piloto agent-ready

**Objetivo:** quem abre este repo, pessoa ou agente, consegue mudar algo e provar que não quebrou nada, sem depender de memória nem de ler o diff inteiro. Método: [agent-ready-repo-guide](https://github.com/Antonio-Ramon/agent-ready-repo-guide).

## Sequência aprovada (2026-12-29)

| PR | Entrega | Prova de que funciona |
|---|---|---|
| 1. Fundação | `global.json`, `.gitattributes`, pacotes, `CLAUDE.md`, CI | build sem aviso e três jobs verdes |
| 2. Mapa e acesso | `FEATURE_MAP.md` conferido por teste; 401/403 em cada rota protegida; todo endpoint declara `[Authorize]` ou `[AllowAnonymous]` | cada trava é quebrada de propósito e reprova |
| 3. Evidência | relatório gerado pelo CI e comentado no PR; template com resumo, fluxo e não verificado | descrição incompleta reprova |
| 4. Propriedades | slug, sanitização de HTML, guarda SSRF, rate limit, contador de curtidas | cada propriedade falha com a regra quebrada |
| 5. Padrões | regras definidas em `docs/regras-hard.md`; testes de arquitetura; legado congelado | violação nova reprova |

Os PRs 3 a 5 ganham desenho próprio depois do 2. Tornar o CI obrigatório na `main` é decisão do dono, depois de alguns PRs verdes.

## Depois do PR 5 (adiado pelo dono em 2026-12-29: primeiro definir as regras)

1. **Curtidas:** defeito confirmado em rota pública. Oito descurtidas simultâneas do mesmo visitante zeram o contador com 2 curtidas reais. Curtir em dobro soma em dobro, pelo mesmo motivo. Causa e correção candidata em `docs/verificacao-formal.md`.
2. **Edições simultâneas do post:** publicar durante um reagendamento deixa `Publicado` com data futura. Mesmo documento.
3. Trocar a propriedade do sanitizador por "a segunda passada é ponto fixo".
4. Congelar o contrato HTTP e o JSON de `Bloco`.
5. Zerar o legado congelado: paginação, `Gridify` no Domain, EF no Web, fatias cruzadas, estáticos em testes.
6. Encapsular as entidades, uma por PR.
7. Checks obrigatórios na `main`.

## Caminhos considerados

- **Fundação e mapa primeiro (escolhido):** cada PR usa a prova do anterior.
- **Só CI:** rápido, mas não prova quem acessa o quê.
- **Tudo de uma vez:** difícil de revisar e de saber o que funcionou.

## Limpeza de comentários

Decidida pelo dono em 2026-12-30; antes estava fora do escopo. As aulas do `.teach/` não mudaram.

- **Fica:** porquê, decisão (ADR, issue), segurança, limite conhecido (`ponytail:`), achado conhecido, unidade e valor que o código não explica.
- **Sai:** o que repete nome, assinatura ou atributo, passo numerado de teste, história da construção ("Fatia 5", "Ticket 03") e aula de framework.
- **Prova:** `dotnet run tools/so-comentarios.cs -- <commit>` compara os tokens do Roslyn e reprova se algo além de comentário mudou em `src`, `tests` ou `tools`, inclusive arquivo novo sem `git add`. Não acusa espaço em branco em `.cs` nem arquivo ignorado pelo `.gitignore`. Roda à mão, não no CI.
