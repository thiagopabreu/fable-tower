# Arqueiro da Torre — continuidade da nova Master Sprite

> **Status (2026-12-11):** legado pixel art — referência de identidade preservada ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)).

Documento de retomada para Claude e Codex. Registra a direção vigente, o estado, as decisões, as pendências e os próximos passos da nova Master Sprite. Atualizar a cada etapa concluída; não apagar entradas do registro. O nome do arquivo foi mantido para não quebrar links.

## Direção vigente: Combat Ready Idle (desde 2026-12-10)

O GD descontinuou o conceito "Neutral Idle — Bow Lowered". As decisões geométricas da variante C, tomadas com base nele, foram desconsideradas. O histórico anterior está preservado na seção [Histórico](#histórico--neutral-idle--bow-lowered-descontinuado).

**Princípio:** o personagem está em repouso de movimento, mas não em repouso de combate. Está parado e pronto para lutar. O arco deve parecer uma arma pronta para uso, não um objeto carregado.

### Postura desejada (brief do GD)

- Arco sustentado à frente do corpo, dentro da área natural de atuação dos braços, de preferência inclinado na diagonal, em posição funcional de combate.
- Braço do arco parcialmente flexionado.
- Mão do disparo posicionada para facilitar o início da preparação do ataque.
- Corda em repouso, sem tensão adicional.
- Base firme de combate, com joelhos discretamente flexionados.
- Tronco e ombros atentos; cabeça voltada ao inimigo.
- Nada de pose exageradamente agressiva, de mira ou de disparo. A pose deve ser natural, funcional e sustentável como idle.

### Liberdade e restrições

- **Liberdade:** o Artist pode reconstruir braços, mãos, ombros, tronco e pernas. O Identity Lock preserva a identidade do personagem, não a pose do v1. A qualidade da postura vale mais que a posição exata dos pixels do v1.
- **Preservar integralmente:**
  - identidade visual, anatomia e proporções características;
  - equipamentos, vestimentas e o design original do arco;
  - paleta, materiais, iluminação e sombreamento;
  - 64 × 64 px, perspectiva ¾ elevada e o padrão dos documentos do Fable Tower.
- **Referências externas:** influenciam só a pose e a linguagem corporal. Não copiar os personagens.

### Referências do GD

| Imagem | Papel |
| --- | --- |
| 1 | O arqueiro atual: referência absoluta de identidade. |
| 2 | Linguagem corporal, posição dos braços, sustentação do arco e prontidão. |
| 3 | Posição natural do arco em uma postura base. |

**Confirmadas pelo GD em 2026-12-10.** As imagens ficam em `%APPDATA%/orca/agent-session-attachments/`. A licença e a origem não foram informadas, por isso não foram copiadas para o repositório e não podem virar asset.

| Imagem | Arquivo |
| --- | --- |
| 1 | Master v1 (`art-dev/characters/tower-archer/master/tower-archer-master-v1.png`) |
| 2 | `0359484b-6160-4635-8e89-a2a3b5adccb7/orca-paste-1796916504586-5ff1c58e-51a5-4951-8456-81f0dd142a4c.png`: folha de idle com arqueira de capuz verde e arco em diagonal à frente |
| 3 | `22f78b00-7fa4-435c-8879-d73a0ebb6dcf/orca-paste-1796916530565-01e0d960-e2fc-4ec6-920c-3653ade1ef70.png`: ranger de verde em postura base, com o arco ao lado |

A terceira imagem anexada (`62a2c412-…/orca-paste-1796916434016-….png`, arqueiro de capuz vermelho) não faz parte deste brief.

### Participação do Animator

Avaliar se a pose permite transição natural para esta cadeia:
1. idle de combate;
2. retirada da flecha da aljava;
3. encaixe da flecha;
4. elevação do arco;
5. tensionamento;
6. mira;
7. disparo;
8. recuperação;
9. retorno à Master.

A pose é origem e destino das animações, sem reposicionamentos abruptos nem correções anatômicas entre frames.

### Entrega e critérios de aprovação

- **Entrega:** três propostas genuinamente distintas, em base e peso, braços e sustentação do arco, não só em graus de inclinação. Cada uma aparece a 1×, a 5× com Nearest Neighbor e no cenário do jogo. O Artist justifica as decisões visuais; o Animator avalia a viabilidade como base de animação.
- **Critérios de aprovação:**
  - comunica prontidão imediatamente;
  - anatomia convincente;
  - empunhadura funcional;
  - silhueta legível a 64 × 64;
  - identidade preservada;
  - transições naturais;
  - não parece descanso;
  - não parece um frame de ataque já iniciado.

### Gates e workflow

| # | Etapa | Gate | Estado |
| --- | --- | --- | --- |
| 1 | Confirmar as imagens de referência 2 e 3 | — | Concluída · Y e Z |
| 2 | Requisitos de animação para a Master (Animator) | — | Concluída · lateralidade decidida pelo GD |
| 3 | Análise das referências e três propostas (Artist, com os requisitos do Animator) | — | **Concluída · propostas 1–3 em `combat-ready-v2/`** |
| 4 | Avaliação de viabilidade (Animator) e revisão conjunta | — | **Concluída · parecer apto para apresentação** |
| 5 | Apresentação ao GD e escolha da proposta | Gate 2 | **Concluída · GD aprovou 1 · Guarda Escalonada** |
| 6 | Consolidar a nova Master e o Identity Lock. O v1 oficial só é substituído com aprovação. | Gate 2 | **Concluída · Master v2 canônica e Identity Lock v2 registrados; v1 preservada como histórico** |
| 7 | Plano de animações | Gate 3 | **Não iniciado · não solicitado nesta etapa** |

### Requisitos de animação (Animator, 2026-12-10)

Os valores são estimativas sobre as medições do v1. O Animator assumiu o inimigo à esquerda; os pontos podem mudar conforme a decisão de lateralidade abaixo.

| Item | Alvo e motivo |
| --- | --- |
| Mão do arco | ≈(17,33), à frente do peito e 9 px abaixo do ombro. A elevação sobe ≈8 px sem cruzar o corpo. Fica a ≥3 px da aljava. |
| Cotovelo do arco | ≈(22,31), flexionado ≈140°. Estende até ≈170° na mira e cede na recuperação sem se reposicionar. |
| Arco | Diagonal de ≈25–30° com a vertical. Ponta inferior fora do corpo, a ≥3 px da bota. Vão madeira–corda ≥3 px. Só gira para a vertical na elevação. |
| Corda e mão do disparo | Corda em repouso, a ≥8 px da mão do disparo. A mão fica solta, a 4–6 px das penas da aljava, para um saque curto de ≈5 px. |
| Tronco, cabeça e base | Ombro do arco à frente e ombro do disparo recuado 1–2 px. Cabeça para o inimigo. Pivô (35,56) fixo. Joelhos com 10–15° de flexão. Quadril 1–2 px mais baixo. Peso ≈55% atrás. |

**Critérios de reprovação:**

| Leitura | Reprova se |
| --- | --- |
| Descanso | Arco vertical ao lado do corpo; mão do arco abaixo do quadril; joelhos estendidos; só tronco ou cabeça variando. |
| Ataque já iniciado | Mão na corda; flecha visível; arco acima do ombro; braço do arco a mais de 160°; queixo no ombro; corda tensionada. |
| Saltos entre frames | O saque cruza o antebraço ou o arco; um membro troca de camada; a bota se move mais de 1 px; o pivô muda; a ponta do arco bate na aljava ou na bota. |

**Famílias de solução propostas** (diferem por base, sustentação e mão do disparo):

| Família | Proposta | Avaliação do Animator |
| --- | --- | --- |
| Guarda escalonada | Passo curto, braço semiflexionado no ar, mão do disparo suspensa perto da aljava. | A mais equilibrada para a cadeia completa. |
| Guarda ancorada | Base compacta, cotovelo junto às costelas, arco em diagonal baixa, mão no cinto. | A mais sustentável, mas arrisca ler como descanso. |
| Guarda de passo à frente | Base funda, peso à frente, arco quase em elevação, mão do disparo junto à empunhadura. | A mais pronta, mas arrisca ler como ataque iniciado e tem o saque longo. |

### Decisões do GD para a Combat Ready (2026-12-10)

| Decisão | Efeito |
| --- | --- |
| **Arco e aljava passam para o lado direito da imagem.** | Altera a lateralidade do Identity Lock. O corpo segue em ¾ voltado à câmera, com a cabeça para os inimigos (acima e à direita). A mão do disparo passa a ser a do lado esquerdo da imagem. Formalizar no Identity Lock só na consolidação, após aprovação. |
| **A aljava continua no quadril do lado do arco**, agora o direito da imagem. | Saque cruzado: a mão do disparo atravessa a frente do ventre. |
| Imagem 2 = Y, imagem 3 = Z. | Ver "Referências do GD". |

Os requisitos do Animator acima foram estimados com o arco à esquerda e devem ser espelhados para o lado direito.

### Direção do inimigo e lateralidade (resolvida — ver decisões acima)

- **Onde estão os inimigos:** `combat/BoardLayout.cs` põe os aliados nas linhas de `FrontRow` em diante (linhas 2–3) e os inimigos nas linhas 0–1. A projeção em `scenes/Arena.cs:109` é `Screen(cell) = ((X − Y)·72, (X + Y)·34)`, com Y = linha. Cada linha em direção aos aliados desloca a tela para baixo e para a esquerda. Logo, **os inimigos ficam acima e à direita do arqueiro**.
- **O conflito:** o v1 segura o arco na mão do lado esquerdo da imagem, com o corpo em ¾ voltado à câmera. O disparo natural aponta para baixo e para a esquerda, oposto aos inimigos. Os ataques v1 do Codex mantiveram o arco à esquerda (`previews/tower-archer-animation-v1-board.png`). As três imagens anexadas seguram o arco do lado direito da imagem.
- **Opções:**
  1. Passar arco e aljava para o lado direito da imagem. Isso altera a lateralidade do Identity Lock.
  2. Manter o arco à esquerda e aceitar a direção de disparo para baixo e para a esquerda.
  3. Manter o arco à esquerda e girar o corpo para uma ¾ traseira. O rosto fica menos visível.
- **Saque:** a aljava no quadril do arco obriga a uma puxada cruzada de ≈6–8 px pela frente do ventre. O Animator considera que ela lê bem em ¾.

### Segurança dos arquivos

- O novo estudo vai para pastas novas: `art-dev/characters/tower-archer/master/combat-ready-v1/` e `art-dev/characters/tower-archer/source/combat-ready-v1/`.
- Em 2026-12-10, todos os arquivos de `art-dev/characters/tower-archer/master/`, mais `source/neutral-idle-v1/neutral_idle_study.py`, foram marcados como somente leitura. Os hashes conferem com os registrados:

| Arquivo | SHA-256 (16 primeiros) |
| --- | --- |
| `tower-archer-master-v1.png` | `777E5AC07557BBE5` |
| `v2-candidate/tower-archer-master-v2.png` | `67A676F3A032117F` |
| `v3-candidate/tower-archer-master-v3.png` | `463DF2BA502CE999` |
| `pose-study-v1/pose-a.png` · `pose-b.png` · `pose-c.png` | `166519A0AF1B7C2E` · `DCF66AE42E337AE8` · `C098C6470FFD031E` |
| `neutral-idle-v1/study-a.png` · `study-b.png` | `68164D61D1A11785` · `A458A7DBB86AB416` |
| `neutral-idle-v1/neutral-idle-study-v1-board.png` · `README.md` | `ACAE53638AAE037B` · `8243154CE896EA03` |
| `neutral-idle-v1/references/reference-board-v1.jpg` | `A5FE874CC1788FCA` |
| `source/neutral-idle-v1/neutral_idle_study.py` | `068A8450B668988A` |

- **Não executar `neutral_idle_study.py` sem `--check`.** O cabeçalho do script diz que A e B só são gravados se não existirem, mas `main()` regrava `study-a.png`, `study-b.png` e a prancha sem condição. O código da variante C ficou incompleto e não está ligado ao `main()`. O modo `--check` não grava nada.

### Regras

- Artist e Animator trabalham em conjunto em todas as etapas artísticas.
- Não substituir a Master oficial e não produzir animações sem aprovação do GD.
- Não reaproveitar como base as poses rejeitadas: v2, v3, o estudo Combat Ready A/B/C do Codex (`pose-study-v1`) e Neutral Idle A/B. O estudo Combat Ready anterior foi rejeitado porque as três poses mantinham o arco vertical ao lado do corpo e variavam só o tronco.

## Histórico — Neutral Idle — Bow Lowered (descontinuado)

As seções abaixo, até "Registro", pertencem à direção descontinuada e valem só como histórico. Continuam válidas a tabela "Estado das versões existentes" e as "Medições determinísticas do Master v1".

**Objetivo original:** uma Master em repouso neutro, com o braço do arco abaixado e a mão próxima à coxa.

**Estado final do workflow:**
- Referências R1–R8 aprovadas.
- Estudo v1 entregue com as variantes A e B (PROPOSED, sem revisão conjunta).
- Variante C interrompida antes de gerar imagem.

## Estado das versões existentes

| Versão | Estado | O que vale |
| --- | --- | --- |
| [Concept v1](tower-archer-concept-v1.md) | Aprovado · Gate 1 | Identidade do personagem |
| [Master v1](tower-archer-master-v1.md) · `art-dev/.../master/tower-archer-master-v1.png` | Aprovado · Gate 2 | Referência canônica de identidade: Identity Lock, paleta de 31 cores, 64 × 64 px, pivô (35, 56). **A postura não vale** para o repouso. |
| [Master v2](../archive/tower-archer-master-v2-candidate.md) | Rejeitado | Arco em diagonal atravessando as pernas. A madeira clara cortava a calça e lia como barra oblíqua, parecida com a espada do Recruta. |
| [Master v3](../archive/tower-archer-master-v3-candidate.md) | Só referência de identidade | Arco ainda erguido. Postura não aprovada. |
| [Estudo de postura A/B/C](../../../art-dev/characters/tower-archer/master/pose-study-v1/README.md) | Não aprovado | Mesma geometria de arco vertical centrado na mão, com variação só no tronco. Não usar como base. |
| [Neutral Idle A/B](../../../art-dev/characters/tower-archer/master/neutral-idle-v1/README.md) | Histórico · direção descontinuada | Preservado, somente leitura. Não usar como base. |
| [Animações v1](tower-archer-animations-v1.md) | Histórico, em correção | Não usar nesta etapa. |
| [Plano v2 (rascunho)](../archive/tower-archer-animations-plan-v2-draft.md) | Superado | Não usar nesta etapa. |

## Diagnóstico conjunto (Artist + Animator, 2026-12-10)

**Por que as tentativas anteriores continuaram com o arco erguido:**

- O arco tem cerca de 47 px, 81% da altura da figura, e fica centrado na mão. Sobram cerca de 23 px de madeira acima da empunhadura.
- A mão ficou entre o peito e o cinto (y ≈ 29–31). O cotovelo está flexionado entre 90° e 110°, e o antebraço fica quase horizontal, "apresentando" o arco.
- Com isso, a ponta superior chega à altura do rosto ou das orelhas, 6–10 px acima do ombro, e emoldura a cabeça.
- O D do arco fica aberto para a câmera, 8–12 px fora do tronco, no plano de mira. O freixo claro puxa o olhar para cima.
- **Restrição real:** com um arco vertical de 47 px e a mão na coxa, a ponta inferior passa da sola (y ≈ 61). Para não atravessar o chão, a mão subia. Todas as variantes mantiveram essa geometria.

**Restrições anatômicas propostas para o repouso:**

- Úmero a no máximo 10° da vertical, sem encolher o ombro.
- Cotovelo com flexão de 15° a 30°, punho neutro.
- Empunhadura na coxa, cerca de 6 a 8 px abaixo da posição atual. As estimativas variam entre y ≈ 36–38 (Animator) e y ≈ 42 (Artist) e serão medidas no estudo.
- Ombro do arco 1–2 px mais baixo, com o topo da manga ainda visível na vista elevada.
- Separação por pixel escuro entre antebraço, protetor e madeira.
- Vão entre madeira e corda de pelo menos 2 px. Visto de perfil, o arco vira o cajado do Mago.
- Madeira por fora da perna, com vão de pelo menos 2 px. Nunca cruzar as pernas, como na v2.

**Formas de resolver o comprimento do arco sem erguer a mão (combináveis):**

| Forma | Prós | Contras |
| --- | --- | --- |
| Inclinação no plano (15–25°, ponta superior para fora do corpo) | Sem contato com o chão. Combina com o balanço do idle. | A ponta inferior precisa ficar a ≥ 3 px das pernas. Inclinar para o corpo repete a v2. |
| Giro em profundidade (10–30°, ponta superior para a câmera) | Encurta o arco na tela em 10–20%. Acompanha a vista ¾. | Acima disso, corda e madeira se fundem. |
| Ponta inferior apoiada no chão, ao lado da bota | Leitura clara de repouso. O ataque vira um gesto natural de levantar. | Pode parecer bengala. Exige um ponto de contato limpo. |
| Porte horizontal | Mão realmente baixa. | Colide com a perna e a aljava. Perde o crescente. |
| Encurtar o arco para cerca de 38–40 px | Resolve a geometria. | Altera o Identity Lock. Exige decisão do GD. |

**Recomendação técnica:** inclinação no plano mais giro leve em profundidade, mantendo os 47 px. Ponta no chão só se necessário. É uma recomendação, ainda não decidida pelo GD.

## Referências reais (etapa 1)

Prancha: [`reference-board-v1.jpg`](../../../art-dev/characters/tower-archer/master/neutral-idle-v1/references/reference-board-v1.jpg) (SHA-256 `A5FE874CC1788FCA258702D208BB2161F047731A14F93DA4916B0EF28BFBE3B0`). É uma montagem de recortes dos arquivos abaixo, todos do Wikimedia Commons, com licença livre ou domínio público. Uso restrito ao estudo de postura: não copiar roupa, rosto, cor ou equipamento.

| # | Abordagem | O que observar | Fonte e licença |
| --- | --- | --- | --- |
| R1 | Braço pendente, mão na coxa | Braço totalmente solto, mão na coxa. Arco inclinado para fora com a ponta inferior junto ao pé. | [Archer Women (8368891196)](https://commons.wikimedia.org/wiki/File:Archer_Women_(8368891196).jpg) · A. Omer Karamollaoglu · CC BY 2.0. Mulher de colete laranja. |
| R2 | Arco inclinado fora do corpo | Vista de costas, mão na altura da coxa. O arco desce em diagonal longe das pernas. | [Paro Archery 10](https://commons.wikimedia.org/wiki/File:Paro_Archery_10_(23711581962).jpg) · Chuck Moravec · CC BY 2.0 |
| R3 | Arco vertical, ponta no chão | Arco ao lado do corpo, ponta inferior no chão junto à bota, ponta superior na altura do ombro. | [Paro Archery 9](https://commons.wikimedia.org/wiki/File:Paro_Archery_9_(23737553281).jpg) · Chuck Moravec · CC BY 2.0 |
| R4 | Braço relaxado, ponta no chão | Mão no quadril, cotovelo quase estendido, peso distribuído. | [Paro Archery 8](https://commons.wikimedia.org/wiki/File:Paro_Archery_8_(23193187253).jpg) · Chuck Moravec · CC BY 2.0. Homem sorrindo, em primeiro plano. |
| R5 | Ponta apoiada no chão (histórico) | Arco vertical apoiado no chão. A mão está na cintura, mais alta que o alvo; usar só pelo apoio do arco. | [Chief Standing Bear](https://commons.wikimedia.org/wiki/File:Chief_Standing_Bear_(possibly_Luther_Standing_Bear)_full-length_portrait,_standing,_facing_slightly_left,_holding_bow_and_arrows_LCCN95510244.jpg) · Library of Congress · domínio público |
| R6 | Câmera elevada | Visto de cima e de trás, o braço desce estendido e o arco fica vertical ao lado do corpo. | [Aida Roman & Mariana Avitia](https://commons.wikimedia.org/wiki/File:Aida_Roman_%26_Mariana_Avitia_(7745091164).jpg) · Andy Rogers · CC BY-SA 2.0. Arqueira de pé. |
| R7 | Câmera elevada | Braço estendido para baixo e à frente, mão na altura do quadril, ponta inferior perto do gramado. Visto de cima. | [Archery at the 2012 Summer Olympics (8142512216)](https://commons.wikimedia.org/wiki/File:Archery_at_the_2012_Summer_Olympics_(8142512216).jpg) · Tom Page · CC BY-SA 2.0. Arqueira à direita. |
| R8 | Aljava de quadril e arco do mesmo lado | Como aljava, mão e arco se empilham no mesmo quadril. | [Hun Archer](https://commons.wikimedia.org/wiki/File:Hun_Archer.jpg) · Szabolcs Pásztor · CC BY-SA 4.0 |

**Limitações das referências:**

- Os arcos olímpicos (R6, R7) têm estabilizadores e mira, e os arcos butaneses (R2–R4) são mais longos que o do Arqueiro. Valem a relação entre braço, mão, chão e arco, não o equipamento.
- Nenhuma foto reproduz exatamente a câmera do tabuleiro. R6 e R7 são as mais próximas da vista elevada.

**Descartadas na triagem:**

- Arqueiros em tração ou mira (Kyudo World Cup, Ishi, Naadam).
- Arco cruzando o corpo em diagonal, como na v2 (Archer Women, quadro da arqueira de azul).
- Fotos com o arqueiro pequeno demais no quadro.

## Decisões do Game Director

| Data | Decisão |
| --- | --- |
| 2026-12-10 | **Referências R1–R8 aprovadas** sem alterações. |
| 2026-12-10 | **Arco mantém cerca de 47 px.** O comprimento se resolve com inclinação, giro em profundidade ou apoio no chão. O Identity Lock não muda. |
| 2026-12-10 | **Aljava continua no quadril do lado do arco**, como no Identity Lock. Mão, protetor, arco e aljava se separam por camadas e contornos. |

**Inferência a confirmar na etapa 5:** ao manter os 47 px, o GD aceita que a ponta superior chegue ao peito ou ao ombro. A pergunta não foi respondida explicitamente.

## Especificação do estudo (etapa 3, Animator)

Valores estimados visualmente pelo Animator. O Artist mede as âncoras no PNG v1 antes de desenhar e registra os valores reais no README do estudo. Origem no canto superior esquerdo; o arco fica à esquerda da imagem.

**Corpo comum às duas variantes:**

| Ponto | Posição e ângulo |
| --- | --- |
| Ombro do arco | (25, 23), 2 px abaixo do v1 |
| Cotovelo | (24, 31). Úmero ≈ 7° da vertical. |
| Punho | (21, 37) |
| Empunhadura | (20, 39). Flexão do cotovelo ≈ 20°, no máximo 30°. |

- O protetor fica no antebraço (y 32–36).
- A mão fica a pelo menos 3 px da aljava.
- A cava do colete desce 1–2 px junto com o ombro.
- O resto do corpo não muda em relação ao v1.

**Variantes do arco:**

| Variante | Inclinação no plano | Giro em profundidade | Pontas | Observação |
| --- | --- | --- | --- | --- |
| A (recomendada) | 8°, ponta superior para fora | 15°, ponta superior para a câmera | (12, 21) e (18, 57) | Ponta inferior flutua 3–4 px acima do piso, a ≥ 6 px da bota. |
| B | 3° | 12° | (14, 19) e (16, 59) | Ponta inferior apoiada no chão. A ponta superior fica 4 px acima do ombro e depende da inferência pendente. |

**Pontos em aberto, a resolver medindo o v1:**

- **Lado da corda.** Com a corda do lado do corpo, a ponta inferior cairia sobre a bota. O Animator propôs "D aberto para fora", com a madeira do lado do corpo. O Artist decide com base na medição.
- **Comprimento aparente.** O orquestrador corrigiu este critério. O arco mede cerca de 47 px ao longo da madeira; na tela, a distância de ponta a ponta fica em cerca de 37–41 px por causa do giro.

**Medições determinísticas do Master v1 (orquestrador, 2026-12-10).** Leitura pixel a pixel do PNG v1 com mapa de paleta. O validador reproduziu os valores da ficha: 1.108 pixels opacos, 31 cores, caixa (11,4)–(52,61) e o mesmo SHA-256.

| Região | Posição no v1 |
| --- | --- |
| Arco | Madeira por fora, x mínimo 11. Corda do lado do corpo, de (21,15) a (17,48). Pontas em y 8 e y 54, total de 47 px. Empunhadura em y≈31, na altura do peito. |
| Ombro do arco | Topo da manga em y≈23–24. Manga em x≈22–31, y 24–28. Borda externa em x≈23. |
| Cintura | Mão livre no cinto em y≈33–36. Laço verde em x 34–37, y 34–39. |
| Calça e coxa dianteira | A calça começa em y≈40. Coxa em y≈42–50, borda externa em x≈25–27. Joelho em y≈50–51. |
| Aljava | Penas em x 27–31, y 32–35. Couro em x 26–31, y 36–42. |
| Botas | Dianteira em x 23–30, y 53–61, sola em y=61. Sola da traseira em y≈52. |

**Consequência:** a empunhadura em y=39 da especificação deixa a mão na altura do cinto. Para cumprir "mão próxima à coxa", o alvo passa a ser y≈41–43. O Artist recebeu essa correção durante a produção.

**Separação entre as peças do lado do arco:**

- Ordem de camadas, da frente para trás: antebraço, mão, protetor, madeira, corda, aljava, coxa, perna e bota.
- Onde as peças se tocam, 1 px escuro as separa.
- A madeira fica a pelo menos 2 px da aljava e da coxa.
- O vão entre madeira e corda tem pelo menos 3 px no ponto mais aberto.

## Estudo v1 entregue (Artist, 2026-12-10)

Arquivos em `art-dev/characters/tower-archer/master/neutral-idle-v1/`:

- `study-a.png` e `study-b.png`;
- a prancha `neutral-idle-study-v1-board.png`;
- o `README.md`, com as medições;
- o script `source/neutral-idle-v1/neutral_idle_study.py`.

Status: PROPOSED, ainda sem a revisão conjunta.

**Corpo comum:**
- Empunhadura em (19, 42), no topo da coxa, com a mão em x 18–22, y 40–44.
- Úmero a 9,5° da vertical e cotovelo flexionado 17°.
- Mão a 3 px da aljava.
- O lado da corda foi invertido ("D aberto para fora"), porque com a corda do lado do corpo as pontas caíam sobre a aljava, a coxa e a bota.

| Variante | Pontas | Distância aparente | Giro | Leitura |
| --- | --- | --- | --- | --- |
| A | (9,28) e (14,58) | 30,4 px | ≈ 27° | A ponta superior fica no peito, mas o arco parece curto. Isso é um risco para o Identity Lock. |
| B | (11,24) e (12,61), no chão | 37,0 px | ≈ 18° | A ponta superior fica no ombro, como em R3 e R5. O Artist a recomenda. |

**Validação independente do orquestrador:**
- 64 × 64, alfa binário, 30 cores, todas da paleta v1, e uma única silhueta conexa.
- O v1 está inalterado.
- SHA-256 de A: `68164D61…D38D8C7`. SHA-256 de B: `A458A7DB…D5091000`.

**Riscos apontados pelo Artist:**
- A madeira e o antebraço se tocam em y 37–39.
- A 1×, o antebraço escuro some sobre a aljava.
- O vão de 5 px entre o braço e a cintura pode ler como ruído.

**R2 como alvo principal (decisão do GD, 2026-12-10).** O orquestrador concordou que a R2 é o alvo principal e propôs uma variante C baseada nela. O GD confirmou a variante C. A revisão conjunta vai comparar A, B e C tendo a R2 como alvo.

**Brief da variante C:**
- O corpo, o braço e a mão são os mesmos de A e B, com a empunhadura em (19, 42).
- O arco fica em diagonal "/". A ponta inferior vai para fora, à esquerda da bota dianteira, a pelo menos 3 px dela e perto do chão. O membro superior sobe para dentro e passa por trás da mão, do antebraço, da aljava e do quadril.
- Nenhum trecho visível do arco fica acima da cintura (y≈33), e nenhuma madeira clara cruza a calça ou a frente do colete.
- Precisam ficar legíveis a empunhadura, o membro inferior inteiro com a ponta, e a corda contínua até sumir atrás do corpo.

**Produção da C interrompida pelo GD (2026-12-10), antes de gravar qualquer imagem.** O Artist chegou a concluir a análise geométrica:

| Lado da corda | Resultado |
| --- | --- |
| Corda por fora | Rejeitado. A metade superior da corda subiria à frente do antebraço e do ombro (y≈23–33) e emolduraria o tronco. |
| Corda do lado do corpo, como no v1 | Escolhido. A corda sobe a partir da ponta inferior em ângulo raso (≈60°) e some atrás da coxa. A madeira vai da empunhadura até a ponta a ≈40°. O membro superior passa atrás da mão, da aljava e do quadril, e a ponta superior fica oculta perto de (40,37). A ponta inferior cai em ≈(4,59). Bastam ≈8° de giro. |

**Estado dos arquivos após a interrupção:**
- Os PNGs não mudaram. Master v1, A e B mantêm os hashes registrados.
- O script `source/neutral-idle-v1/neutral_idle_study.py` foi editado às 14:18 e passou de 19.200 para 29.967 bytes. Ele contém o protótipo da C, mas não foi executado nem verificado.
- **Antes de usar o script,** confirmar que ele ainda gera A e B byte-idênticos. Não executá-lo sobre a pasta do estudo sem essa verificação: ele regrava os PNGs e a prancha.

- **Composição da R2:** braço solto, mão na coxa e arco em diagonal "/". A ponta inferior vai para fora, ao chão, e a superior termina no quadril. O arco inteiro fica abaixo do peito.
- **Risco:** a R2 é parente próxima da v2, que foi rejeitada. A diferença é que na R2 o arco não atravessa as pernas: a ponta inferior fica fora da silhueta e a superior para no quadril do lado próximo.
- **Restrição de câmera:** a R2 foi fotografada de trás, na altura dos olhos. Com 47 px visíveis e a mão em y≈42, essa diagonal levaria a ponta superior ao peito, sobre o tronco. Para que ela termine no quadril, parte do membro superior precisa passar atrás da mão, do quadril e da aljava, ou ficar encurtada em profundidade.

## Próximos passos após a aprovação

1. Artist e Animator desenvolvem o estudo de postura numa pasta nova, `art-dev/characters/tower-archer/master/neutral-idle-v1/`. Sem tocar em v1, v2, v3 ou `pose-study-v1`.
2. O estudo usa a paleta e a identidade do Master v1, em 64 × 64 px, com alfa binário, vista elevada em ¾ e pivô (35, 56) a confirmar. Apresentar a 1×, ampliado com Nearest e sobre o piso da arena.
3. Revisão conjunta Artist + Animator, com critérios:
   - braço pendente e mão na coxa;
   - ponta superior no máximo na altura do ombro, salvo decisão em contrário;
   - arco fora das pernas;
   - crescente legível a 1×;
   - identidade preservada;
   - transição viável para o ataque, sem planejar a animação.
4. Apresentar ao GD. Só após a aprovação, consolidar a Master e atualizar a [ficha do Master](tower-archer-master-v1.md), o Identity Lock e o [catálogo](../ASSET_CATALOG.md).

## Como retomar

- Ler este documento, a ficha do Master v1 e as regras em `agents/artist.md` e `agents/animator.md`.
- Conferir a tabela do workflow: não avançar uma etapa bloqueada sem a aprovação registrada abaixo.
- Ferramentas usadas pelo Codex nas versões anteriores ficam em `art-dev/characters/tower-archer/source/`. Podem ser reaproveitadas, mas a pose deve partir das restrições anatômicas acima, não das poses anteriores.

## Registro

| Data | Responsável | Evento |
| --- | --- | --- |
| 2026-12-10 | Claude (orquestrador), Artist, Animator | Retomada após interrupção do Codex. Diagnóstico conjunto das poses anteriores e pesquisa de referências reais no Wikimedia Commons. Prancha `reference-board-v1.jpg` criada. Aguardando aprovação do GD (etapa 2). |
| 2026-12-10 | Game Director | Aprovou R1–R8, manteve o arco de 47 px e a aljava no quadril do arco. Etapa 3 iniciada. |
| 2026-12-10 | Animator | Entregou a especificação anatômica: um corpo comum e as variantes A e B do arco. |
| 2026-12-10 | Artist | Produção do estudo iniciada em `art-dev/characters/tower-archer/master/neutral-idle-v1/` e `source/neutral-idle-v1/`. |
| 2026-12-10 | Orquestrador | O GD trocou o modelo da sessão principal. O Artist continuou com o modelo da própria definição (`opus`). Medições determinísticas do v1 registradas e enviadas ao Artist: alvo da empunhadura em y≈41–43. |
| 2026-12-10 | Artist | Entregou o estudo v1 (A e B), validado de forma independente pelo orquestrador. A revisão conjunta com o Animator ainda não foi feita. |
| 2026-12-10 | Game Director / Orquestrador | O GD perguntou se R2 é o alvo principal. O orquestrador concordou e propôs a variante C baseada na R2. Aguardando confirmação. |
| 2026-12-10 | Game Director | Confirmou a variante C. Artist retomado para produzi-la. |
| 2026-12-10 | Game Director | Interrompeu o Artist durante a produção da C. A análise geométrica foi registrada. Os PNGs estão intactos; o script ficou editado e precisa de verificação. Aguardando instrução do GD. |
| 2026-12-10 | Game Director | Mudou a direção artística: descontinuou o Neutral Idle e pediu uma Combat Ready Idle, com três propostas distintas. As decisões geométricas da C foram desconsideradas. |
| 2026-12-10 | Orquestrador | Conferiu os hashes e marcou o histórico como somente leitura. Revisou o script e encontrou o risco de regravação. Acionou o Animator para os requisitos de animação. As imagens 2 e 3 não chegaram; confirmação pedida ao GD. |
| 2026-12-10 | Animator | Entregou os requisitos de animação, os critérios de reprovação e três famílias de solução. Apontou o conflito de lateralidade. O orquestrador confirmou no código que os inimigos ficam acima e à direita. |
| 2026-12-10 | Game Director | Confirmou as imagens 2 = Y e 3 = Z. Passou arco e aljava para o lado direito da imagem e manteve a aljava no quadril do arco. Artist acionado para as três propostas. |
| 2026-12-10 | Game Director / Orquestrador | Brief retomado e direção reafirmada: somente Combat Ready Idle; três propostas corporais distintas com revisão do Animator para a cadeia de saque, nock, elevação, tensão, mira, disparo, recuperação e retorno. Master v1 e estudos históricos devem permanecer intactos; não consolidar Master nem iniciar animações antes de aprovação. O anexo desta mensagem é a folha de arqueira já registrada como imagem 2; imagem 3 permanece a referência ranger confirmada no histórico. |
| 2026-12-10 | Orquestrador | Releitura de segurança: hashes de Master v1, Neutral Idle A/B e Pose Study rejeitado conferem com os registros. `neutral_idle_study.py` foi revisado sem execução; seu modo normal regrava estudos e prancha, portanto permanece intocado. `combat_ready_study.py` contém somente proposta 1 e um sinalizador `--write` sem rotina de exportação; não foi executado. Novo estudo será isolado em uma versão/pasta própria. |
| 2026-12-10 | Artist + Animator | Entregaram e revisaram três propostas Combat Ready Idle em `art-dev/characters/tower-archer/master/combat-ready-v2/`. A recomendação conjunta é a proposta 1 · Guarda Escalonada; 2 · Guarda Ancorada é mais compacta; 3 · Passo à Frente tem maior intenção ofensiva e menos amplitude para a elevação. A avaliação foi estática, sem animações. Aguarda Gate 2 do GD; Master v1 permanece oficial e inalterada. |
| 2026-12-10 | Game Director | Aprovou a proposta 1 · Guarda Escalonada. O Artist iniciou a consolidação de `master-candidate-v1.png` para avaliação final do Master; a Master oficial v1 só muda após aprovação explícita desta candidata. Nenhuma animação autorizada ou iniciada nesta etapa. |
| 2026-12-11 | Artist + Animator | Entregaram a candidata `art-dev/characters/tower-archer/master/combat-ready-v2/master-candidate-v1.png` e prancha de revisão. O acabamento alterou 29 pixels apenas na aljava para separá-la da madeira. O Animator confirmou postura, apoios, mãos, empunhadura, corda em repouso e retorno potencial. A candidata aguarda aprovação final do GD; Master oficial v1 e propostas anteriores permanecem intactas. SHA-256 candidata `1b56eda1c6f310191da407bdece9102c97e9ba49c8b8598138eca95098648e01`; prancha `8a18eae2e4d4880797f7c13edafd1b11ddd20c3099f7cb3f3e3f7015766fecd3`. |
| 2026-12-11 | Game Director / Orquestrador / Artist | O GD aprovou a Master candidata. Cópia canônica v2 criada em `art-dev/characters/tower-archer/master/tower-archer-master-v2.png`; SHA-256 idêntico à candidata aprovada: `1b56eda1c6f310191da407bdece9102c97e9ba49c8b8598138eca95098648e01`. A ficha [Master v2 e Identity Lock](tower-archer-master-v2.md) foi criada, a ficha v1 reclassificada como histórica e o catálogo aponta v2 como **READY · APPROVED**. A Master v1 permanece preservada. Não foram iniciadas animações nem integração em runtime. |
