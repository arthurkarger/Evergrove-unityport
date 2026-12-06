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
