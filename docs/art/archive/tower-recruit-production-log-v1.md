# Recruta da Torre — diário de estudos de pose e animação v1

> **Arquivado em 2026-12-11 (AD-004).** Diário de produção movido do [Catálogo de assets](../ASSET_CATALOG.md#recruta-da-torre--primeiro-estudo-de-poses) (seção "Recruta da Torre — primeiro estudo de poses"), sem alteração de conteúdo além dos caminhos relativos. Os estados `IN_PRODUCTION` abaixo são históricos: foram superados pelo pacote Master v1 `READY` registrado no catálogo. Assets em legado pixel art (AD-002).


O conceito recebeu aprovação do Game Director para iniciar a pixel art. Os dois quadros estão em `IN_PRODUCTION`, aguardando avaliação visual. A [prancha de comparação](../../../art-dev/characters/tower-recruit/archive/tower-recruit-pose-study-v1-board.png) mostra as poses a 4× e a 1× sobre uma casa do protótipo, com Bastion na mesma escala. A arte do Recruta está em arquivos independentes do atlas.

| Pose | Arquivo | Leitura em 64 × 64 |
| --- | --- | --- |
| Repouso | [tower-recruit-idle-pose-v1.png](../../../art-dev/characters/tower-recruit/archive/tower-recruit-idle-pose-v1.png) | Espada baixa em uma mão, peito de prata estreito e lenço telha. Silhueta opaca de (8, 2) a (43, 62). |
| Antecipação do Golpe Certeiro | [tower-recruit-special-attack-pose-v1.png](../../../art-dev/characters/tower-recruit/archive/tower-recruit-special-attack-pose-v1.png) | Pernas firmes e duas mãos junto ao punho acima da testa, com a lâmina projetada para trás. Silhueta opaca de (15, 2) a (46, 62). |

O [repouso v2](../../../art-dev/characters/tower-recruit/archive/tower-recruit-idle-pose-v2.png) está aprovado como referência da guarda em 64 × 64, RGBA transparente. A espada permanece na mão direita e a esquerda fica vazia e erguida em guarda, afastada do cinto. Os pés se apoiam em `y = 62`. O repouso v1 serve para comparação.

Os dois PNGs são RGBA com alfa 0 ou 255 e ponto de apoio (32, 62). A pose de repouso usa 33 cores opacas e a antecipação usa 34. Ambas usam a mesma paleta. Para avaliar, visualizar por vizinho mais próximo. O timing e os desenhos de impacto e recuperação permanecem para a etapa de animação. A comparação a 1× preserva a diferença de postura, mas as duas mãos quase se unem visualmente no punho.

**Origem.** Estudo produzido pelo Artist com ImageGen a partir da [referência conceitual do Recruta](../../../art-dev/characters/tower-recruit/concept/tower-recruit-concept-v1.png). Depois da geração, a finalização em grade nativa usou amostragem de cor mediana por célula, paleta compartilhada e corte binário do alfa. Arquivos de saída verificados por leitura dos pixels. Sem licença específica registrada para o estudo.

**Instruções de geração.** Desenhar duas poses inteiras do mesmo jovem recruta humano em pixel art detalhada e fundo transparente, vista elevada a três quartos olhando à direita, cabelo castanho com mecha solta, lenço telha, peitoral simples de prata, mangas escuras, botas de couro e uma espada reta de aço. No repouso, espada para baixo e mão livre junto ao cinto. Na antecipação, firmar os pés e mostrar ambas as mãos no punho à altura da testa e a lâmina erguida para trás. Manter escala e equipamento consistentes, massas de cor legíveis e espaço ao redor da lâmina.

**Referência frontal para PixelLab.** A [T-pose do Recruta](../../../art-dev/characters/tower-recruit/concept/tower-recruit-tpose-v1.png) está aprovada como referência. A tela e a caixa envolvente da figura medem 64 × 64 pixels, em PNG RGBA com alfa binário. Os braços se estendem horizontalmente e os pés ficam separados. A mão vazia deixa o contorno livre para o rig. O Artist usou ImageGen com a miniatura da prancha conceitual e o repouso v1 como referências, depois finalizou a imagem na grade nativa, com a paleta do repouso complementada para o rosto e o metal.

### Repouso animado em guarda

O Artist produziu a folha de repouso animado (arquivo removido) a partir do repouso v2, com a T-pose como referência de identidade. Estado `IN_PRODUCTION`, proposto para avaliação do movimento. O GIF de visualização a 4× (arquivo removido) mostra a sequência em repetição.

| Quadro | Movimento |
| --- | --- |
| 00 (arquivo removido) | Guarda de base, cópia exata do PNG de repouso v2. |
| 01 (arquivo removido) | Peito inicia a inspiração e a mão livre sobe levemente. |
| 02 (arquivo removido) | Cabeça e lenço acompanham o peito no alto da respiração. |
| 03 (arquivo removido) | O peito retorna primeiro e a mão livre termina o gesto na passagem para 00. |

**Origem do movimento.** ImageGen foi usado para estudar o ponto alto da inspiração com a espada baixa, o apoio dos pés fixo e a mão livre acompanhando o peito. A animação final desloca partes do desenho aprovado em até um pixel na grade nativa. Os quatro PNGs usam a mesma paleta, transparência com alfa 0/255 e apoio em (32, 62).

**Uso futuro no Godot.** Recortar a folha de 256 × 64 em quatro células de 64 × 64, da esquerda para a direita, sem margem ou espaçamento. Começar com repetição a 4 quadros/s (1 segundo por ciclo), filtro Nearest e mipmaps desativados. Ao avaliar na arena, conferir se a oscilação vertical aplicada pelo protótipo combina com a respiração desenhada.

### Repouso v2 em vista elevada

O Artist redesenhou a pose-base em vista oblíqua de cima, usando o repouso aprovado e a T-pose como referências de identidade. O cabelo e as ombreiras mostram suas faces superiores. O tronco fica encurtado pela perspectiva e as botas apoiam-se em alturas diferentes na imagem. O [GIF de comparação a 1×](../../../art-dev/characters/tower-recruit/archive/tower-recruit-idle-v2-preview.gif) põe o primeiro ciclo à esquerda e o novo à direita sobre o mesmo piso. Estado `IN_PRODUCTION`, para avaliação do Game Director.

A mão da espada sobe junto com o ombro na inspiração. A lâmina gira ligeiramente em torno do punho e volta à guarda baixa na expiração. A mão livre acompanha a caixa torácica e os joelhos absorvem a transferência de peso. A [folha v2](../../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-sheet.png) contém quatro quadros contíguos de 64 × 64, PNG RGBA de alfa binário, referenciados ao apoio (32, 62). As botas permanecem no lugar. Avaliar a 4 quadros por segundo com repetição e filtro Nearest.

| Quadro | Ponta da espada (x, y), em pixels |
| --- | --- |
| [00](../../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-00.png) | (5, 56) |
| [01](../../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-01.png) | (3, 53) |
| [02](../../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-02.png) | (3, 51) |
| [03](../../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-03.png) | (5, 54) |

**Origem.** ImageGen produziu o estudo com a orientação «câmera elevada de tabuleiro, recruta olhando na diagonal para a parte inferior direita, topo do cabelo e ombros visíveis, pernas encurtadas pela perspectiva, guarda aberta com espada baixa». Os quadros foram finalizados com rotação da lâmina junto ao punho, deslocamentos articulados de braço, tronco e pernas e amostragem em grade nativa com paleta comum.

### Ataque básico do Recruta

A [folha de ataque básico](../../../art-dev/characters/tower-recruit/archive/basic-attack-v1/tower-recruit-basic-attack-v1-sheet.png) reúne seis quadros contíguos de 64 × 64, sem margem ou espaçamento, em PNG RGBA transparente. Os quadros individuais `00` a `05` ficam no mesmo diretório. O GIF de avaliação (arquivo removido) mostra o gesto em movimento e sobre o piso. Estado `IN_PRODUCTION`, sujeito à avaliação visual.

A sequência começa na guarda aprovada, prepara um corte lateral com uma mão, mostra o contato no quadro `03` e retorna à guarda. A câmera permanece na vista oblíqua de cima do repouso v2. Este ataque é distinto do Golpe Certeiro, que usará as duas mãos e um corte vertical. Para integração futura, recortar em seis células da esquerda para a direita, manter filtro `Nearest` e sincronizar o impacto com o quadro `03`; duração e FPS finais dependem da implementação e do teste em jogo. Nenhuma animação foi configurada no Godot nesta etapa.

### Ataque básico v2 — passada e corte lateral

A prévia animada (arquivo removido) mostra o Recruta a 4× e na escala nativa sobre uma casa. Na preparação, ele se apoia na perna de trás e puxa a mão da espada para fora da silhueta. O pé dianteiro avança, o quadril conduz o giro e a mão livre se abre como contrapeso. A lâmina ganha um rastro claro no terço inferior da figura e solta faíscas douradas no encontro. O lenço continua o movimento durante a freada. Estado `IN_PRODUCTION`, em avaliação visual.

A [folha v2](../../../art-dev/characters/tower-recruit/archive/basic-attack-v2/tower-recruit-basic-attack-v2-sheet.png) tem nove células RGBA de 64 × 64 distribuídas em três colunas e três linhas. Ler da esquerda para a direita, de cima para baixo, com filtragem `Nearest`, sem margem ou espaçamento. Os PNGs individuais usam o mesmo prefixo e os índices `00` a `08`. Os extremos retomam o desenho da guarda aprovada. O quadro `03` mostra a aceleração e o `04` é o único contato. No GIF, a saída da guarda recebe uma pausa de 400 ms para facilitar a leitura em repetição. Os desenhos `01` a `08` duram respectivamente 90, 120, 50, 90, 50, 80, 100 e 150 ms. A sincronização de jogo permanece em aberto.

**Origem e referência.** ImageGen integrado, a partir do quadro `00` do idle v2. Instrução de arte: «Nove poses em vista elevada a três quartos. Espada em uma mão. Recolher na perna traseira, dar um passo, girar quadril e ombro, cortar atravessando o corpo, frear e recuperar a guarda. Rastro prateado abaixo do rosto, três faíscas na ponta e a silhueta completa em cada célula». Finalização em grade nativa, com a paleta do idle e tons adicionais no rastro e contato. Sem registro separado de licença.

### Ataque básico v3 — corte diagonal a partir do ombro

O Recruta flexiona os joelhos, leva a espada ao ombro e ergue a mão direita durante a preparação. O tronco gira para a frente com o braço no quinto desenho. O sexto marca o contato, o sétimo termina o corte junto à perna dianteira e os dois últimos recuperam a guarda. A prévia animada (arquivo removido) mostra a sequência ampliada e na resolução nativa. Estado `IN_PRODUCTION`, em avaliação visual.

A [folha de 192 × 192](../../../art-dev/characters/tower-recruit/archive/basic-attack-v3/tower-recruit-basic-attack-v3-sheet.png) contém nove quadros de 64 × 64 com alfa binário. A leitura segue as linhas de três células, da esquerda para a direita. A origem de apoio é (32, 62). Os quadros individuais usam índices de arquivo `00` a `08`. O contato corresponde ao arquivo `05`. No GIF, os nove desenhos duram 280, 110, 120, 150, 60, 50, 90, 140 e 170 ms respectivamente, incluindo a pausa entre exibições.

**Origem.** Animação por articulação e recomposição dos pixels do [idle aprovado](../../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-00.png). O punho e a lâmina descrevem a trajetória com a paleta do personagem. O primeiro e o último desenhos reproduzem o mesmo idle pixel a pixel. A amostragem por vizinho mais próximo mantém as bordas duras e o contato dos pés com o chão.
