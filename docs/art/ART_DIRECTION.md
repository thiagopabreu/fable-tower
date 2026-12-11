# Direção artística — histórico ART-001

> **Status: documento histórico.** A identidade artística, a perspectiva, as referências oficiais, cartas, HUD, cenários e paleta vigentes estão na [Art Bible](ART_BIBLE.md). A técnica de renderização está fixada em [AD-002](ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo). Este arquivo preserva o diagnóstico ART-001 (revisão `908937a`) e escolhas do Game Director ainda não cobertas pela Art Bible. Em caso de conflito, prevalecem a Art Bible e o [registro de decisões](ART_DECISIONS.md).

## Escolhas do Game Director

Escolhas ainda não cobertas pela Art Bible.

| Aspecto | Escolha |
| --- | --- |
| Plataforma | PC, com composição pensada para desktop. Resolução mínima, proporções de tela e ampliação dos sprites permanecem em aberto. |
| Tom do encontro final | A subida tem o tom de uma fábula misteriosa (ver identidade no cap. 4 da Art Bible). A solenidade é a intenção para o encontro final da versão futura. |
| Proporções e progressão visual | Criaturas mais fracas têm proporções mais naturais e simples. A estilização cresce conforme a força e a posição da criatura na progressão. O exagero é pontual e incide nos traços que melhor comunicam a identidade de cada criatura. |
| Foco dos detalhes | O foco depende do conceito. A arma recebe destaque quando diferencia a criatura ou é central para suas habilidades. Quando a identidade vem do personagem como conjunto, o destaque pode vir das roupas, do estilo e da silhueta geral. A quantidade de focos depende de cada desenho. |
| Parentesco visual | Criaturas podem compartilhar formas, materiais ou outros traços quando a semelhança fizer sentido para seus conceitos. A decisão é caso a caso (complementa o cap. 9 da Art Bible sobre facções). |
| Contornos e sombreamento (legado pixel art) | O contorno é seletivo e reforça os trechos em que a silhueta pode se perder sobre o piso ou o cenário. As sombras formam massas legíveis. Transições de tom ficam localizadas onde ajudam a distinguir materiais. Aplicação a novos assets 2D ilustrativos a revalidar no piloto. |

