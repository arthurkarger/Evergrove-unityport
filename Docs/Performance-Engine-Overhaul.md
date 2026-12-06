# Performance & Engine Overhaul — etapa inicial

Base: 030ceb033312babfe04c1aebbe3ae8aff40df7f5. Sem alterações de presets, densidade, distâncias LOD, sombras, iluminação, saves ou assets visuais. Esta branch é experimental até compilar e medir em hardware.

- Índice espacial para ocupação da geração; mesmos predicados de distância, sem alterações na sequência de RNG.
- Pool limitado de insetos por espécie (até dois inativos por espécie), com reset explícito do estado e reaproveitamento do modelo.
- Marcadores Unity Profiler por subsistema no ciclo normal de jogo.
- Shader de água: potência inteira de Fresnel expressa em multiplicações e reutilização de diferença espacial; nenhuma remoção de efeito. A equivalência visual precisa de comparação em URP.
- Verificação preliminar de 3000 consultas sintéticas em JavaScript, sem divergências. Não é teste C# nem captura Unity.

## Próximas validações e etapas

- Executar build Unity 6000.0.83f1 / URP 17.0.4 e comparar saves/mapas com mesma semente, captura de insetos, pesca e canoa.
- Medir p95/p99 de frame, GC Alloc, main/render thread e GPU com o mesmo percurso antes/depois.
- Chunk streaming: separar estado lógico de representação visual; preservar colisões, recursos, rotinas, sombras e edição do mapa. Testar entradas/saídas da região e teleporte antes de habilitar.
- Jobs/Burst: migrar apenas dados puros de geração e consultas medidos no Profiler; não acessar objetos Unity em jobs. Validar resultados e dependências de pacotes.
- RenderMeshInstanced: comparar lotes de decoração estática por malha/material/célula com SRP Batcher; preservar iluminação, probes e sombras.
- Scheduler: distribuir tarefas não urgentes após identificar picos, preservando relógios, input e lógica determinística.
- Addressables, atlas e compressão: revisar vida útil e formatos por plataforma; não alterar assets sem capturas equivalentes.
- Expandir pooling, redução de GC e overdraw com medições. Não assumir ganhos de FPS antes de teste em hardware.

## Segunda revisão

- Pool de até três recursos coletados por tipo, fora da lista de recursos ativos e do save. Preserva rotação sorteada, posição e ordem dos drops; libera os excedentes. Não reduz a quantidade de recursos do mapa.
- Buffers temporários de geração de grama reutilizados entre setores; mantém a geometria e a sequência de geração.
- Marcador Evergrove.SaveRoots para identificar custo de serialização e persistência sem adiar a gravação nem alterar formato de save.

## Terceira revisão — processamento regional

- LOD de árvores organizado em regiões de 12 unidades. Quando todos os membros já usam a malha distante e a região inteira está fora da faixa de histerese, evita a passagem individual; a limpeza de referências destruídas é espaçada. A câmera cinematográfica mantém o cálculo individual. A seleção de malhas, materiais, limiares e sombras permanece a original. O monitor agora indica regiões LOD (R).
- Hierarquia conservadora de visibilidade da água por regiões de 32 unidades; mantém o teste individual e o último setor visível. A união das bounds também é ampliada pelo mesmo padding, inclusive nos testes de reflexão. Novos setores são registrados no mesmo índice.
- Orçamento de um trabalho de manutenção cosmética por frame para atualização sazonal dos frutos, guarda-chuvas e cogumelos. Atualização de pássaros, interação, NPCs, saves e relógios não são adiados.
- Cache de prefabs decorativos dos biomas preserva a ordem de procura dos assets e evita chamadas Resources.Load repetidas durante geração.
- Verificação sintética em JavaScript: 30000 casos LOD (29215 rejeições seguras) e 20000 casos de suporte de bounds contra um plano, sem falsos negativos. Não é teste do código C# ou da Unity.

**Limite desta etapa:** chunks de processamento e culling hierárquico não são streaming de assets. A desativação/descarregamento de árvores, decorações e colliders ainda depende da separação e validação da representação do mundo. Não introduzimos remoção por distância, nem mudanças de iluminação/sombras. Compilação Unity e comparação em hardware continuam pendentes.

## Quarta revisão — paralelismo e renderização experimental

- Burst 1.8.26 (Unity 6000.0) e IJobParallelFor executam a topologia inteira da malha de terreno por linhas enquanto a thread principal calcula as alturas e cores originais. WebGL e ausência de workers usam a versão serial. Buffers nativos são liberados no finally. A topologia de setores usa o mesmo método serial, sem mudar triângulos ou normais.
- Teste sintético JavaScript: 4,828,806 índices comparados, incluindo todos os tamanhos de terreno e setores retangulares, sem divergências. Não executa C#/Burst.
- Instancing experimental, exclusivamente na ilha de testes: Modo desenvolvedor → Instancing ON/OFF (ou F8 no PC). Grupos por malha, material, região de 16 unidades e parâmetros de renderização; máximo 128 por chamada, matrizes reutilizadas. Somente decoração não sólida, opaca, elegível e de uma submalha. Os renderizadores originais são restaurados ao desativar, editar, entrar em interiores, abrir menus, usar cinema ou em caso de erro. Desativado por padrão; não muda saves e não é aplicado ao mundo normal. O monitor indica instâncias/lotes (I).
- Manutenção cosmética com round-robin entre tarefas prontas, evitando starvation sem adiar input, relógio ou saves. Ajustes locais no shader de água preservam a fórmula e os efeitos.

