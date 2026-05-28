# Ascend From Sub5 Hell

Projeto Unity 2D top-down/dungeon crawler.

## Estrutura

- `Assets/Art`: sprites finais importados pela Unity.
- `Assets/Boss`: PNG usado pelo Boss final.
- `Assets/Generated`: sprites gerados pelo bootstrap/editor tooling.
- `Assets/Inimigos`: PNGs usados pelos inimigos comuns.
- `Assets/Prefabs`: prefabs jogaveis, itens e props.
- `Assets/Scenes`: cenas Unity.
- `Assets/Scripts/Boss`: ativacao, IA, ataques e vida do Boss final.
- `Assets/Scripts/Core`: gerencia global, camera, audio e carregamento.
- `Assets/Scripts/Dungeon`: geracao de mapa, tilemaps, minimapa e fog.
- `Assets/Scripts/Items`: pickups e controle de colecao.
- `Assets/Scripts/Player`: controle, vida e ataques do player.
- `Assets/Scripts/UI`: HUD, menus e telas.
- `Assets/Tilemaps`: tiles usados pelo dungeon generator.
- `SourceAssets`: artes-fonte e referencias fora do pipeline direto da Unity.

## Regra de Organizacao

Arquivos que a Unity usa em runtime ficam em `Assets/`.
Arquivos brutos, referencias e fontes externas ficam em `SourceAssets/`.
