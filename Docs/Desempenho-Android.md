# Desempenho do Evergrove no Android

Auditoria de 5 de dezembro de 2026. A referência é a revisão `0aed61f`, já com visitantes, feira comunitária e interiores reformulados. Os relatos de dois jogadores motivaram a investigação. Sem uma captura dos aparelhos durante a queda, é possível identificar trabalho repetido no código, mas a causa dominante em cada aparelho continua em aberto.

## Comparação antes e depois

| Medição | Referência | Atualização |
| --- | ---: | ---: |
| Candidatos examinados em 2.400 consultas espaciais | 8.400.000 | 374.459 |
| Mediana de uma busca de rota no teste de CPU | 0,538 ms | 0,365 ms |
| Triângulos nos 19 modelos de interiores | 71.576 | 70.676 |
| Vértices nos mesmos modelos | 96.457 | 95.269 |
| Tamanho dos modelos EVH1 descomprimidos | 3.176.668 bytes | 3.137.356 bytes |
| Tamanho dos mesmos arquivos comprimidos no repositório | 732.045 bytes | 724.215 bytes |

**Consultas e rotas.** Os testes executaram os métodos C# de cada revisão em .NET 8 no Linux, com vetores equivalentes e terreno sintético. O teste espacial gerou 4.000 recursos com semente 42, removeu um a cada oito e consultou raios de 2, 20, 22, 23 e 24 unidades. As duas versões retornaram os mesmos recursos na mesma ordem nas 2.400 consultas, inclusive nas coordenadas negativas. Para as rotas, foram usados mapas 32 × 32, obstáculos com probabilidade de 24% e uma barreira completa a cada quatro mapas. Após 12 aquecimentos, as 200 buscas produziram 150 rotas idênticas e 50 destinos inalcançáveis nas duas versões. Os tempos são específicos dessa bancada e dessa carga.

**Modelos.** Os 19 arquivos foram regenerados com Blender 4.3.2. Cada triângulo mantido foi comparado com a referência por posição, normal, ordem dos vértices e material. O exportador remove faces contidas no volume interno de uma caixa opaca e compacta os índices. Em oito direções por modelo, os 350.208 raios de comparação encontraram a mesma silhueta e profundidade, com tolerância de 0,00002 unidade. Em dois raios no piso cottage, a busca geométrica selecionou materiais diferentes à mesma profundidade sobre superfícies coincidentes. Os triângulos visíveis preservam sua ordem de desenho no arquivo. A inspeção em URP no aparelho continua pendente.

## Alterações por cenário

| Cenário | Trabalho eliminado ou distribuído | Verificação |
| --- | --- | --- |
| Floresta | A animação de coleta percorre apenas os recursos atingidos. Árvores, poleiros e cogumelos próximos usam células de 12 unidades. O atualizador distribui o LOD das frutíferas. Copas e cipós com textura branca explícita pulam essa leitura no shader. | Equivalência das consultas e da ordem de visita. Os 18 cogumelos decorativos possíveis reutilizam instâncias. |
| Praia | Os parâmetros das ondas usados pelo shader são calculados quando o espectro muda. A construção da água reutiliza as amostras de costa e libera a cópia de CPU da malha estática após o envio à GPU. | Revisão das fórmulas, dos setores e do caminho de abertura de novos canais. |
| Vila e feira | A busca A* usa uma fila de prioridade reutilizável com desempate estável. Buscas de rotina ociosa podem passar para o quadro seguinte. O seletor de atividades reutiliza os buffers de candidatos. Moradores e água compartilham os planos de visão da câmera. Luzes dos postes só recebem mudanças necessárias. | Teste de rotas. Revisão dos pontos de entrada de visitantes e feiras. |
| Interiores | Guardar, mover e colocar um móvel atualiza sua instância. A edição de um móvel comum dispensa reconstruir a casa, a grade e as luminárias. As malhas de interiores continuam compartilhando a paleta. | Comparação binária e geométrica dos 19 modelos. |
| Sessões longas e saves | Eventos reutilizam materiais emissivos por material de origem e tipo de brilho. O menu lê o resumo de cada slot uma vez ao abrir a lista. O backup evita desserializar novamente uma cópia idêntica à última gravada pelo mesmo mundo e slot. | Conteúdo dos 15 tipos serializáveis idêntico à referência. O carregamento continua validando o save primário e o backup. |

