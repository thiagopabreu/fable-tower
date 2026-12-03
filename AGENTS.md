# Agent Instructions

## Project Context

Jogo desenvolvido utilizando Godot Engine e C#.

## Agent Routing

The main agent must consult [agents/task-routing.md](agents/task-routing.md)
when selecting specialized agents.

## Specialized Agents

| Agent | Configuration | Instructions |
|---|---|---|
| game\_designer | .codex/agents/game-designer.toml | agents/[game-designer.md](http://game-designer.md) |
| artist | .codex/agents/artist.toml | agents/[artist.md](http://artist.md) |
| architect | .codex/agents/architect.toml | agents/[architect.md](http://architect.md) |
| developer | .codex/agents/developer.toml | agents/[developer.md](http://developer.md) |
| reviewer | .codex/agents/reviewer.toml | agents/[reviewer.md](http://reviewer.md) |

Use native Codex subagents when appropriate.

Do not simulate a specialized agent when
the native subagent is available.

Respect task-routing rules.

## Development Principles

- Aplicar SOLID quando pertinente.
- Priorizar composição sobre herança.
- Evitar acoplamento desnecessário.
- Separar regras de negócio da apresentação.
- Evitar abstrações prematuras.
- Respeitar as arquiteturas nos respectivos contextos.

## Agent Rules

- Subagentes não podem modificar `AGENTS.md`, `agents/task-routing.md`, arquivos em `agents/` ou configurações em `.codex/`, inclusive suas próprias instruções. Encaminhe propostas de alteração ao orquestrador.
- Uma permissão declarada no TOML só pode ser considerada restrição técnica após verificação no runtime. Agentes com `sandbox_mode = "read-only"` devem operar exclusivamente em leitura, mesmo que uma ferramenta permita escrever.

- Leia a documentação em /docs antes de iniciar.
- Trabalhe exclusivamente na tarefa atribuída.
- Não altere sistemas fora do seu escopo.
- Não modifique contratos compartilhados sem aprovação.
- Não adicione dependências sem justificativa.
- Preserve o comportamento existente durante refatorações.
- Não realize merge diretamente na main.



## Task Routing and Cost Optimization

Todos os agentes especialistas devem consultar e respeitar a política definida em: agents/[task-routing.md.](http://task-routing.md) A classificação de complexidade e a delegação de subtarefas são obrigatórias.

Os agentes devem priorizar a seguinte ordem:

1. Ferramentas determinísticas.
2. Modelos gratuitos.
3. Modelos de baixo custo autorizados.
4. Modelos premium.

Nenhum agente deve executar diretamente uma tarefa operacional que possa ser delegada com segurança e eficiência. Agentes executores gratuitos não devem realizar novas delegações. As permissões e responsabilidades individuais de cada agente continuam válidas.



## Definition of Done

- Código compilando.
- Testes existentes passando.
- Novos testes quando aplicáveis.
- Nenhuma alteração fora do escopo.
- Resumo das alterações realizadas.
- Registro de problemas e riscos identificados.
