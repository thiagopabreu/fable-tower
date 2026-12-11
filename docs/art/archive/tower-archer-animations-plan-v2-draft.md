# Arqueiro da Torre — plano corretivo de animações v2

> **Arquivado em 2026-12-11 (AD-004).** Status: SUPERSEDED DRAFT. Razão: rascunho preparado antes do Pose Study, baseado na pose v3 rejeitada; o Gate 3 foi suspenso e a pose de referência passou a ser o [Master v2 aprovado](../characters/tower-archer-master-v2.md) (AD-003). Documento sem imagem própria; origem `docs/art/characters/` (último commit `3688221`). Não autoriza produção.

**SUPERSEDED DRAFT · aguardando Pose Study.** Este rascunho de coreografia foi preparado antes do Game Director pedir três posturas Combat Ready. A pose-base em v3 não foi aprovada e não deve ser usada. Após a seleção de uma proposta no Gate 2, Animator/Artist deverão revisar o plano e submetê-lo ao Gate 3. Este documento não autoriza produção de quadros.

## Direção de pose

No repouso, a empunhadura fica junto à lateral do quadril/coxa; o cotovelo e o ombro relaxam. O arco acompanha quase vertical o lado do corpo, com a ponta inferior próxima ao piso e à bota, totalmente visível por fora da perna dianteira. A madeira e a corda mantêm um percurso contínuo. O arco não cruza os joelhos nem reaparece como fragmento entre os pés. A guarda baixa reaparece em idle, run, hit, death e nas recuperações dos ataques. O porte alto fica reservado ao disparo de Caçador.

O Game Director forneceu três imagens para orientar somente a postura. As imagens 1 e 3 mostram o arco carregado ao lado do corpo com braço relaxado; a imagem 2 mostra um porte mais baixo à frente durante um ciclo. Para esta proposta, usa-se a primeira leitura lateral, preservando o lado do arco do Master do Fable Tower. Não usar o estilo, o personagem, roupa, cores, proporções ou acabamento das referências. Como referência técnica secundária, a Archery Australia recomenda baixar o braço do arco na recuperação, atravessado à frente ou com a ponta junto ao pé; o Enso Center começa com o arco baixo antes de erguê-lo. [Archery Australia — Advanced Shooting Technique, p. 45](https://www.archeryguy.com/Resources/advanced-shooting-technique.pdf#page=45) · [Enso Center — Set-Up](https://ensocenter.org/set-up-fundamentals-series-6/)

## Coreografia proposta

Os tempos aprovados anteriormente permanecem. Os ataques começam diretamente na soltura, sem acrescentar antecipação ou atraso funcional.

| Clipe | Pose inicial em 0 ms | Desenvolvimento e recuperação |
| --- | --- | --- |
| Ataque básico (`basic_attack`) · 480 ms | Gesto curto e centrado. Joelhos soltos, ombros baixos, arco junto às costelas inferiores, mão livre próxima ao peito e cotovelo dentro da largura dos ombros. O crescente aparece ao lado do tronco. | **80 ms:** pulso cede e mão começa a baixar. **200 ms:** contato confirmado no alvo, enquanto o braço já relaxa. **250 ms:** arco cruza as coxas. **350–480 ms:** retorna ao porte baixo. |
| Disparo de Caçador (`special_attack`) · 560 ms | Postura alta e aberta. Botas plantadas, tronco ereto, braço do arco à altura do ombro, cotovelo livre projetado além do contorno oposto e crescente quase vertical acima do ombro. | **0 ms:** solta, trava o alvo e abre a mira. **90 e 200 ms:** sustenta a extensão máxima, olhar no alvo e mira diminuindo. **300 ms:** resolver ou dissipar. **360 ms:** cotovelo recolhe. **450–560 ms:** a mão livre desce e o arco assenta junto ao quadril. |
| Disparo Preciso (`precise_attack`) · 320 ms | Postura baixa e assimétrica. Joelho dianteiro flexiona, bacia entre os pés, tronco inclina-se sobre a perna; arco cruza o peito em diagonal larga e a mão livre termina junto à bochecha. Cabeça, costas e joelhos também mudam a silhueta. | **0 ms:** soltura imediata. **55 ms:** pulso assenta, corpo ainda baixo. **120 ms:** perna estende, cotovelo fecha e trança acompanha a subida. **210–320 ms:** retorna ao porte baixo. Sem mira ou voo desenhado. A confirmação visual do alvo acompanha somente a resolução de gameplay. |

## Repouso, movimento, reação e baixa

| Clipe | Coreografia proposta |
| --- | --- |
| Repouso (`idle`) · 1.000 ms, loop | Começa na pose do Master v3 aprovado. **320 ms:** peito sobe cerca de 1 px; **500 ms:** focinho e trança acompanham; **680–1.000 ms:** laço assenta. Mão continua junto ao quadril e o arco fica ao lado da perna, corda e madeira inteiras legíveis. |
| Deslocamento (`run`) · 640 ms, loop | Contatos alternados em **0 e 320 ms**, apoio em **100 e 420 ms**, passagem em **230 e 550 ms**. A mão leva o arco junto à lateral da perna, com a ponta oscilando em arco curto e fora da trajetória das botas. Sem arrastar o arco no chão ou levantá-lo à altura do ombro; ciclo sem deslocamento de raiz. |
| Reação a dano (`hit`) · 260 ms | **0 ms:** tronco e ombro recuam primeiro. **50 ms:** joelhos cedem; a mão mantém o grip e a ponta do arco acompanha com atraso curto. **120 ms:** peso retorna ao centro e o arco volta ao lado. **210–260 ms:** guarda baixa recomposta e trança assentando. Braço livre protege o tronco. |
| Baixa (`death`) · 680 ms, retém pose | A queda parte da guarda baixa. **0 ms:** joelhos cedem. **60 ms:** peso transfere ao apoio. **150 ms:** joelho toca o piso ao lado do arco. **260 ms:** tronco dobra sobre o apoio. **390 ms:** ponta e madeira assentam inteiras no piso, visíveis junto à parte externa da perna. **490–680 ms:** mão relaxa e trança termina de cair; reter a pose ajoelhada legível. |

## Critérios propostos para o Gate 3

1. Distinguir os três ataques a 1× pelo corpo, com nomes e efeitos ocultos: gesto curto/centrado do básico, abertura alta do Caçador, flexão baixa com diagonal larga do Preciso. Conferir também em silhueta.
2. Distinguir a trajetória em movimento: aos 120 ms, básico já recolhe, Caçador continua em extensão máxima e Preciso começa a subir da flexão. Os três encerram na mesma guarda baixa por percursos próprios.
3. Preservar apoio e identidade: perspectiva ¾, 64 × 64 px, 31 cores, pivô (35, 56) sujeito à confirmação do Master v3, corda ligada às duas pontas, protetor no braço do arco, aljava no mesmo quadril, dois pincéis e trança com laço.
4. Preservar sincronização: básico solta em 0 e contato válido em 200 ms; Caçador solta em 0 e resolve em 300 ms; Preciso tem soltura visual imediata sem marcador de acerto forçado. A pose pendente não reproduz preparação.

**Próxima decisão:** o Game Director escolherá uma das três posturas do Pose Study. O Gate 3 deste rascunho está suspenso até essa escolha e deverá ser reavaliado com a Master resultante.
