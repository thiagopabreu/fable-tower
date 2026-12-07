# Especificação de animação: [nome]

**Estado:** Proposto / Em avaliação / Aprovado  
**Personagem ou família:** [nome]  
**Responsáveis e aprovações:** [Artist / Game Designer / Architect, conforme aplicável]  
**Referências reutilizadas:** [links para especificações, assets ou referências]

## Intenção e leitura

- **Finalidade/estado:** [idle, locomoção, ataque, impacto, etc.]
- **O que o jogador deve perceber:** [ação, direção, força, resultado]
- **Princípios de animação mais relevantes:** [selecionar e explicar brevemente]
- **Restrições de identidade e gameplay:** [decisões aplicáveis]

## Formato

- **Dimensão por frame / spritesheet:** [px]
- **Quantidade e organização dos frames:** [contagem, linhas, colunas]
- **Orientações necessárias:** [direções e espelhamentos permitidos]
- **Pivô ou âncora de contato:** [coordenada e referência]
- **Paleta, contorno e limites de pixel art:** [referências]

## Poses e movimento

| Fase | Pose/keyframe | Ação e transferência de peso | Trajetória de membros/equipamento | Duração ou spacing |
| --- | --- | --- | --- | --- |
| Preparação | [pose] | [descrição] | [arco/trajetória] | [ms/frames] |
| Ação | [pose] | [descrição] | [arco/trajetória] | [ms/frames] |
| Contato ou ápice | [pose] | [descrição] | [arco/trajetória] | [ms/frames] |
| Recuperação | [pose] | [descrição] | [arco/trajetória] | [ms/frames] |

Inclua somente fases relevantes. Descreva poses intermediárias,
antecipação, follow-through, ações secundárias e arcos quando ajudarem
a produzir ou avaliar o movimento.

## Reprodução e sincronização

- **Timing por frame ou fase:** [durações]
- **FPS visual (se aplicável):** [valor]
- **Loop e transições:** [comportamento]
- **Evento de sincronização:** [contato, dano ou outro evento aprovado]
- **Efeitos coordenados:** [referência; gameplay continua sob decisão do Game Designer]

## Prompt de produção (opcional)

[Descrever sujeito, ação, composição, dimensões, pivô, número e ordem dos
quadros, keyframes, trajetória, timing, estilo e restrições. Especificar
consistência entre frames, fundo transparente quando necessário e itens
que não devem mudar.]

## Revisão

- **Continuidade e retorno à pose base:** [critérios]
- **Silhueta e legibilidade em escala de jogo:** [critérios]
- **Fluidez, impacto e clareza de direção:** [critérios]
- **Custo e possibilidades de reutilização:** [observações]
- **Pendências, riscos e aprovações necessárias:** [lista]