O Game Director ilustrou a gradação visual com um **goblin simples de 1 mana** e um **cavaleiro rúnico real de 3, 4 ou 5 mana**. A mana faz parte desses exemplos conceituais. A inclusão das criaturas no elenco, os custos efetivos e o balanceamento dependem de decisões próprias de Game Design. [Elenco do protótipo no GDD](../game-design/game-design-document.md#creature-roster)

## Baseline histórico do protótipo

Escolhas registradas para o cenário único do protótipo. Servem como baseline de comparação; a direção vigente de cenários, tabuleiro e paleta está nos caps. 6 a 8 da [Art Bible](ART_BIBLE.md).

| Aspecto | Registro |
| --- | --- |
| Arte das criaturas (superada por AD-002) | Pixel art detalhada em tela nativa de 64 × 64 pixels por sprite e quadro, com áreas transparentes para silhueta, alinhamento e margem da pose. Assets existentes nesse padrão são legado preservado. |
| Cenário | Cenário compartilhado entre os andares nesta versão. A torre noturna e a plataforma suspensa são a base da ambientação descrita no GDD. [GDD](../game-design/game-design-document.md) |
| Materiais e base cromática | A plataforma combina pedra cinza-ardósia e ferro grafite. Um azul noturno discreto fica no fundo. O bronze é reservado a elementos cerimoniais e contrasta com a base. |
| Iluminação | A cor e a luz variam conforme o lugar, o andar e os eventos, com as mudanças concentradas no fundo e nas bordas do cenário compartilhado. A área jogável conserva contraste estável para que os sprites e os sinais de combate permaneçam legíveis. |
| Ornamentação | Os ornamentos se concentram nas bordas da plataforma. As casas são as células jogáveis do tabuleiro. A superfície das casas favorece a leitura da grade, das criaturas e dos sinais de combate. |
| Exemplos de *Songs of Conquest* | Recepção favorável ao cavaleiro de Arleon e ao sábio Rana: silhuetas distintas e detalhes agrupados em armadura, crista e equipamento. [Cavaleiro de Arleon](https://images.squarespace-cdn.com/content/v1/5cd3e3917046805e4d6700e3/1623240795246-AJJZV0WTLTD39VAFI5DG/ArleonKnight.gif) · [Sábio Rana](https://images.squarespace-cdn.com/content/v1/5cd3e3917046805e4d6700e3/1623240825187-HUSCCEBH3U07ZCAQV1QZ/RanaSage.gif) |
| Cartas e HUD de preparação (ver Art Bible, cap. 12-13) | As ofertas devem ter leitura imediata de cartas verticais, cada uma com retrato da criatura, nome e custo visível. O primeiro estudo foi considerado visualmente genérico, com ofertas que se pareciam com pequenos controles. *Slay the Spire* é referência funcional para a hierarquia entre a ilustração, o custo e o texto de cada carta, para a leitura da mão e para a distinção entre os recursos disponíveis e a ação principal. Fable Tower terá composição e arte próprias. [Capturas oficiais de Mega Crit](https://www.megacrit.com/press-kits/slay-the-spire/#images) |
| Estudo de HUD de preparação | [references/preparation-hud-study.png](references/preparation-hud-study.png): **estudo conceitual; não fixa layout (Art Bible cap. 13).** Três cartas verticais no canto inferior esquerdo, mana e renovação acima da mão e ação principal no canto inferior direito, avaliados positivamente como ponto de partida. O primeiro estudo de ofertas, anterior a este, foi considerado visualmente genérico. Nomes, valores, posição e quantidade são ilustrativos. |
| Arte existente | Os assets do protótipo são provisórios e servem para observar o funcionamento e os problemas de leitura do jogo. [Catálogo](ASSET_CATALOG.md) |

### Enquadramento observado no protótipo

O protótipo desenha uma grade em losangos em vista fixa 2D, com a arena à esquerda, as sinergias à direita e as ofertas na parte inferior durante a preparação. Os losangos são achatados. A configuração atual está documentada nos [Padrões técnicos](VISUAL_STANDARDS.md). Ângulo, proporção, escala e posição da arena no quadro serão validados no piloto (Art Bible cap. 5).

## Pendências de pré-produção

Registro histórico da ART-001. Parte delas foi absorvida pela Art Bible (caps. 12, 13 e 20); as demais seguem abertas.

- Definir o desenho de cada criatura, aplicando a gradação visual e o acabamento acordados. Avaliar proporções, semelhanças entre criaturas e legibilidade em escala de jogo e em formações densas.
- Desenvolver as variações de cor e luz por contexto e definir o desenho dos ornamentos nas bordas. O ritmo das mudanças e o eventual agrupamento de andares foram adiados. A versão futura prevê uma torre com mais de dez andares, com a quantidade total ainda em aberto.
- Definir o tratamento de luz do sino do Bell Guardian e dos encontros com chefes. O encontro final da versão futura é previsto para outro chefe. Avaliar o contraste das criaturas e dos sinais de combate sob diferentes luzes.
- Definir o acabamento visual da HUD e das cartas, incluindo molduras, tipografia, cores, ornamentos e ícones.
- Definir resolução mínima, requisitos de acessibilidade e prioridades de feedback. Procedência, licença e editáveis permanecem pendências de produção. [Catálogo](ASSET_CATALOG.md#origem-licença-e-ferramentas)

## Protótipo auditado na ART-001

Fable Tower é um auto-battler de fantasia para um jogador. No protótipo, a formação sobe dez andares numa plataforma suspensa, com Bell Guardian como chefe do décimo andar e último encontro dessa versão. Na preparação, o jogador lê as ofertas e posiciona aliados. No combate automático, precisa acompanhar quem ataca, quem recebe dano, quem permanece vivo e quais sinergias estão ativas. A preparação seguinte reaproveita sobreviventes e sua vida restante. [GDD](../game-design/game-design-document.md) · [Mecânicas](../game-design/mechanics.md)

| Elemento | Observação |
| --- | --- |
| Estilo | Criaturas em pixel art de alto detalhe, piso de pedra texturizado e ornamentado, silhuetas planas de torres e UI com molduras, gravuras e títulos serifados. As criaturas têm acentos de cor mais saturados que o cenário noturno. |
| Perspectiva | Vista fixa em 2D. O tabuleiro é isométrico na linguagem do GDD e usa projeção dimétrica com losangos de 144 × 68 unidades locais e passos diagonais de 72 × 34. As criaturas exibem uma pose orientada por espécie sobre esse plano, sem câmera 3D, rotação ou mudança de orientação por movimento. |
| Ambientação | Céu azul-escuro, lua crescente, torres em duas camadas, correntes e travessas do elevador. A subida move o cenário e o tabuleiro discretamente. |
| Formas e iluminação | Pedra com bordas escuras, ornamentos circulares ou estrelados e volumes com luz pintada. Criaturas se distinguem por silhuetas como armadura e escudo, quadrúpede flamejante, figura espectral e chefe em forma de sino. Tons claros e quentes de metal contrastam com contornos escuros. A lua e o brilho são desenhados em 2D. |
| Hierarquia | Tabuleiro e criaturas à esquerda, leitura de sinergias na área direita, ofertas e ações embaixo na preparação. O retrato reutiliza o sprite de repouso. Vida, marca, seleção, trilha e clarão são as principais pistas junto às peças. |

Fontes de implementação. [Cena principal](../../main.tscn) · [Arena e TileSet](../../scenes/Arena.tscn) · [Desenho da arena](../../scenes/Arena.cs) · [Skyline](../../scenes/Skyline.cs) · [HUD](../../scenes/ExpeditionHud.tscn)

## Diagnóstico de legibilidade

A inspeção gráfica cobriu três capturas da preparação e do combate do piso 1 em 1280 × 720, com semente 32. Nessa amostra, o piso turquesa e o vinho delimitam visualmente as áreas iniciais, as criaturas se destacam pelo contorno e pela cor, e as barras distinguem inimigos por losango e vermelho. No combate, as peças atravessam as duas áreas.

| Constatação ou risco | Base | Proposta para avaliação |
| --- | --- | --- |
| A textura e os símbolos dourados competem com detalhes pequenos. As áreas escuras de Wraith têm pouco contraste local sobre a família vinho. | Visível no piso 1. | Comparar a leitura da mesma cena com menos contraste nos ornamentos ou um contorno mais legível. Testar se a diferença entre as duas áreas permanece clara. |
| Peças próximas podem se sobrepor. As barras se deslocam para cima para evitar colisão entre elas, e a inspeção prioriza o retângulo da peça à frente. | Dois Bastions se encobrem parcialmente na captura. A associação das barras permaneceu legível nesse caso. O teste de clique usa um retângulo de 46 × 75 unidades para todas as espécies. | Usar formação cheia, incluindo o chefe maior, para testar reconhecimento e seleção, com atenção à associação entre barra e criatura. |
| A cor do piso mostra o lado inicial, mas a linha de frente e sua defesa persistente têm pouca sinalização direta. Os realces aparecem para a casa sob o cursor e a casa de origem do arraste. A defesa aparece na ficha. | Inspeção estática de arena e ficha. | Avaliar uma pista de forma ou texto para a linha de frente e medir se o jogador entende que a defesa acompanha a unidade depois que ela se move. |
| Marca e sinergia têm semânticas diferentes. O losango dourado indica presença de uma marca, mas as três marcas têm o mesmo indicador. Os emblemas da HUD informam grupos e contagens, mas a associação a cada unidade depende da ficha. | Inspeção estática. | Testar se ícones pequenos ou sinalização contextual comunicam a marca específica e a unidade vinculada sem ocupar as áreas das barras. |
| O terceiro ataque do Bell Guardian usa as mesmas trilhas e clarões dos ataques comuns. Pistas simultâneas podem se cruzar em uma formação cheia. | Efeito e desenho confirmados em código. Piso 10 fora da amostra visual. | Avaliar um sinal de área que explique o dano secundário, com forma ou movimento reconhecível mesmo sem a cor. A duração e o momento do sinal dependem de alinhamento com Game Design. |
| Traços de 1–2 unidades, texto de 12–15 e losangos pequenos podem perder definição em escala reduzida. A ampliação uniforme pode assumir valores fracionários entre pixels. | Risco técnico. A amostra verificou somente 1280 × 720, sem medir contraste ou conforto de leitura. | Validar tamanho mínimo, escalas fracionárias e formatos de tela definidos pelo Game Director. Incluir simulações de daltonismo e testes de movimento reduzido. |

Referências. [Arena e barras](../../scenes/Arena.cs) · [Área clicável](../../scenes/BoardInteraction.cs) · [Ficha](../../scenes/CreatureSheet.cs) · [Sinergias](../../scenes/ExpeditionHud.cs) · [Ataques](../../combat/CombatSimulation.cs)

## Limitações

- A análise combinou documentação, leitura de cenas e código, inspeção dos vetores, análise de pixels dos PNGs e uma amostra gráfica. Casos de ocupação máxima, arraste, marcas, ficha, subida, resultados e chefe, outras resoluções e dispositivos ainda exigem validação visual.
- O GDD, as mecânicas e o registro de decisões descrevem o protótipo. `balacing.md`, `bug-to-report.md` e `progression.md` estavam vazios. Na auditoria inicial, não foram localizadas paleta-mestra ou informações de autoria e licença dos arquivos no repositório. As referências selecionadas na discussão posterior estão registradas acima.
- A leitura bruta do atlas revela RGB cinza sob alguns pixels de alfa zero. O retângulo cinzento que aparece em visualizadores que expõem esse RGB não apareceu nas capturas do jogo.

Ver também [Art Bible](ART_BIBLE.md) · [Padrões técnicos](VISUAL_STANDARDS.md) · [Catálogo](ASSET_CATALOG.md) · [Animação](ANIMATION_GUIDELINES.md).
