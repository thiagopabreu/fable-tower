# Mago de Fogo — plano de animações v1

> **Status (2026-12-11):** legado pixel art — referência de identidade preservada ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)).

**Pacote Master v1 · `READY` · seis clipes aprovados no Gate 4.** O Artist concluiu repouso, deslocamento, ataque básico, reação a dano e baixa. A revisão independente validou a versão com a dobra do manto corrigida no último quadro da baixa. Em 2026-12-09, o Game Director aprovou os cinco clipes no **Gate 4**. Na mesma data, aprovou a coreografia da Bola de Fogo no **Gate 3**. O clipe `special_attack` foi corrigido, aprovado na revisão independente do Animator e aprovado pelo Game Director no **Gate 4**. Os seis clipes estão `READY`, e o adendo abaixo descreve a Bola de Fogo. O pacote ainda não está `INTEGRATED`. As pendências abertas aparecem ao final do documento. A [prancha comparativa v2](../../../art-dev/characters/fire-mage/previews/fire-mage-animations-v2-board.png) mostra o Master ao lado dos 36 quadros dos seis clipes. O [catálogo](../ASSET_CATALOG.md#mago-de-fogo--referência-oficial) reúne as seis prévias animadas.

Todos usam a orientação do Master em ¾ elevado, quadros RGBA de 64 × 64 px e pivô em (32, 60). O cajado permanece na mão direita, a chama na esquerda e o caderno acompanha o quadril. O volume dos cachos, a diagonal do manto, a paleta e a forma rígida do cajado seguem a referência aprovada. [Master Sprite v1](../../../art-dev/characters/fire-mage/master/fire-mage-master-v1.png) · [Ficha de identidade visual](fire-mage-master-v1.md)

| Animação | Quadros e tempos aprovados, em ms | Coreografia e sincronização |
| --- | --- | --- |
| Repouso (`idle`) | 4 · 320 / 160 / 200 / 320 · 1.000 ms em loop | Começa na pose do Master. Os ombros sobem 1 px antes da cabeça. A chama oscila e a mão assenta por último. As botas e a base do cajado mantêm o contato com o chão. |
| Deslocamento (`run`) | 6 · 120 / 150 / 110 por passada · 760 ms em loop | Dois passos firmes alternam contato, transferência de peso e passagem. Os pés tocam o chão em 0 e 380 ms. A barra da túnica abre para a bota em avanço e assenta logo depois. O cajado fica próximo ao corpo e a chama se recolhe. O ciclo corre no lugar enquanto a unidade muda de célula. |
| Ataque básico (`basic_attack`) | 6 · 90 / 110 / 60 / 70 / 100 / 90 · 520 ms, uma vez | Com os pés plantados, o mago recua a palma para concentrar a chama. O antebraço avança em arco curto e a mão se abre no terceiro quadro, aos 200 ms. O braço freia, o manto acompanha e a chama recupera a forma de repouso. A soltura é o marco visual proposto para sincronização. |
| Reação a dano (`hit`) | 4 · 55 / 70 / 95 / 60 · 280 ms, uma vez | O primeiro quadro marca o impacto da reação a dano confirmado. A cabeça e os ombros recuam, os joelhos cedem e a chama encolhe. O cajado acompanha o punho com ligeiro atraso. O mago retoma a guarda mantendo os pés apoiados. |
| Baixa (`death`) | 6 · 60 / 100 / 120 / 140 / 100 / 200 · 720 ms, uma vez, retendo a pose final | Ao chegar a zero de vida, o mago baixa a mão livre e a chama se apaga. Um joelho toca o chão, o tronco cede na diagonal e o cajado assenta junto ao corpo. |

**Reutilização.** O repouso aproveita a respiração por recortes do Recruta da Torre. A caminhada adapta sua alternância de apoios para passos sempre em contato com o piso. A conjuração aproveita as fases de preparação, contato e recuperação do ataque. A reação a dano e a baixa reutilizam, respectivamente, a sequência de recuo e a transferência de peso da queda. O Artist compôs cada pose a partir do Master do Mago. [Movimentos do Recruta](tower-recruit-master.md) · [Biblioteca de movimentos](../animation/library.md) · [Diretrizes de animação](../ANIMATION_GUIDELINES.md)

**Arquivos de produção.** Cada pasta do pacote contém quadros individuais em `frames/`, uma folha horizontal `sheet.png` e um manifesto `animation.json`. Para reproduzir o clipe, leia a folha da esquerda para a direita, aplique os tempos de `durations_ms` e use o pivô (32, 60), filtragem Nearest e mipmaps desligados. O manifesto indica loop, retenção da última pose e eventos. Os GIFs aproximam cada transição ao centésimo de segundo e preservam a duração total dos clipes. [Pacote Master v1](../../../art/characters/fire-mage/) · [Fonte da articulação dos recortes](../../../art-dev/characters/fire-mage/source/animations-v1/poses.py)

**Pendência de integração.** Os 200 ms indicam a soltura na prévia artística do ataque básico. O Game Design ainda precisa confirmar a cadência, o alcance e a resolução do ataque para sincronizá-lo em combate. A reprodução atual depende de `TimedAttack`, e a validação do perfil visual exige também `special_attack`. [Reprodução de animações](../../../scenes/CreatureAnimationPlayback.cs) · [Tempos do ataque básico](../../../balance/CreatureDefinition.cs) · [Definição da habilidade](../../../balance/AbilityDefinition.cs) · [Ficha de balanceamento do Mago](../../../balance/creatures/fire-mage.tres)

## Adendo · Bola de Fogo

**READY · Gate 4 aprovado.** Em 2026-12-09, o Game Director aprovou a coreografia no Gate 3. Na mesma data, o clipe `special_attack` foi corrigido e aprovado na revisão independente do Animator. Depois, o Game Director o aprovou no Gate 4. O plano prevê dez quadros de corpo, com reprodução única de **900 ms**, na orientação do Master em ¾ elevado, tela RGBA de 64 × 64 px e pivô (32, 60). A esfera usa uma camada própria para acompanhar a mão durante a concentração e se desprender na soltura.

| Quadros (índice a partir de zero) | Duração por quadro | Ação aprovada |
| --- | --- | --- |
| 00–02 | 80 / 90 / 110 ms | O mago firma o cajado com a direita e transfere o peso para a perna de trás. A palma esquerda descreve um círculo à frente do peito enquanto a chama se condensa. |
| 03–04 | 150 / 50 ms | O mago sustenta a esfera sobre a palma. O olhar fixa a direção de lançamento e o tronco acompanha a mira. |
| 05 | 60 ms | Aos **480 ms**, o peso passa para o pé dianteiro. O antebraço se estende e a esfera se desprende da palma aberta. |
| 06–09 | 70 / 90 / 100 / 100 ms | O punho conclui o arco, o manto acompanha o tronco e os ombros assentam. A palma retorna à pose de repouso. |

O gesto reaproveita o apoio das botas, a articulação do braço e a recuperação do ataque básico. A trajetória circular e a sustentação da esfera distinguem a habilidade. O trecho de voo do projétil pertence à camada de efeito. Gatilho, cadência, alcance, dano e resolução aguardam definição do Game Design. O código atual exige que o contato coincida com o início de um quadro. A soltura visual de 480 ms está no início do quadro 05, e a relação entre esse instante e o impacto no alvo continua pendente para integração.

**Produção.** A pasta [`special-attack`](../../../art/characters/fire-mage/special-attack/) contém dez quadros, a folha de 640 × 64 px e o manifesto. O manifesto usa `special_attack`, o nome do contrato de reprodução, e registra o evento `visual_fireball_release` no quadro 05, aos 480 ms, com efeito externo. O script [`special_attack.py`](../../../art-dev/characters/fire-mage/source/animations-v1/special_attack.py) reutiliza a articulação de `poses.py` sem regravar os clipes aprovados. A esfera é uma camada própria com as quatro cores da chama aprovada. Ela cresce enquanto a palma descreve um círculo curto na faixa do peito, separada do rosto. Depois fica suspensa sobre a palma e se desprende na soltura. Os quadros 05 a 08 reaproveitam a soltura e a recuperação do ataque básico, e o quadro 09 repete o Master. As botas permanecem nos apoios do Master durante toda a sequência. [Prévia animada](../../../art-dev/characters/fire-mage/previews/fire-mage-special-attack-v1-preview.gif)

## Pendências abertas

| Pendência | Situação em 2026-12-09 |
| --- | --- |
| Integração no Godot | Nenhum clipe está `INTEGRATED`. A reprodução e a validação do perfil visual dependem do developer e de `TimedAttack`. |
| Game Design | Gatilho, cadência, alcance, dano e resolução do ataque básico e da Bola de Fogo aguardam definição. A relação entre a soltura aos 480 ms e o impacto no alvo também continua em aberto. |
| Prancha comparativa | Concluída. A [prancha v2](../../../art-dev/characters/fire-mage/previews/fire-mage-animations-v2-board.png) reúne o Master e os 36 quadros dos seis clipes. O quadro 05 da Bola de Fogo marca a soltura aos 480 ms. |
| VFX do projétil | Uma frente externa foi aberta hoje para o efeito de voo da Bola de Fogo, ligado ao evento `visual_fireball_release`. O corpo do clipe não depende desse efeito para estar `READY`. |
