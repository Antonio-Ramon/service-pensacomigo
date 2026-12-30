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

1. ~~Curtidas em dobro~~ corrigido em 2026-12-30: contador e `Like` na mesma transação.
2. ~~Edições simultâneas do post~~ corrigido em 2026-12-30: conflito responde 409.
3. ~~Propriedade do sanitizador~~ trocada em 2026-12-30.
4. Congelar o contrato HTTP e o JSON de `Bloco`.
5. Zerar o legado congelado: paginação, `Gridify` no Domain, EF no Web, fatias cruzadas, estáticos em testes.
6. Encapsular as entidades, uma por PR.
7. Checks obrigatórios na `main`.

## Caminhos considerados

- **Fundação e mapa primeiro (escolhido):** cada PR usa a prova do anterior.
- **Só CI:** rápido, mas não prova quem acessa o quê.
- **Tudo de uma vez:** difícil de revisar e de saber o que funcionou.

## Limpeza de comentários

Decidida pelo dono em 2026-12-30. A primeira limpeza guardou o porquê; a segunda, no mesmo dia, substituiu o critério: quase todo comentário sai.

- **Fica:** só segurança, perda de dado ou concorrência que o código não mostra e nenhum teste cobra, em até 2 linhas.
- **Sai:** todo o resto, inclusive `///`. O porquê vai no commit ou no PR.
- **Trava:** `ComentariosTests` congela as linhas de comentário por arquivo; `Migrations` geradas ficam fora.
- **Prova da limpeza:** `dotnet run tools/so-comentarios.cs -- <commit>` compara os tokens do Roslyn e reprova se algo além de comentário mudou em `src`, `tests` ou `tools`, inclusive arquivo novo sem `git add`. Não acusa espaço em branco em `.cs` nem arquivo ignorado pelo `.gitignore`. Roda à mão, não no CI.
