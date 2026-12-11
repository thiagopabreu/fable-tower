# Arqueiro da Torre — Master v3 candidato

> **Arquivado em 2026-12-11 (AD-004).** Status: IDENTITY REFERENCE ONLY, postura rejeitada. Razão: o Game Director rejeitou a postura v3 e pediu um Pose Study A/B/C; a Guarda Escalonada foi escolhida e consolidada como [Master v2 aprovado](../characters/tower-archer-master-v2.md). SHA-256 v3: `463df2ba502ce999c06c4cd042a051950c53febe853d20840e416de1d7e3177d`. Origem: `docs/art/characters/` (último commit `3688221`). Não usar como pose de referência.

**IDENTITY REFERENCE ONLY · postura não aprovada.** O Game Director rejeitou a postura v3 e determinou que a imagem sirva somente como referência de identidade visual. A nova correção deve ser elaborada como um estudo de três posturas de combate estruturalmente distintas e aguarda decisão no Gate 2. V3 não é uma Master aprovada e não deve orientar a pose de repouso nem as animações. As três imagens enviadas pelo Director podem orientar somente postura/pose; nenhum estilo, personagem, roupa, cor ou proporção delas deve ser incorporado.

![Comparação dos Masters v1, v2 rejeitado e v3 candidato, ampliados a 4× e na arena em 1×](../../../art-dev/characters/tower-archer/master/v3-candidate/tower-archer-master-v3-review.png)

## Direção de pose

A candidata usa o porte lateral relaxado das referências 1 e 3: ombro e cotovelo do arco baixos, mão junto à lateral do quadril/coxa e arco quase vertical do lado do corpo, com a ponta inferior perto do piso e da bota. A referência 2 reforça que o arco pode ficar baixo durante uma sequência de repouso, sem sustentar a mira. Para preservar o Identity Lock, a arma continua do lado que já ocupa no Master do Fable Tower. A madeira, a corda e a ponta inferior permanecem legíveis e contínuas por fora da perna dianteira; o arco não cruza o joelho nem reaparece como fragmento solto entre os pés.

As imagens foram consideradas somente para a relação entre braço, mão, corpo e arco em repouso. A paleta, o caracal, rosto, trança, vestimentas, equipamento, perspectiva e acabamento vêm exclusivamente do Master v1 aprovado. As referências fornecidas pelo Game Director não foram copiadas como assets e sua licença/origem não foi informada.

## Arquivo e validação

- Candidata: [PNG nativo 64 × 64](../../../art-dev/characters/tower-archer/master/v3-candidate/tower-archer-master-v3.png).
- Comparação: [v1, v2 rejeitado e v3](../../../art-dev/characters/tower-archer/master/v3-candidate/tower-archer-master-v3-review.png), com ampliação Nearest a 4× e amostra 64 × 64 sobre piso da arena.
- SHA-256 v3: `463df2ba502ce999c06c4cd042a051950c53febe853d20840e416de1d7e3177d`.
- SHA-256 do Master v1, inalterado: `777e5ac07557bbe5bd9ffeaea40164d441314b0923a36363c23e3607395ed871`.
- PNG RGBA 64 × 64, alfa binário, 31 cores exatamente iguais à paleta do Master v1, 1.133 pixels opacos em uma silhueta conexa por oito vizinhos. A caixa opaca continua em (11, 4)–(52, 61); a âncora proposta (35, 56) preserva o contato das botas.
- A primeira tentativa v3 escondia parte do arco atrás da canela e deixava a ponta parecer solta. Essa tentativa foi preservada em `source/animations-v3-candidate/tower-archer-master-v3-initial.png`; o candidato atual articula os pixels a partir do Master v1 com [ferramenta determinística de estudo de pose](../../../art-dev/characters/tower-archer/source/animations-v3-candidate/master_v3_pose_study.py), mantendo o arco e a corda contínuos do lado de fora da perna. Na revisão corretiva, o Animator confirmou a leitura da madeira e da corda de ponta a ponta, com a ponta inferior fora da bota dianteira, tanto a 1× como na comparação ampliada.

## Registro da decisão pendente

Esta imagem não deve ser aprovada como Master. O Game Director pediu um Pose Study A/B/C antes de escolher uma postura Combat Ready. Após aprovar uma das posturas, o Artist a consolidará como nova Master e Identity Lock; o Artist/Animator apresentarão um novo plano no Gate 3 e aguardarão aprovação antes da produção definitiva. O Master v2 candidato também está rejeitado.
