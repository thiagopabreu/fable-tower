# Decisões de Arte

Registro das decisões de arte aprovadas pelo Game Director. As decisões de jogabilidade ficam em [design-decisions.md](../game-design/design-decisions.md).

## AD-001 — Teto aditivo de 0,60 para magia de render moderno

- **Data:** 2026-12-09
- **Status:** Aprovada pelo Game Director
- **Contexto:** a prova de conceito da Bola de Fogo cinematográfica, híbrida entre pixel art e HD-2D ([fireball-cinematic-v1.md](vfx/fireball-cinematic-v1.md)), precisa de brilho emissivo e bloom. A regra A11 limitava toda camada aditiva a 0,30.
- **Decisão:**
  - As camadas de magia com render moderno (glow, luz, shaders) podem usar teto aditivo de **0,60**.
  - Um flash pode chegar a **0,75** por no máximo 1 quadro.
  - Com ReducedMotion, o teto global é **0,45**.
  - A luz sobre as criaturas fica em até 50% da energia que cai no chão.
  - Branco puro só aparece por 1 quadro e nunca sobre o rosto do alvo.
  - As camadas de pixel art continuam com teto de **0,30**.
- **Aceite registrado:** o desvio de matiz do alvo sob a luz tem média de 4,5°, p95 de 11,9° e máximo de 19,7°, este último em pixels de baixa saturação. O Game Director aceitou esses valores.
- **Referências:**
  - [VISUAL_STANDARDS.md, emenda à regra A11](VISUAL_STANDARDS.md#emenda-à-regra-a11-teto-aditivo-magia-de-render-moderno)
  - `art/vfx/fireball/fireball.fx.json`, chaves `limits.additive_cap`, `limits.flash_cap` e `limits.reduced_cap`

## AD-002 — Técnica de renderização: 2D estilizado e ilustrativo

- **Data:** 2026-12-11
- **Status:** Aprovada pelo Game Director
- **Contexto:** a [Art Bible v1.0](ART_BIBLE.md) consolidou a identidade artística e deixou a técnica de renderização pendente do piloto do Arqueiro da Torre (caps. 5, 10 e 19). Os documentos anteriores fixavam pixel art detalhada em frame nativo de 64 × 64 como padrão permanente.
- **Decisão:**
  - A técnica para novos assets é **2D estilizado e ilustrativo**.
  - Pixel art e frame 64 × 64 deixam de ser padrão para novos assets.
  - Os assets pixel art existentes passam a **legado preservado**: não podem ser descartados, continuam válidos como referência de identidade e permanecem em uso no runtime até substituição aprovada.
  - Resolução, frames, direções, rig, shaders e orçamento técnico serão definidos no **piloto do Arqueiro da Torre** e registrados em decisão própria.
  - Esta decisão prevalece sobre os trechos da Art Bible v1.0 que listam a técnica como pendente.
- **Referências:**
  - [ART_BIBLE.md, cap. 19](ART_BIBLE.md#19-validação-técnica--arqueiro-da-torre)
  - [VISUAL_STANDARDS.md](VISUAL_STANDARDS.md) (contrato do runtime atual, legado pixel art)

## AD-003 — Pose de referência do piloto do Arqueiro da Torre

- **Data:** 2026-12-11
- **Status:** Aprovada pelo Game Director
- **Contexto:** o piloto 2D ilustrativo (AD-002) precisa de uma pose de partida aprovada para preservar a identidade do personagem durante a mudança de técnica.
- **Decisão:**
  - A referência de pose do piloto é o **Master v2 Combat Ready, "Guarda Escalonada"**.
  - O Master v2 continua sendo a referência de identidade do Arqueiro da Torre; a técnica muda, a identidade não.
  - As candidatas v2 e v3 e o plano de animações v2 em rascunho não orientam o piloto.
- **Referências:**
  - [tower-archer-master-v2.md](characters/tower-archer-master-v2.md)

## AD-004 — Referências oficiais e reorganização documental

- **Data:** 2026-12-11
- **Status:** Aprovada pelo Game Director
- **Contexto:** a consolidação em torno da Art Bible exigia retirar referências superadas e separar documentos vigentes de histórico.
- **Decisão:**
  - *Into the Breach* sai das referências artísticas oficiais. As referências vigentes são as do [cap. 3 da Art Bible](ART_BIBLE.md#3-referências-artísticas).
  - Matriz de reorganização aprovada: `ART_BIBLE.md` como autoridade de identidade; `ART_DIRECTION.md` reduzido a histórico (ART-001); `VISUAL_STANDARDS.md` reduzido a padrões técnicos; `ANIMATION_GUIDELINES.md` aponta ao cap. 10 da Art Bible; `ASSET_CATALOG.md` separado do diário de produção.
  - Candidatos rejeitados ou superseded vão para [archive/](archive/), com hash e razão preservados.
  - `ART_DECISIONS.md` continua como log append-only separado. AD-001 permanece vigente.
- **Referências:**
  - [ART_BIBLE.md](ART_BIBLE.md)
  - [archive/](archive/)

## AD-005 — Trilha "placeholder de protótipo" para novas criaturas

- **Data:** 2026-12-11
- **Status:** Aprovada pelo Game Director
- **Contexto:** novas espécies de teste (a primeira é o [Rastreador da Torre](../game-design/creature-concepts/rastreador-da-torre.md)) precisam de visual no runtime antes de existir Master Sprite. O pipeline de Master, Identity Lock e Gates é caro demais para espécies cujos números e papel ainda estão em teste.
- **Decisão:**
  - Novas criaturas sem arte READY podem receber **arte placeholder** gerada por um único gerador determinístico e paramétrico: [art-dev/placeholder-generator/](../../art-dev/placeholder-generator/).
  - O gerador usa formas vetoriais simples (elipses, cápsulas e polígonos, ao estilo SVG), uma **paleta fixa global** e **3 modelos de corpo** (bípede, quadrúpede e flutuante). Cada espécie é descrita por uma ficha JSON de até cerca de 2 KB.
  - A saída segue o contrato atual do runtime: PNG RGBA de 64 × 64, pivô [32, 62], `animation.json` e uma *sheet* por clipe. São 6 clipes obrigatórios mais o clipe de habilidade.
  - O status desses assets é sempre **PLACEHOLDER**, nunca READY nem INTEGRATED como arte final. No runtime, `CreatureVisuals.Placeholder = true` é obrigatório.
  - **Escopo:** somente criaturas sem arte READY. Recruta da Torre, Mago de Fogo e Arqueiro da Torre não são substituídos.
  - A saída fica em `art-dev/` até a espécie existir no código. A cópia para `art/characters/` é feita durante a integração pelo Developer.
- **Exceções aprovadas, válidas somente nesta trilha:**
  1. **Master Sprite e Identity Lock dispensados.** A ficha da criatura, junto com a versão do gerador, é a fonte de identidade do placeholder. A regra de não usar animação derivada como referência continua valendo.
  2. **Definition of Done artística (Artist §14.1) não se aplica.** O placeholder passa pelas validações técnicas automáticas do gerador. Ele nunca é classificado como READY.
  4. **Exceção à técnica da AD-002.** O placeholder usa o contrato legado do runtime (64 × 64, *nearest*), e não o 2D ilustrativo. A AD-002 continua valendo para a arte final.
  5. **Geração paramétrica em vez de edição de asset aprovado.** Não há asset aprovado da espécie que possa ser editado. A perspectiva elevada em ¾ aparece de forma simplificada: sombra elíptica no chão, rosto deslocado para a direita, membros do fundo em tom escuro e luz vinda de cima.
  6. **Documentação reduzida.** Para cada espécie bastam a ficha JSON, o `animation.json` de cada clipe e o manifesto de hashes. Plano de animação, prévia GIF e Gates ficam dispensados.
- **Pendência, sem autorização:** a exceção 3 incluiria o status `PLACEHOLDER` na lista de status de `agents/artist.md`. Essa mudança em `agents/` não foi autorizada e fica encaminhada ao orquestrador. Até lá, `PLACEHOLDER` vale como status desta trilha somente por esta decisão.
- **Saída da trilha:** a espécie ganha arte final pelo pipeline normal (Master, Identity Lock e Gates). Os arquivos placeholder passam a DEPRECATED.
- **Referências:**
  - [art-dev/placeholder-generator/README.md](../../art-dev/placeholder-generator/README.md)
  - `balance/CreatureVisuals.cs`, propriedade `Placeholder` (somente leitura nesta decisão)
