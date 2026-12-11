# Recruta da Torre — Master Sprite

> **Status (2026-12-11):** legado pixel art — referência de identidade preservada ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)).

O Game Director definiu o [Master Sprite v1](../../../art-dev/characters/tower-recruit/master/tower-recruit-master-v1.png) como fonte visual única do personagem. Ele é uma cópia byte a byte da [imagem indicada, quadro 00 do idle v2](../../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-00.png). As pranchas de estudo anteriores registram o histórico de produção.

| Propriedade | Medida no Master |
| --- | --- |
| Imagem | PNG RGBA, 64 × 64 px, alfa 0 ou 255 |
| Silhueta em repouso | 963 pixels opacos, de (5, 8) a (50, 62), limites inclusivos |
| Paleta | 42 cores opacas. Amostrar diretamente do PNG. |
| Apoio no tabuleiro | (32, 62), com origem no canto superior esquerdo |
| SHA-256 do PNG | `f4ceb8fd74cd4fc2d4ab3b1c7dd12dfff9fab19d57830c3121916a01b1308314` |

### Pacote de produção

As seis animações estão `READY` após revisão visual e técnica independente. O [pacote](../../../art/characters/tower-recruit/) reúne 41 quadros editáveis. Cada pasta contém PNGs individuais em `frames/`, uma folha `sheet.png` e um manifesto `animation.json`. O pivô em pixels é (32, 62) em todas elas. A integração com a apresentação do jogo permanece pendente.

| Animação | Quadros | Duração | Reprodução | Estado |
| --- | ---: | ---: | --- | --- |
| [Idle](../../../art/characters/tower-recruit/idle/animation.json) | 4 | 1.000 ms | Loop | `READY` |
| [Run](../../../art/characters/tower-recruit/run/animation.json) | 8 | 480 ms | Loop | `READY` |
| [Basic Attack](../../../art/characters/tower-recruit/basic-attack/animation.json) | 9 | 700 ms | Uma vez | `READY` |
| [Golpe Certeiro](../../../art/characters/tower-recruit/special-attack/animation.json) | 9 | 835 ms | Uma vez | `READY` |
| [Hit](../../../art/characters/tower-recruit/hit/animation.json) | 4 | 300 ms | Uma vez | `READY` |
| [Death](../../../art/characters/tower-recruit/death/animation.json) | 7 | 775 ms | Uma vez, retém a pose final | `READY` |

A [prancha comparativa](../../../art-dev/characters/tower-recruit/previews/tower-recruit-animations-v1-board.png) mostra uma pose característica de cada clipe em escala 3×. Na [prévia animada](../../../art-dev/characters/tower-recruit/previews/tower-recruit-animations-v1-preview.gif), as seis sequências começam juntas e são exibidas durante um ciclo da Idle. Run repete enquanto os estados de reprodução única retêm sua última pose depois de terminar. Os manifestos registram os tempos exatos em milissegundos. As prévias GIF arredondam as transições ao centésimo de segundo mais próximo, com diferença de até 5 ms por evento. A [fonte da comparação](../../../art-dev/characters/tower-recruit/source/animations-v1/comparison.py) lê as seis sequências diretamente dos manifestos.

### Leitura do personagem

A câmera vê o topo do cabelo e das ombreiras. O Recruta olha para a diagonal inferior direita da tela. A franja castanha irregular recobre parte do rosto. O lenço ferrugem aparece entre o rosto e o peitoral. A luz fria do metal se concentra no peito e no topo das ombreiras. As mangas são escuras, as calças e as botas são marrons. A espada de aço reta está na mão direita, à esquerda da tela. Na guarda, a mão esquerda está vazia e elevada. O pé dianteiro projeta-se para a direita e aparece mais abaixo que o traseiro.

Para recompor poses, mover cabeça e rosto como uma massa, conservar seus recortes de luz e usar os pixels das ombreiras, peitoral, mangas, punhos, cinto, pernas e botas. Manter a extensão e a espessura da espada. Em repouso, o punho da arma fica próximo de (18, 39) e a ponta em (5, 56). A mão livre fica próxima de (47, 28). Esses locais orientam a articulação. O pivô do tabuleiro permanece fixo. Avaliar cada pose na grade nativa com filtro Nearest.

### Idle v3

O Reviewer validou a fidelidade visual e técnica da Idle v3 como base de movimento para as outras animações.

