> **Status e hierarquia de autoridade** (nota do repositório, acrescentada em 2026-12-11; o texto abaixo da linha horizontal é o original do Game Director, sem alterações)
>
> 1. **Regras de jogo:** GDD e [docs/game-design](../game-design/) prevalecem sobre qualquer documento de arte.
> 2. **Identidade, níveis de governança e critérios artísticos:** este `ART_BIBLE.md`.
> 3. **Aprovações registradas** em [ART_DECISIONS.md](ART_DECISIONS.md): prevalecem sobre os trechos desta Art Bible que elas resolvem. Ex.: [AD-002](ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo) fixa a técnica **2D estilizado e ilustrativo**, que a v1.0 ainda lista como pendente; [AD-003](ART_DECISIONS.md#ad-003--pose-de-referência-do-piloto-do-arqueiro-da-torre) fixa a pose de referência do piloto; [AD-004](ART_DECISIONS.md#ad-004--referências-oficiais-e-reorganização-documental) remove *Into the Breach* das referências oficiais.
> 4. **Contratos técnicos:** [VISUAL_STANDARDS.md](VISUAL_STANDARDS.md) e [docs/architecture/system-contracts.md](../architecture/system-contracts.md).
> 5. **Documentos por ativo** ([characters/](characters/), [vfx/](vfx/)) e histórico ([archive/](archive/), [ART_DIRECTION.md](ART_DIRECTION.md)).

---

# Fable Tower — Art Bible

**Versão:** 1.0 | **Data:** 11/12/2026  
**Autoridade:** Game Director  
**Estado:** direção artística aprovada; técnica de renderização pendente de piloto.

## 1. Introdução

Este documento único consolida as decisões das 14 etapas de direção artística do Fable Tower. É a fonte de referência para criação, revisão e integração de assets. O jogo combina combate estratégico auto-battler, construção de tabuleiro, cartas, sinergias e progressão roguelike. A arte deve servir a essas mecânicas sem redefini-las. O GDD continua sendo a autoridade sobre regras de jogo. Direção sonora está fora do escopo.

As decisões de identidade são independentes da técnica de renderização. As especificações técnicas anteriores não devem ser automaticamente descartadas nem tratadas como definitivas. Este documento não autoriza migração, exclusão de assets ou alteração de governança do repositório.

## 2. Pilares artísticos

1. **Melancolia sem desespero:** mistério, contemplação e encantamento; nem tudo que é melancólico precisa ser triste.
2. **A Torre como universo:** cada andar pode conter uma realidade completa, com ecossistema, cultura e arquitetura próprios.
3. **Fantasia heroica expressiva:** silhuetas, equipamentos, movimentos e identidades culturais reconhecíveis.
4. **Escuridão composicional, não cromática:** atmosfera construída por luz, sombra, contraste e composição, não pela ausência de cor.
5. **Magia como linguagem visual:** presença coerente da magia na arquitetura, criaturas, VFX, cartas e interface.
6. **Beleza subordinada à legibilidade:** o espetáculo nunca deve impedir a leitura estratégica.
7. **Diversidade dentro da unidade:** dimensões e facções distintas devem continuar reconhecíveis como partes do mesmo universo.

## 3. Referências artísticas

| Referência | Características a estudar |
|---|---|
| Songs of Conquest | Pixel art medieval mais fantasiosa, silhuetas, criaturas e ambientes. |
| Sea of Stars | Acabamento, iluminação, HUD e character art. |
| Final Fantasy Resonance | Referência apresentada pelo Game Director para combinação de pixel art e VFX 3D. |
| Teamfight Tactics | Tabuleiros contextuais e comunicação estratégica. |
| Slay the Spire | Clareza das escolhas, cartas e progressão roguelike. |

Referências são instrumentos de análise, não autorização para copiar assets, marcas ou composições. As imagens originais enviadas durante as etapas devem ser preservadas e associadas às respectivas decisões. Nesta versão textual não estão incorporadas: seus arquivos e caminhos originais não foram recuperados. Não substituir silenciosamente por imagens genéricas. As referências complementares apresentadas durante a exploração (como Hades, Transistor e Octopath Traveler) são exemplos comparativos, não novas aprovações de estilo.

## 4. Identidade e atmosfera

Fantasia heroica estilizada, mistério dimensional e melancolia contemplativa constituem a identidade central. O universo deve permitir maravilhamento, tensão, serenidade, estranheza e descoberta. Evitar reduzir fantasia sombria a preto, cinza, sofrimento ou violência visual constante. A atmosfera pode variar por andar, encontro e criatura sem perder unidade. A Torre é o elemento narrativo e visual que conecta essas experiências.

## 5. Perspectiva, câmera e escala

A perspectiva oficial é **elevada em ¾ cinematográfica (Elevated Three-Quarter View)**. Personagens, arquitetura, sombras, tabuleiro e VFX devem compartilhar uma projeção coerente. A leitura da posição e da ação das criaturas deve ser preservada. A escala é variável conforme a criatura, mas deve comunicar sua natureza sem comprometer a ocupação lógica do tabuleiro.

Ângulo exato, projeção, dimensões de sprites, quantidade de direções, enquadramento e escala técnica serão validados no piloto. Não impor resolução de 64 × 64 ou isometria matemática como requisito definitivo. Movimentos cinematográficos de câmera não devem prejudicar seleção, leitura ou controle.

## 6. Paleta cromática e materiais

A direção privilegia escuridão composicional, contraste quente/frio e materiais históricos. Usar massas de sombra legíveis e luz seletiva para organizar a atenção. A cor deve distinguir planos, criaturas, efeitos e ambientes; não aplicar uma única paleta escura a todas as dimensões.

Referências da etapa incluíram rochas, arquitetura de castelo e rua, floresta, salão luminoso, cavaleiro e escudo. Pedra, metais e materiais arcanos podem ser reinterpretados conforme cultura e contexto. Paletas específicas e códigos hexadecimais permanecem adaptativos; nenhum conjunto numérico é estabelecido como obrigatório nesta versão. Para interface, ver capítulo 13.

## 7. Cenários e arquitetura

Linguagens aprovadas: ruínas ancestrais, arquitetura arcana, medieval folclórica e arquitetura corrompida. A Torre Dimensional é a referência estrutural predominante. Não limitar os andares a salas convencionais: podem conter florestas, ruínas, espaços abertos e realidades inteiras.

A arquitetura deve comunicar história, cultura, função e fenômenos sobrenaturais. Usar profundidade, iluminação e composição para separar o espaço jogável do ambiente. Elementos decorativos não devem ocultar criaturas ou sugerir falsamente posições jogáveis. Variações arquitetônicas devem respeitar o contexto de cada dimensão.

## 8. Tabuleiro e arenas

O tabuleiro é contextual, integrado ao ambiente, e não uma plataforma genérica repetida. A composição combina ambientes abertos e espaços dimensionais. A grade não deve ficar visível durante o combate; na preparação, sua apresentação deve favorecer posicionamento e interação. A arena deve distinguir espaço jogável, limites, ocupação e efeitos relevantes sem depender de decoração excessiva.

A geometria visual não altera regras de alcance, ocupação ou movimento definidas pelo GDD. Validar legibilidade com múltiplas criaturas e VFX simultâneos.

## 9. Personagens e criaturas

A linguagem combina heroico estilizado e fantasia heroica exagerada. O detalhamento é adaptativo: simples e funcional, seletivamente detalhado ou sobrenatural e arcano conforme o concept. Famílias estéticas aprovadas: folclóricas, arcanas, corrompidas e celestiais.

- Proporções estilizadas, com exceções justificadas pelo concept.
- Rostos predominantemente ocultos, sem proibir rostos visíveis quando necessários à identidade.
- Escala variável conforme a criatura.
- Facções com identidade visual compartilhada; classes, raças e facções devem permanecer distinguíveis.
- Preservar silhueta, anatomia, equipamento, paleta e elementos distintivos do concept ao master e às animações.

Como ferramenta de criação, formas quadradas podem sugerir força, triangulares agilidade e circulares harmonia; não são regras rígidas. O master aprovado é a referência visual da produção, não uma sugestão a ser reinterpretada a cada frame. Alterações significativas exigem nova aprovação.

## 10. Animações

Estilo aprovado: dinâmico e estilizado. Movimento, animações secundárias e quantidade de frames são adaptativos. Morte predominantemente mágica. A técnica de animação não está fechada.

O movimento deve expressar peso, personalidade e função. Ataques devem comunicar antecipação, execução, impacto e recuperação, respeitando o timing real do combate. Capas, respiração, partículas e elementos flutuantes podem enriquecer a ação sem comprometer leitura. Evitar mudanças involuntárias de proporção, equipamento, perspectiva e identidade entre frames.

Idle, movimento, ataque, habilidade, dano e morte são categorias a considerar conforme necessidade de cada criatura; não se estabelece uma contagem universal de frames ou direções. Validar loops, transições, pivôs, alinhamento e sincronização de impacto no jogo.

## 11. VFX e iluminação

Linguagens aprovadas: cinematográfica, estilizada, arcana e ritualística, dimensional e abstrata, etérea e espectral, física e elemental. Intensidade hierárquica e identidade cromática flexível. A cor não deve ser o único identificador de uma magia: forma, trajetória, ritmo e textura também comunicam sua natureza.

A iluminação combina contraste quente/frio, volumetria atmosférica, bioluminescência arcana e dramaticidade sombria. Interações ambientais aprovadas: iluminação dinâmica, marcas temporárias, reação ambiental e distorção dimensional.

Recursos autorizados conforme contexto: bloom, trails, afterimages, shockwave, distortion, flash, slow motion e hit stop. Não aplicar todos indiscriminadamente. A hierarquia conceitual pode ir de ataques básicos a habilidades especiais e acontecimentos dimensionais, sem criar novas categorias de gameplay. Efeitos devem respeitar alvo, alcance, duração e momento de impacto. Evitar flashes excessivos, ocultação de informações e interrupções desnecessárias. Efeitos compartilhados por uma habilidade devem, quando tecnicamente adequado, ser reutilizáveis entre criaturas.

## 12. Cartas e ilustrações

Identidade cinematográfica, minimalista, elegante, funcional e estilizada. Ilustrações combinam ilustração estilizada e pintura cinematográfica. Composição **Full Art**: a imagem é protagonista, com informações legíveis sobrepostas ou integradas sem competição visual.

Categorias compartilham identidade gráfica, com diferenciação por composição, símbolos e elementos funcionais. Raridade utiliza progressão de cor, ornamentação e luminosidade; os níveis concretos dependem do GDD. Movimento seletivo. Efeitos aprovados: molduras dinâmicas, invocação/revelação, transformação/consumo, hover e parallax.

Manter nome, custo e informações relevantes identificáveis em tamanho real de uso. Não confundir acabamento visual com poder mecânico. A técnica das ilustrações das cartas pode diferir da renderização das criaturas em combate, preservando a identidade do personagem.

## 13. HUD e interface de combate

Linguagem arcana e ritualística, estratégica e funcional, ilustrada e estilizada. Materiais: vidro arcano, superfícies translúcidas, superfícies minimalistas e foscas, obsidiana e pedra ancestral. Base cromática consistente com detalhes adaptativos por contexto.

Composição adaptativa conforme a fase. Informações essenciais visíveis; detalhes sob demanda. Indicadores híbridos e contextuais, combinando barras discretas e sinais situacionais conforme necessidade. Na preparação, priorizar cartas, recursos, sinergias e posicionamento; no combate, condensar elementos não essenciais preservando acesso às ações disponíveis.

Comportamentos aprovados: transições contextuais, microanimações, tooltips, feedback mágico, interface adaptativa, ambientação dinâmica e modo cinematográfico. O modo cinematográfico não deve esconder informações necessárias à ação. Contraste, tamanho de texto e distinção de estados devem ser verificados no jogo. Layouts conceituais anteriores não fixam posições, dimensões ou valores de gameplay.

## 14. Menus e telas

Menu principal ilustrado e narrativo. Progressão combina ascensão vertical, constelação dimensional e mapa de caminhos. A representação deve comunicar escolhas e conexões sem impor uma topologia de progressão não aprovada pelo GDD.

Painéis sólidos, vidro arcano e projeções mágicas podem coexistir. Transições: dissolução arcana, travessia dimensional, manifestação ritualística e transição cinematográfica. Movimento ambiental: partículas e névoa, iluminação dinâmica, movimentos sutis de câmera, elementos flutuantes e parallax. Intensidade seletiva e contextual.

As telas compartilham identidade com variações contextuais. Menus frequentes devem permanecer rápidos. Vitória, derrota, recompensas e chegada a novos andares podem receber tratamentos distintos; derrota não precisa representar desespero. Bestiário, códice e outros exemplos discutidos são possibilidades visuais, não funcionalidades aprovadas por este documento.

## 15. Tipografia, iconografia e identidade gráfica

Tipografia de identidade serifada clássica e elegante, arcana e autoral. Família funcional independente para interface, descrições e números. Fontes específicas ainda não foram escolhidas; verificar licenças e legibilidade em português antes de adoção.

Iconografia ilustrada, minimalista linear, arcana e simbólica, e heráldica, adaptada à finalidade. Como orientação, atributos favorecem clareza, habilidades expressividade, facções heráldica e fenômenos dimensionais geometria arcana. Não depender exclusivamente da cor para comunicar estados.

Simbologia original compartilhada pelo universo: geometria ritualística, runas ancestrais, simbologia astral e geometria dimensional. Construir vocabulário visual consistente, sem exigir um alfabeto completo. Ornamentação geométrica e arcana, dimensional e fragmentada, orgânica e folclórica; utilizar seletivamente.

Conceito do logotipo: **Sigilo da Torre + Torre fragmentada**. A marca deve ser reconhecível com ou sem o nome. O desenho final, tipografia específica e variantes ainda precisam de aprovação.

## 16. Visual Standards — critérios de aprovação

Os critérios abaixo operacionalizam os pilares aprovados. Limites quantitativos ainda não validados não devem ser inventados.

| Critério | Evidência esperada |
|---|---|
| Identidade | Correspondência com concept e linguagem do universo. |
| Perspectiva | Coerência elevada em ¾ entre asset, arena e efeitos. |
| Silhueta | Reconhecimento na escala real do jogo. |
| Consistência | Equipamento, anatomia, materiais e proporções preservados entre frames. |
| Movimento | Ação compreensível, timing correto, transições e loops sem defeitos evidentes. |
| VFX | Impacto, alvo e área compreensíveis sem ocultação excessiva. |
| Interface | Informações essenciais legíveis; estados e interações distinguíveis. |
| Integração | Asset funcional na Godot, sem desalinhamento ou artefatos visuais. |
| Unidade | Variações justificadas pelo contexto, sem ruptura dos pilares. |

A revisão deve registrar evidências visuais e problemas encontrados, distinguindo bloqueadores de melhorias opcionais. Validar manualmente em escala real, durante preparação e combate, inclusive com sobreposição de criaturas e efeitos. A aprovação estética final do Game Director não é substituída por aprovação técnica. Não exigir novos testes automatizados apenas por este documento.

## 17. Produção artística e responsabilidades

Workflow proposto para aplicação dos princípios: briefing e concept → aprovação do concept → master de referência → aprovação do master → animações e VFX → integração → revisão visual e funcional → aprovação final. Não avançar uma etapa dependente de aprovação estética quando esta estiver pendente. Reutilizar assets e componentes existentes quando compatíveis; preservar fontes e versões.

| Papel | Responsabilidade aprovada |
|---|---|
| Game Director | Direção artística, aprovações e mudanças de identidade. |
| Artist | Concepts, masters, ilustrações e ambientes. |
| Animator | Movimento, expressividade e consistência. |
| VFX Artist | Magias, impactos, partículas e efeitos cinematográficos. |
| Game Designer | Coerência com narrativa e mecânicas. |
| Architect | Arquitetura técnica de renderização e assets. |
| Developer | Implementação e integração na Godot. |
| Reviewer | Conformidade com padrões aprovados. |
| Project Manager | Planejamento, dependências e acompanhamento. |

Os agentes consultam os capítulos pertinentes, sem duplicar toda a Art Bible em suas instruções. Podem colaborar e delegar conforme as regras vigentes do projeto. Para transferência entre Codex e Claude, registrar concept/master aprovados, caminhos de assets, estado da tarefa, decisões, pendências e evidências; não reiniciar ou reinterpretar a identidade sem necessidade. Esta orientação não altera permissões ou governança existentes.

## 18. Governança artística

**Nível 1 — Princípios obrigatórios:** pilares, perspectiva elevada em ¾, legibilidade, identidade dimensional, consistência dos personagens e coerência concept–master–animações. Mudanças exigem aprovação do Game Director.

**Nível 2 — Diretrizes adaptativas:** paletas específicas, proporções, quantidade de frames, complexidade, materiais, intensidade, ornamentação e movimento secundário. Adaptações devem ser justificadas pelo contexto e respeitar o nível 1.

**Nível 3 — Liberdade criativa:** detalhes de equipamentos ainda não fixados no concept, texturas, partículas, composição, decoração e soluções de produção dentro do escopo aprovado. Não autoriza alterar um master aprovado ou decidir unilateralmente a técnica definitiva.

Em caso de conflito, preservar os princípios obrigatórios, consultar o GDD para regras de jogo e encaminhar decisões de identidade ao Game Director. Registrar mudanças neste documento único. Não duplicar diretrizes em documentos concorrentes. A reconciliação com documentos antigos deve preservar conteúdo técnico relevante e ser revisada antes de qualquer exclusão.

## 19. Validação técnica — Arqueiro da Torre

**Decisão aprovada:** técnica artística somente após piloto comparativo. Personagem piloto: Arqueiro da Torre. Candidatas: Cinematic Pixel Art / HD-2D, Ilustração Estilizada 2D e sua abordagem cinematográfica. Esta última é uma hipótese recomendada, não decisão definitiva.

Procedimento proposto:

1. Preservar concept, equipamento, identidade, proporções e perspectiva do Arqueiro; usar o asset atual como referência quando disponível.
2. Produzir master candidato com perspectiva elevada em ¾ e pose de repouso coerente; arco relaxado conforme referência aprovada do personagem.
3. Produzir idle, movimento e ataque suficientes para comparação; integrar VFX representativos.
4. Implementar em arena experimental na Godot, sem substituir prematuramente assets de produção.
5. Comparar em condições equivalentes: escala, câmera, cenário, iluminação, ação e duração.
6. Registrar qualidade visual, silhueta, consistência, legibilidade, custo de produção, retrabalho, reutilização e desempenho observado.
7. Submeter evidências ao Game Director para decisão explícita.

| Critério | Pixel Art | Ilustração 2D | Ilustração 2D cinematográfica |
|---|---|---|---|
| Identidade e qualidade | A avaliar | A avaliar | A avaliar |
| Legibilidade e movimento | A avaliar | A avaliar | A avaliar |
| Esforço e retrabalho | A medir | A medir | A medir |
| Integração e desempenho | A medir | A medir | A medir |

Não fixar resolução, número de direções, frames, rig, shaders ou orçamento técnico antes de validar. Não descartar assets atuais antes de aprovação. O resultado deve registrar técnica escolhida, justificativa, limitações e plano de adoção.

## 20. Roadmap artístico

| Ordem | Fase | Resultado esperado |
|---|---|---|
| 1 | Fundação artística | Art Bible consolidada e referências originais associadas. |
| 2 | Validação de renderização | Piloto do Arqueiro e decisão do Game Director. |
| 3 | Vertical Slice artístico | Arena representativa com criaturas, animações, cartas, HUD e VFX integrados. |
| 4 | Sistema de produção reutilizável | Componentes, materiais, shaders e workflows validados. |
| 5 | Expansão de conteúdo | Criaturas, facções, habilidades e ambientes produzidos com padrões validados. |
| 6 | Identidade visual completa | Menus, progressão, logotipo, iconografia e acabamento geral. |

O roadmap é aprovado como sequência de prioridades, não como cronograma com datas ou autorização de execução automática. O Project Manager deve considerar dependências e continuidade da gameplay. O Vertical Slice serve como referência de qualidade antes da expansão em escala.

### Pendências e controle de versão

- Recuperar e incorporar imagens originais das etapas de exploração, com identificação e origem quando disponíveis.
- Confirmar detalhes adicionais das etapas 1–4 que não puderam ser recuperados integralmente; nenhuma paleta numérica ou especificação técnica foi presumida.
- Reconciliar documentação e assets existentes sem exclusão automática.
- Validar técnica, resolução, direções, métodos de animação, orçamento visual e desempenho no piloto.
- Aprovar fontes específicas, logotipo final e vocabulário simbólico conforme produção.

**Histórico:** v1.0 — consolidação textual das 14 etapas; técnica de renderização pendente. As decisões operacionais propostas neste documento não substituem aprovação de implementação nem resultados de validação ainda inexistentes.