**Validação pendente:** resolução do pacote, compilação, comparação visual e profiling A/B no Unity. A geometria em jobs é uma primeira aplicação, não uma migração integral do jogo. Instancing experimental não equivale a streaming, nem prova redução de draw calls. Zero-GC absoluto e otimização de shader completa não são alegados.

## Quinta revisão — consultas de gameplay e medição de GC

- Índice de drops ativo com células de 4 unidades; preserva a ordem de inserção para saves e desempate de coleta. Colocação de construções, casas, ruínas, camas e regeneração consultam apenas células próximas. Pooling e carregamento usam a mesma coleção indexada.
- LOD regional de frutíferas mantém os estágios sazonais e aplica rejeição conservadora quando todos os elementos da região já estão distantes ou não têm LOD. Nenhum objeto é ocultado.
- Monitor inclui alocação GC por quadro, pico, coletas e p99.
- Teste C# integrado à compilação Unity: valida topologia real em Job, 1.000 consultas e a ordem de coleta (incluindo empate, limite estrito, remoção e limpeza). Será executado pelo PrototypeBuilder antes de BuildPlayer. Não foi executado nesta sessão.

**Status:** não alegamos Zero-GC global, culling integral ou ausência de regressão antes da compilação e profiling. O sistema de streaming de assets e a migração para Addressables/atlas continuam fora desta revisão.

## Sexta revisão — orçamento de manutenção e custo da água

- Orçamento temporal de 0,8 ms para manutenção cosmética, com até dois trabalhos atômicos por quadro e avanço de pelo menos um trabalho pronto. A escolha de poleiros também é distribuída; não há adiamento de input, relógio ou saves. O orçamento não limita um trabalho atômico já em execução.
- Cache limitado de números do HUD e inventário e reutilização da lista de construção. O índice de drops usa a busca linear original quando há menos de 32 elementos.
- O shader da água ignora o loop dos seis peixes apenas fora da união conservadora de suas áreas de influência. O formato, as ondas, reflexos e todos os cálculos de peixe permanecem iguais; foram comparados 40000 pontos sintéticos (35583 fora dos limites) sem falso negativo. Retirada a ramificação especulativa de BankData da revisão anterior.
- Nenhuma alteração em modelos, texturas, densidade, resolução, sombras ou formato do save. Validação em Unity e em hardware continua obrigatória.

### Revisão de robustez

O teste do desempate força o caminho indexado com mais de 32 recursos e também verifica o predicado de distância quadrática. A geração usa fallback serial se a criação/agendamento do Job falhar; a manutenção cosmética tem marcador de profiling próprio e só inicia o relógio do orçamento quando há trabalho pendente. Limpeza de regiões de frutíferas é escalonada por célula.

## Sétima revisão — memória e carregamento de interiores

- Pré-carregamento assíncrono dos TextAssets de interiores (até 12 arquivos por entrada), aproveitando o fade existente. Espera limitada a 1,5 s com fallback ao carregamento original. Não altera layout, geometria ou dados de save.
- Liberação de malhas decodificadas de InteriorArt, bytes de TextAsset e mesh de grid ao sair do interior; o cache de exteriores, materiais compartilhados, ferramentas e estado do mundo é preservado. O catálogo de cores continua compartilhado. Não há chamada global a UnloadUnusedAssets durante gameplay.
- Atlas de ícones em resolução nativa, com padding de 2 texels, UVs recalculados, sem reamostragem ou compressão. Páginas com desperdício excessivo, assets incompatíveis e falhas mantêm as texturas originais. Libera cópias individuais geradas após troca de referências.
- Validação sintética: 15000 retângulos em 397 páginas de atlas sem sobreposição ou saída dos limites. Ainda não houve teste de renderização do UI Toolkit.

**Escopo:** streaming de recursos de interiores é implementado via Resources.LoadAsync, não via pacote Addressables. Não é streaming integral dos chunks externos. Os chunks de mundo lógico existentes continuam residentes para preservar saves, colisões, reflexos e rotinas. Compilação e perfil de memória/FPS ainda pendentes.

### Robustez e diagnóstico de memória

