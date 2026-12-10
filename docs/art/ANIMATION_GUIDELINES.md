# Diretrizes de animação

Levantamento ART-001 do protótipo, revisão `908937a`. Os tempos abaixo descrevem a apresentação atual. As diretrizes de produção propostas nesta página dependem de aprovação e de alinhamento com o Game Design.  
Diretrizes permanentes de produção

As diretrizes desta seção aplicam-se à produção de novas animações. Os registros de implementação do protótipo são históricos e não substituem os padrões de produção aprovados.

### Perspectiva

Todas as animações de criaturas devem utilizar Elevated Three-Quarter View (perspectiva elevada em ¾), preservando a elevação da câmera durante movimentos e mudanças de orientação.

### Identidade visual

Todas as animações devem derivar do Master Sprite aprovado e respeitar a ficha de identidade individual do personagem.

Aplique o Identity Lock, preservando anatomia, proporções, paleta, equipamentos, vestimentas, escala e acabamento.

### Produção

- Priorize edição e transformação de assets aprovados.
- Utilize poses-chave antes dos quadros intermediários quando necessário.
- Reutilize movimentos compatíveis.
- Preserve a grade nativa de 64 × 64 pixels.
- Preserve as âncoras individuais aprovadas.
- Corrija inconsistências localmente sempre que possível.
- Gere prévias animadas para avaliação.
- Valide a identidade visual entre diferentes animações.

### Timing e sincronização

A quantidade de frames, FPS e duração devem ser definidos conforme as necessidades de cada movimento.

O timing visual não deve modificar unilateralmente as regras de gameplay.

Eventos de impacto, dano e demais efeitos devem respeitar os contratos funcionais aprovados.

### Validação

A validação deve considerar:

- Consistência com o Master Sprite.
- Continuidade entre animações.
- Perspectiva.
- Fluidez.
- Transferência de peso.
- Timing.
- Legibilidade em escala nativa.
- Legibilidade sobre o tabuleiro.
- Integridade técnica dos spritesheets.

Consulte os princípios permanentes do Artist e do Animator para requisitos complementares.

## Implementação atual

O atlas contém 20 recortes de 64 × 64 com alfa binário. Cada espécie tem uma pose de repouso, na linha 0, e uma de ataque, na linha 1. O pivô no tabuleiro é calculado a partir do centro da célula e da borda inferior da caixa de desenho. As 20 silhuetas têm limite inferior na linha local 62. Não foram encontrados clipes `AnimationPlayer`, `AnimatedSprite2D` ou `SpriteFrames` em uso. O desenho por quadro da arena escolhe a pose e aplica efeitos conforme o estado de combate. [Atlas](../../art/prototype/creature-atlas.png) · [Arena](../../scenes/Arena.cs)


