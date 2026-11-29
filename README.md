# Evergrove Unity — protótipo 0.0.1
Portabilidade experimental do Evergrove Godot 0.6.7 (commit 6b2317be7a4f7e1b4497be2bf4237222e6323ee0). Unity 6, C#, renderizador Built-in provisório. Não compilado em Unity neste ambiente.

## Incluído
Inventário 24 slots, ferramentas com desgaste, lógica de clima, grade de construção, fórmulas dos quatro mapas, movimentação e câmera ortográfica, preparo do solo e geometria provisória. Os mapas são planos, sem pontes ou água real. Trocar mapa reinicia o estado experimental.

## Pendente
URP, modelos Blender, clima visual, construção completa, NPCs, crafting, agricultura completa, menus e saves. Não importa saves Godot.

## Compilação
Unity 6000.0.60f1. No editor: Evergrove > Create prototype scene. GameCI: configure licença válida e secrets de Actions conforme https://game.ci/docs/github/activation/ e execute manualmente Build Unity prototype. Android usa identificador independente com.evergrove.unity.prototype. Não publique senha ou licença nos arquivos do projeto. Os artefatos só existem depois de compilação bem-sucedida.

## Unity Build Automation
A cena inicial `Assets/Scenes/Prototype.unity` está versionada e habilitada em EditorBuildSettings. Use Unity 6000.0.60f1, branch main e a lista de cenas do projeto. Para Android, configure APK (não AAB), ARM64/IL2CPP e orientação horizontal no alvo; opcionalmente configure o método Pre-Export `Evergrove.Editor.PrototypeBuilder.Prepare` para aplicar as configurações do protótipo sem iniciar uma segunda build. O código utiliza o Input Manager legado nativo (não é um pacote UPM). Se necessário, confirme Active Input Handling = Input Manager (Old). A compilação e a execução ainda precisam ser verificadas em Unity.

## Migração incremental do Godot (02c35d2)
Primeira etapa: menu, três saves novos da Unity, criação de personagem, escolha de mapa, recursos, seis culturas, receitas, economia, amizade, pedidos, construção simplificada, áudio e textura de grama originais. Ainda não é paridade: modelos Blender importados, terrenos em relevo, interiores, baús, progressão de moradores, menus finais, animações completas e importação de saves Godot pendentes. Gerador Blender original preservado em Tools/Original; não executado pela Unity Cloud. Validar compilação e execução antes de distribuir.

O workflow Generate original Evergrove Unity models executa o gerador Blender original sem licença Unity, exporta FBX/PNG e versiona os resultados em Assets/Resources/Generated. O runtime usa esses modelos para árvores, cabelo, cabeça, roupas e móveis compatíveis quando presentes; enquanto a geração não terminar, usa fallback procedural. O workflow e a importação FBX ainda não foram validados.
