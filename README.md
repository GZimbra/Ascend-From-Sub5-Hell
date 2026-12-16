<div align="center">
  <img src="docs/img/banner.svg" width="100%" alt="Jogo 2D de exploração de masmorra em Unity" />

  <h1>《 Ascend From Sub5 Hell — Dungeon crawler 2D 》</h1>

  <p>Jogo top-down em Unity: explore uma masmorra gerada a cada partida, reúna três itens e derrote o boss com martelos arremessados.</p>

  <p>
    <img src="https://img.shields.io/badge/Unity-6000.4.7f1-000000?style=flat-square&logo=unity&logoColor=white" alt="Unity 6000.4.7f1" />
    <img src="https://img.shields.io/badge/C%23-gameplay-239120?style=flat-square" alt="C# no gameplay" />
    <img src="https://img.shields.io/badge/URP-2D-2196F3?style=flat-square" alt="Universal Render Pipeline 2D" />
    <img src="https://img.shields.io/badge/Vers%C3%A3o-1.0-555555?style=flat-square" alt="Versão 1.0" />
  </p>
</div>

## Sobre o Repositório

Projeto Unity completo. O que o jogo usa em execução fica em `Assets/`; artes-fonte e referências ficam em `SourceAssets/`.

```text
Assets/Scenes/            menu, título e jogo
Assets/Scripts/Dungeon/   geração do mapa, minimapa e névoa
Assets/Scripts/Player/    movimento, vida e martelos
Assets/Scripts/Enemy/     tipos de inimigo e spawn
Assets/Scripts/Boss/      ataques, fases e vida do boss
Assets/Scripts/Items/     itens e progresso
Assets/Scripts/Core/      estado do jogo, câmera, áudio e cenas
Assets/Scripts/UI/        HUD, menus e telas
Assets/Prefabs/           personagens, itens e objetos
SourceAssets/             arquivos brutos fora do jogo
```

## Projeto

### Objetivo

1. Explore a masmorra e encontre os três itens.
2. Ao pegar o terceiro, o boss aparece.
3. Derrote o boss para vencer.

### Controles

| Ação | Teclado e mouse | Controle |
| --- | --- | --- |
| Mover | `WASD` ou setas | Analógico esquerdo ou direcional |
| Mirar | Mouse | — |
| Arremessar martelo | Botão esquerdo, segure para repetir | Botão oeste (`X` ou `□`) |

### Itens

| Item | Efeito ao pegar |
| --- | --- |
| Pedaço de Gelo | Reduz a velocidade pela metade por 2 s |
| Gwasha | Recupera 20 de vida |
| Água de Coco | Aumenta a velocidade em 80% por 5 s |

### Recursos

- **Mapa gerado por partida:** de 8 a 10 salas ligadas por corredores, com minimapa e névoa.
- **Munição:** 12 martelos, com recarga automática.
- **Boss em duas fases:** golpe corpo a corpo, investida, grito e zonas de sombra. Abaixo de metade da vida ele fica mais rápido e causa mais dano.

Os valores são os padrões dos scripts e podem ser alterados nos prefabs.

## Tecnologias

| Tecnologia | Uso |
| --- | --- |
| Unity 6000.4.7f1 | Motor do jogo |
| Universal Render Pipeline 17.4 | Renderização e luz 2D |
| Input System 1.19 | Teclado, mouse e controle |
| Tilemap e Tilemap Extras | Montagem da masmorra |
| Git LFS | Imagens do projeto |

## Como Rodar

### Pré-requisitos

- Unity Hub com o editor **6000.4.7f1**
- Git LFS: sem ele, as imagens vêm como arquivos de texto e não abrem

### Passos

```bash
git lfs install
git clone https://github.com/GZimbra/Ascend-From-Sub5-Hell.git
```

1. No Unity Hub, adicione a pasta clonada e abra o projeto.
2. Abra `Assets/Scenes/MainMenu.unity`.
3. Pressione **Play**.

Para gerar o executável, use **File → Build Profiles**.

---

<div align="center">
  <sub>Desenvolvido por <a href="https://github.com/GZimbra">GZimbra</a></sub>
</div>