O [quadro 00](../../../art/characters/tower-recruit/idle/frames/00.png) preserva inclusive os bytes do Master. As demais poses deslocam seus pixels na grade de 64 × 64. O tronco sobe primeiro, a cabeça acompanha na inspiração e a mão livre termina de baixar na volta ao repouso. Cinto e botas mantêm a posição. A folha é horizontal, sem margem nem espaçamento. A prévia usa a mesma temporização, com ampliação 4× sobre fundo ardósia.

| Quadro | Tempo | Composição relativa ao Master |
| --- | ---: | --- |
| 00 | 300 ms | Guarda original. |
| 01 | 200 ms | Ombreiras, peito e mão livre sobem 1 px. A cabeça e a ponta da arma permanecem na altura inicial. |
| 02 | 220 ms | A cabeça sobe 1 px, mantendo o desenho de cabelo e rosto. A ponta da lâmina desloca-se 1 px à esquerda. |
| 03 | 280 ms | Cabeça, tronco e lâmina retornam à base. O último apoio do gesto fica na mão livre, ainda 1 px acima da guarda. |

Ciclo de 1 segundo em loop. [Folha de quatro quadros](../../../art/characters/tower-recruit/idle/sheet.png) · [Prévia animada](../../../art-dev/characters/tower-recruit/archive/tower-recruit-idle-v3-preview.gif).

O [gerador original da Idle v3](../../../art-dev/characters/tower-recruit/source/animations-v1/Build-Idle.ps1) preserva as máscaras e o deslocamento de cada componente. Para reconstruir a Idle sem substituir nenhum arquivo, execute estes comandos na raiz do projeto. Eles preparam uma pasta de trabalho nova com uma cópia do Master.

```powershell
$dev = 'art-dev/characters/tower-recruit'
$stage = Join-Path $env:TEMP ('tower-recruit-idle-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path "$stage/$dev/archive/idle-v2", "$stage/$dev/archive/idle-v3" -Force | Out-Null
Copy-Item "$dev/master/tower-recruit-master-v1.png" "$stage/$dev/archive/idle-v2/tower-recruit-idle-v2-00.png"
& "$dev/source/animations-v1/Build-Idle.ps1" -ProjectDirectory $stage
```

### Ataque básico

O corte lateral em diagonal usa uma mão e mantém a base quase fixa. O Recruta carrega a espada ao lado do ombro, gira o tronco, cruza a frente do corpo e freia junto à perna dianteira. A mão livre acompanha como contrapeso. A folha reaproveita os nove quadros do ataque v3. Cada PNG da cópia de produção tem o mesmo hash do desenho original. Os quadros 00 e 08 reproduzem o Master byte a byte. [Folha de produção](../../../art/characters/tower-recruit/basic-attack/sheet.png) · [Prévia](../../../art-dev/characters/tower-recruit/previews/tower-recruit-basic-attack-v1-preview.gif).

A sequência dura 700 ms. O contato único ocorre na entrada do quadro 05, aos 370 ms. Suas faíscas ou efeitos podem ser sincronizados por um consumidor externo do evento. O manifesto guarda a duração exata de cada pose em milissegundos. No GIF, cada início é arredondado ao centésimo mais próximo, preservando o instante do contato e o fim da sequência. [Metadados](../../../art/characters/tower-recruit/basic-attack/animation.json).

Para ajustar o ataque, edite as cópias PNG na pasta `basic-attack/frames` e os tempos em `animation.json`. No Windows, o [exportador](../../../art-dev/characters/tower-recruit/source/animations-v1/Export-Clip.ps1) recompõe a folha e o GIF a partir desses arquivos. Execute-o na raiz do projeto e indique uma pasta de saída nova.

```powershell
$src = 'art-dev/characters/tower-recruit/source/animations-v1'
& "$src/Export-Clip.ps1" -Manifest 'art/characters/tower-recruit/basic-attack/animation.json' -OutputDirectory "$env:TEMP/tower-recruit-basic-attack-export"
```

### Golpe Certeiro

O Golpe Certeiro passou pela revisão independente. O Recruta firma a base e reúne as mãos no punho. Os cotovelos abrem e a espada fica acima da cabeça durante os 150 ms da pose 03. A descida atravessa a frente do corpo e produz um único contato na entrada da pose 05. Os joelhos cedem na freada. A mão livre solta o punho durante a volta à guarda. A posição das solas permanece fixa, e as poses 00 e 08 reproduzem o Master byte a byte. [Folha de nove quadros](../../../art/characters/tower-recruit/special-attack/sheet.png) · [Prévia](../../../art-dev/characters/tower-recruit/previews/tower-recruit-special-attack-v1-preview.gif).

