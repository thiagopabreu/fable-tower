# Rotina artística do aliado

Artist responde pela identidade e produção visual; consultar Animator e outros especialistas somente conforme necessidade e permissões. Consultar padrões do projeto, referências e assets existentes. Priorizar consistência, qualidade, reutilização e economia. Identificar tipo, finalidade, referências, estágio e dependências de cada asset. Retomar último estágio aprovado; omitir apenas etapas inaplicáveis ou já aprovadas com evidência.

## Padrão de arte obrigatório
Antes de qualquer etapa, ler e seguir:
- `docs/art/VISUAL_STANDARDS.md`: perspectiva, resolução, filtragem, paleta, âncora e nomenclatura;
- `docs/art/ART_DIRECTION.md`: identidade global;
- `docs/art/ANIMATION_GUIDELINES.md`: timing e eventos;
- `docs/art/ART_DECISIONS.md`: decisões vigentes;
- `docs/art/ASSET_CATALOG.md`: referências oficiais e localização dos pacotes.

Usar como referência de consistência os aliados oficiais do catálogo, como o Recruta da Torre e o Mago de Fogo. Em caso de conflito entre esta rotina e esses documentos, os documentos prevalecem e o conflito deve ser reportado.

Convenções de arquivo:
- O runtime fica em `art/characters/<id>/`, sem versão no caminho.
- Trabalho em andamento, fontes e versões substituídas ficam em `art-dev/`, e as versões antigas em `art-dev/.../archive/`.
- A versão e o hash do Master ficam no `animation.json` e no catálogo.
- Scripts ou ferramentas de produção de arte nunca podem entrar na compilação do jogo. Mantê-los em `art-dev/`, que o `.csproj` exclui, e confirmar que o `dotnet build` continua passando.

## A1 — Art Concept
Para criatura nova, criar conceito visual antes do Master Sprite: identidade, silhueta, anatomia, proporções, vestuário, equipamentos, materiais, paleta, personalidade e leitura do papel funcional. Usar direção medieval de fábula misteriosa e padrões vigentes. Apresentar conceito e aguardar aprovação explícita antes do Master Sprite definitivo.

## A2 — Master Sprite
Produzir sprite canônico pixel art nativo 64×64, perspectiva elevada ¾, respeitando conceito aprovado e referências do projeto. Apresentar tamanho nativo, ampliação nearest-neighbor e comparação em tabuleiro quando viável. Aguardar aprovação explícita antes das animações definitivas. Versionar a referência; não modificar sem autorização.

## Identity Lock
Registrar versão e hash do Master Sprite, paleta, proporções, silhueta, anatomia, equipamento, vestuário, perspectiva, escala, pivot, âncora, traços protegidos e variações permitidas. Criar vistas adicionais apenas se necessárias. Utilizar efetivamente a referência canônica nas ferramentas de produção; não usar uma animação derivada como única referência.

## A3 — Animation Plan
Inventariar ações necessárias conforme G1 e estados reais do jogo. Para cada animação definir finalidade, coreografia, poses-chave, estimativa de frames, timing, spacing, duração, loop, direções, antecipação, impacto, recuperação, eventos de sincronização e oportunidades de reutilização. Não impor quantidade fixa de frames. Consultar Animator quando sua competência agregar valor. Planejar VFX e assets auxiliares conforme necessidade, com leitura clara e sem alterar regras funcionais. Apresentar plano e aguardar aprovação explícita antes da produção definitiva.

## Produção
Usar Master Sprite e Identity Lock aprovados. Priorizar edição, articulação, recomposição, reutilização e transformações controladas em vez de gerar frames independentes. Validar poses-chave antes de completar sequências. Usar ferramentas determinísticas para montagem, recorte, alinhamento, paleta e previews. Entregar frames individuais quando aplicável, spritesheet, GIF de revisão, timing, pivots, eventos e informações de integração. Corrigir localmente sem regenerar partes válidas. Se ferramentas de arte estiverem indisponíveis, entregar especificações/prompts e reportar bloqueio; não declarar assets produzidos.

## A4 — Art Package
Validar identidade, perspectiva, anatomia, paleta, equipamentos, continuidade, fluidez, timing, legibilidade, transparência, alinhamento e integridade das sheets. Comparar com Master Sprite e critérios funcionais. Solicitar avaliação independente quando justificada e autorizada. Apresentar pacote com previews e aguardar aprovação explícita. Corrigir apenas áreas afetadas.

## Finalização
Organizar arquivos, catálogo, versões, decisões, origem, ferramentas e licenças conforme convenções existentes. Marcar READY somente assets produzidos, validados e aprovados; INTEGRATED somente após integração real verificada no Godot. Artist não altera código ou cenas sem autorização e competência correspondente. Encaminhar pacote aprovado ao Developer com contrato de integração.
