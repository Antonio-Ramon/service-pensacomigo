# Piloto agent-ready

**Objetivo:** quem abre este repo, pessoa ou agente, consegue mudar algo e provar que não quebrou nada, sem depender de memória nem de ler o diff inteiro. Método: [agent-ready-repo-guide](https://github.com/Antonio-Ramon/agent-ready-repo-guide).

## Sequência aprovada (2026-12-29)

| PR | Entrega | Prova de que funciona |
|---|---|---|
| 1. Fundação | `global.json`, `.gitattributes`, pacotes, `CLAUDE.md`, CI | build sem aviso e três jobs verdes |
| 2. Mapa e acesso | `FEATURE_MAP.md` conferido por teste; 401/403 em cada rota protegida; todo endpoint declara `[Authorize]` ou `[AllowAnonymous]` | cada trava é quebrada de propósito e reprova |
| 3. Evidência | relatório gerado pelo CI e comentado no PR; template com resumo, fluxo e não verificado | descrição incompleta reprova |
| 4. Propriedades | slug, sanitização de HTML, guarda SSRF, rate limit, contador de curtidas | cada propriedade falha com a regra quebrada |
| 5. Padrões | analyzers e testes de arquitetura | violação nova reprova |

Os PRs 3 a 5 ganham desenho próprio depois do 2. Tornar o CI obrigatório na `main` é decisão do dono, depois de alguns PRs verdes.

## Caminhos considerados

- **Fundação e mapa primeiro (escolhido):** cada PR usa a prova do anterior.
- **Só CI:** rápido, mas não prova quem acessa o quê.
- **Tudo de uma vez:** difícil de revisar e de saber o que funcionou.

## Fora do escopo

Limpeza de comentários: os daqui são didáticos, ligados ao `.teach/`.