O manifesto preserva o contato aos 455 ms e a duração de 835 ms. A resolução temporal do GIF leva esses instantes a 460 e 840 ms na prévia. O corpo e a arma usam somente a paleta do Master. O evento de contato permite sincronizar efeitos externos. [Metadados](../../../art/characters/tower-recruit/special-attack/animation.json).

Os recortes da cabeça, do tronco, dos braços, das mãos e da espada são obtidos diretamente do Master. As posições das mãos e da ponta da espada podem ser editadas na tabela `POSES` do [arquivo de poses](../../../art-dev/characters/tower-recruit/source/animations-v1/special_attack.py). As máscaras e os pontos de articulação ficam na [fonte dos recortes](../../../art-dev/characters/tower-recruit/source/animations-v1/master_pose.py). Na raiz do projeto, gere uma cópia dos quadros para edição com Python 3:

```powershell
py -B 'art-dev/characters/tower-recruit/source/animations-v1/special_attack.py' "$env:TEMP/tower-recruit-special-attack/frames"
```

### Corrida

A corrida passou pela revisão independente. Duas passadas completam o ciclo de 480 ms. O pé direito recebe o peso no quadro 00 e o esquerdo no 04. Na câmera elevada, o contato da bota direita termina em y = 57 e o da esquerda em y = 62. O tronco desce 2 px ao receber o peso e sobe 2 px na fase de voo de cada passada. A espada fica baixa na mão direita. O braço livre contrabalança o avanço da perna próxima. [Folha de oito quadros](../../../art/characters/tower-recruit/run/sheet.png) · [Prévia](../../../art-dev/characters/tower-recruit/previews/tower-recruit-run-v1-preview.gif).

O pivô continua em (32, 62). A sequência corre no lugar e o jogo move o personagem no tabuleiro. O manifesto marca os dois contatos de pé aos 0 e 240 ms. A [fonte da corrida](../../../art-dev/characters/tower-recruit/source/animations-v1/run.py) guarda os pontos de quadril, joelho, tornozelo, ponta da bota, mãos e ponta da espada. Edite a tabela `POSES` para ajustar as passadas e gere os PNGs com `py -B run.py <pasta-de-saída>`. [Metadados](../../../art/characters/tower-recruit/run/animation.json).

### Reação a dano

A reação a dano passou pela revisão independente. A pose inicial já mostra o impacto. A cabeça e o peito recuam, a mão livre fecha a guarda e a ponta da espada reage com atraso. A bacia recebe o peso na pose 01. Ao se erguer, o Recruta traz o peito de volta primeiro. As botas se mantêm apoiadas. A pose 03 é uma cópia byte a byte do Master. [Folha de quatro quadros](../../../art/characters/tower-recruit/hit/sheet.png) · [Prévia](../../../art-dev/characters/tower-recruit/previews/tower-recruit-hit-v1-preview.gif).

A reação dura 300 ms e permite sincronizar efeitos externos no primeiro quadro. A fonte editável contém os deslocamentos de cabeça, ombros, bacia, mão livre, punho e ponta da espada. [Metadados](../../../art/characters/tower-recruit/hit/animation.json) · [Fonte de Hit](../../../art-dev/characters/tower-recruit/source/animations-v1/hit.py).

### Morte

A morte passou pela revisão independente. A mão livre baixa quando o Recruta perde o equilíbrio. O joelho toca o chão no quadro 02. O tronco passa da base de apoio e cai em diagonal até o ombro e o quadril assentarem no 04. O braço e a espada terminam de acomodar-se ao lado do corpo. Na pose 06, a cabeça está à esquerda e as botas à direita. [Folha de sete quadros](../../../art/characters/tower-recruit/death/sheet.png) · [Prévia](../../../art-dev/characters/tower-recruit/previews/tower-recruit-death-v1-preview.gif).

A reprodução única dura 775 ms. A pose final começa aos 525 ms, com retenção de 250 ms. O GIF também termina nesse desenho. O pivô continua em (32, 62), mesmo quando o peso passa das botas ao lado do corpo. A [fonte de Death](../../../art-dev/characters/tower-recruit/source/animations-v1/death.py) permite reposicionar os apoios, inclinar a cabeça independentemente do tronco e ajustar o momento em que a espada repousa no chão. [Metadados](../../../art/characters/tower-recruit/death/animation.json).