Instancing dos materiais compatíveis, SRP Batcher e frame pacing otimizado do Android já estavam habilitados. Permanecem os presets, a resolução selecionada, a densidade de vegetação, a distância das transições LOD, as sombras, a refração e os efeitos cinematográficos. A ilha procedural não recebeu dados de oclusão pré-calculados. A auditoria não encontrou medição que justificasse introduzi-los.

## Monitor e validação

O monitor fica em **Pausa → Configurações → Monitor**. Ele exibe FPS, tempos disponíveis de CPU e GPU, p95 e pior quadro da janela de aproximadamente um segundo, memória alocada pela Unity, triângulos, draw calls, batches e SetPass. A contagem aproximada de objetos cobre a hierarquia ativa da ilha ou do interior e é distribuída entre quadros. O estado térmico do Android é consultado a cada dez segundos em aparelhos compatíveis. A memória da Unity cobre suas alocações e pode divergir do total do processo.

A análise diferencial com Roslyn em modo Android, usando referências externas da Unity 2021, encontrou os mesmos diagnósticos nas duas revisões. A validação integral exige o Editor 6000.0.83f1 e URP 17.0.4. Nesta bancada não havia Editor licenciado, telefone conectado nem saves reais dos jogadores. FPS, p95 no dispositivo, tempo de GPU, consumo do processo, draw calls e comportamento térmico prolongado aguardam uma captura em hardware. A medição de rotas e a comparação de modelos não estimam esses valores.

Uma comparação em aparelho deve usar as duas versões, o mesmo save, câmera, preset e limite de FPS, com temperatura inicial semelhante. O percurso inclui mata densa, praia com a água em vista, vila à noite, feira com visitantes e uma casa mobiliada. Repetir o percurso após 30 minutos permite comparar o estado térmico com o p95 e o tempo de GPU. O alvo de 60 FPS corresponde a cerca de 16,7 ms por quadro.

## Limpeza de todos os arquivos de modelos

A compilação Android nº 53 da revisão de desempenho `bcf3954` passou na geração, assinatura e verificação do APK. A limpeza de modelos abaixo foi realizada sobre essa revisão.

| Formato | Arquivos examinados | Arquivos alterados | Triângulos antes | Triângulos depois |
| --- | ---: | ---: | ---: | ---: |
| FBX, incluindo LODs | 324 | 42 | 1.806.714 | 1.790.823 |
| Malhas EVH1 e EVG1 | 121 | 33 | 2.725.771 | 2.721.611 |
| Total | 445 | 75 | 4.532.485 | 4.512.434 |

A contagem FBX considera a triangulação de cada polígono. As malhas de personagens mantêm os pesos de skinning e os índices de vértice. A remoção de faces internas exige uma casca rígida, fechada e convexa. Modelos sujeitos a deformação recebem verificações mais restritas. As 101 imagens PNG armazenadas como arquivos bytes foram identificadas pela assinatura. A contagem abrange assets de modelos no repositório. Terreno procedural e primitivas criadas em execução ficam fora dela.

O Blender 4.3.2 reimportou os 42 FBX modificados. Uma segunda auditoria dos 445 arquivos encontrou zero remoções adicionais pelos critérios adotados. O tamanho combinado dos 75 arquivos alterados passou de 15.399.653 para 15.149.110 bytes. Os resultados quantificam geometria e armazenamento. O impacto no tempo de GPU e no FPS do aparelho ainda requer medição.