| Estado                   | Frames, tempo e repetição observados                                                                                                                                                                                               | Alinhamento ou evento                                                                                                                         |
| ------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------- |
| Repouso                  | Um frame com oscilação vertical de até 2 unidades locais. A fórmula tem período aproximado de 1,50 s e deslocamento de fase por coluna.                                                                                            | A sombra permanece na âncora. Ficha e carta exibem o mesmo frame estático.                                                                    |
| Movimento no combate     | Sem sequência de caminhada. A mesma pose se desloca com a posição atual da criatura e mantém a oscilação.                                                                                                                          | A posição de combate é projetada sobre a grade; orientação, espelhamento e direções alternativas não mudam. O design atual usa 0,65 célula/s. |
| Arraste na preparação    | Sem frames adicionais. A peça recebe elevação visual de 7 unidades e é desenhada acima das outras.                                                                                                                                 | A sombra segue a posição arrastada, com realce na origem e na casa sob o cursor enquanto elegível.                                            |
| Ataque comum             | Um frame alternativo, exibido por até aproximadamente 0,28 s após um ataque em combate. A condição lê o cooldown e exige que já tenha ocorrido um ataque. Cada ataque pode reativá-lo.                                             | Impacto e início do feedback vêm do mesmo ataque resolvido. Não há antecipação ou recuperação desenhada em frames próprios.                   |
| Dano                     | Clarão quente na criatura atingida por até 0,22 s. A trilha procedural liga atacante e alvo por aproximadamente 0,22 s, com alfa decrescente.                                                                                      | O clarão e a trilha são registrados no impacto. A barra também reflete a vida atual.                                                          |
| Ataque especial do chefe | Sem sequência visual própria. A cada terceiro ataque, os alvos secundários geram a mesma trilha e o mesmo clarão dos demais golpes.                                                                                                | A simulação aplica todos os impactos correspondentes; a ficha do chefe explica a regra em texto.                                              |
| Invocação e morte        | Sem frames próprios. A unidade invocada entra na pose comum. Uma criatura derrotada deixa de ser desenhada ao perder toda a vida; sobreviventes e baixas aparecem nos painéis.                                                     | O estado já resolvido determina a presença da peça.                                                                                           |
| Oferta marcada           | Brilho procedural de duas varreduras na chegada de nova oferta marcada, com 0,85 s, pausa de 0,20 s e segunda varredura de 0,75 s. Não se repete continuamente.                                                                    | `Tween` altera o parâmetro de progresso do shader. A marca permanece pelo texto na carta e pelo losango depois da invocação.                  |
| Ambiente e subida        | Estrelas pulsam continuamente. A subida dura 2,2 s com barra de progresso, deslocamento das correntes, travessas e cenário, e excursão de até 18 unidades da plataforma. Há escurecimento perto da chegada e dissipação posterior. | Andar, troca da variante do piso e avanço da expedição são sincronizados na chegada.                                                          |


A lógica de combate avança a 60 passos por segundo. Como as poses são escolhidas pelo estado em execução, esse valor não define FPS de animação nem duração de cada recorte. [Mecânicas](../game-design/mechanics.md) · [Simulação](../../combat/CombatSimulation.cs) · [Trilha](../../combat/AttackTrace.cs) · [Ficha](../../scenes/CreatureSheet.cs) · [Carta](../../scenes/SummonCard.cs) · [Shader](../../scenes/CardGlow.gdshader) · [Subida](../../expedition/ExpeditionController.cs) · [Cenário](../../scenes/Skyline.cs)

## Diagnóstico

- A captura do combate no piso 1 mostra mudança de pose e clarão sem sacrificar a leitura das duas equipes nessa amostra. Peças próximas se cobrem parcialmente. A leitura de vários impactos simultâneos, da morte e do sino do chefe ainda precisa de observação em movimento com a formação preenchida.
- O alinhamento vertical inferior do atlas é uniforme. A largura e a altura opacas variam entre estados, em especial nas armas, galhadas e chamas. A passagem entre as duas poses pode parecer abrupta em algumas espécies e merece teste quadro a quadro em jogo.
- A animação junta recortes de pixel art, movimento com coordenadas fracionárias e efeitos suaves em desenho procedural. A consistência de contornos e a intensidade de clarões pedem validação em outras escalas e em uma sequência de combate mais longa.

## Diretrizes propostas para aprovação

1. Validar a leitura de **repouso, ataque e impacto** com o atlas atual antes de definir novas sequências. Registrar por estado a finalidade, número de frames, FPS visual, duração, loop, dimensões, pivô, direções, antecipação, recuperação e evento de sincronização.
2. Comparar um sinal visual próprio para o sino e uma confirmação curta de baixa com a apresentação atual. Aprovar o peso de cada efeito, o limite de clarão e uma variante de movimento reduzido em cenários com vários impactos.
3. Conservar a âncora de contato com o chão durante a revisão de silhuetas. Conferir transições com o sprite de repouso, sobre pisos das duas famílias e em composição com barras, ficha e cartas. Reservar direções extras e sequências de caminhada para casos em que melhorem leitura ou tenham uma necessidade confirmada.
4. Vincular o feedback de impacto a eventos reais da simulação. Qualquer antecipação do sino deve alinhar seu momento de início ao que o jogador pode inferir do terceiro ataque. Duração funcional, dano e intervalo de ataque pertencem ao Game Design. Limites de frequência dos efeitos e contagens de frames ficam em aberto até aprovação.

Ver também [Direção artística](ART_DIRECTION.md) · [Padrões visuais](VISUAL_STANDARDS.md) · [Catálogo](ASSET_CATALOG.md).