- Handles de pré-carregamento que ultrapassam o prazo são mantidos até a operação terminar, evitando descartar requisições pendentes. O descarregamento de bytes é protegido por fallback.
- Monitor informa quantidade de páginas/ícones de atlas, tamanho nominal das páginas RGBA32 e número/memória das malhas de interior atualmente em cache. A amostragem ocorre somente com o monitor ligado. O valor de atlas não representa o consumo total de UI ou de GPU.

## Oitava revisão — streaming visual do mundo externo

- Regiões de 16 unidades para chunks de grama e decoração procedural estritamente elegível: estática, sem sombras, sem colliders ativos ou componentes de comportamento. Retira GameObjects e recria a representação visual a partir de descritores persistentes, preservando hierarquia do prefab, materiais, transformações e malhas. Nenhum objeto de gameplay é retirado; a lista de ocupação não muda.
- Pré-carregamento de regiões próximas à câmera ou jogador, faixa de retenção distinta, 4 s de histerese e até três operações opcionais por quadro. Regiões que podem aparecer são restauradas no mesmo quadro sem limite artificial, inclusive após teleporte. Bounds conservadoras incluem variação de relevo e vento.
- Fallback à cena completa para câmera cinematográfica, construção, título, pausa, captura de reflexos de Ultra no PC, instancing experimental e transições. Modo dev: botão Streaming ON/OFF ou F9. Ativado na branch experimental; WebGL permanece no caminho original.
- As malhas de grama continuam em memória para terraformação e os meshes/materials dos prefabs permanecem compartilhados: redução de GameObjects residentes, não descarregamento integral de texturas ou geometria. Árvores, objetos com sombras e entidades persistentes não entram nesta fase.
- Marcador Evergrove.ExternalStreaming e contador S no monitor (residentes/total elegível); 25000 consultas sintéticas de distância conservadora (21524 rejeições) sem falsos negativos. Falta testar no Unity a reconstrução visual e desempenho, inclusive travessias, teleporte e modo cinema.

Addressables continua pendente; não migramos recursos usados pelo pipeline atual sem medir dependências e testar uma build. Esta etapa não equivale a streaming completo de assets.

### Segurança adicional do streaming

Prewarm precede descarregamento; tarefas opcionais limitadas a três operações e orçamento-alvo de 0,8 ms (um trabalho atômico pode ultrapassar o alvo). Regiões visíveis sempre restauradas imediatamente. Câmeras adicionais desativam streaming. O teste C# de compilação agora inclui 2.500 regiões com comparações reais de Bounds/GeometryUtility; ainda não executado. Corrigido o contador S para não acumular textos a cada amostra.

## Nona revisão — validação antes da publicação

- Unity 6.0 LTS: Burst 1.8.26 e APIs RenderMeshInstanced/RenderParams conferidas na documentação oficial. Isso não substitui compilação.
- Atlas: o código de cópia/padding e conversão de UV é compartilhado com um teste C# que verifica texels originais, bordas, recorte e upload RGBA32 no Editor. O teste é executado junto aos checks de topologia, índices espaciais e bounds antes de BuildPlayer.
- Streaming externo passa a ficar desligado por padrão até comparação visual e profiling. Ativável na ilha de testes por Streaming ON/OFF ou F9. Evita impor reconstrução de GameObjects não validada ao jogador.
- Workflow Android aceita development=true; a opção produz um Development Build compatível com Unity Profiler, sem mudar pacote, certificado ou saves. Um push que modifique o workflow exclusivamente na branch performance-engine-overhaul pode disparar o diagnóstico Android; não há trigger automático para commits comuns. Artefato de diagnóstico distinto, não destinado à publicação. A opção manual permanece disponível. Builds release continuam padrão para execução manual.
- Roteiro de validação: comparar mesma ilha, mesma semente, posição, horário, clima, preset, limite de FPS e estado térmico. Medir p95/p99, CPU/GPU, GC, draw calls e memória por no mínimo 60 s em praia, floresta, cidade, interior e travessia. Comparar Streaming OFF/ON e Instancing OFF/ON separadamente; testar entrada/saída de casas, construção, pesca, coleta, saves existentes, teleporte e cinema. Não publicar o APK de diagnóstico; verificar backups de saves antes de instalar (mesmo identificador de pacote).

## Décima revisão — geometria das árvores

O pipeline Blender revisa os FBX atuais de árvores, palmeiras, pinheiros, mangues, variantes de bioma e seus LODs, inclusive modelos legados elegíveis. Tenta dissolver subdivisões quase coplanares, com limites de até 15% por arquivo, sem alterar bordas abertas, costuras UV, materiais, transformações ou posições das copas. Validação de 24 projeções de silhueta (até 0,5% de diferença de máscara), limites de bounds e distância amostrada de superfície, seguida de reimportação do FBX. Arquivos sem candidato válido mantêm a geometria original; assets com referências externas de textura são preservados. O relatório JSON registra os resultados por arquivo. Workflow exclusivo da branch experimental, sem alteração de main. A redução efetiva depende da execução do Blender; ainda não é comprovada neste commit.
