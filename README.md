# Floresta Viva

Jogo de realidade virtual feito no Unity para a matéria de RV.

É um jogo de plataforma dentro de uma floresta, e o objetivo é explorar e conhecer todas as áreas dela. No VR você anda pelas âncoras (é só olhar pra elas) e vai passando por pedras, cogumelos gigantes e plataformas até chegar em cada lugar. No caminho tem uns sustos e um vulto que aparece no meio das árvores.

Roda no celular com óculos VR (tipo VR Box / Cardboard) e também tem uma versão pra PC.

## Como rodar

1. Criar um projeto 3D no Unity (usei o 6.3 LTS)
2. Copiar a pasta `FlorestaRV` pra dentro de `Assets`
3. No menu **Floresta RV**, clicar em **Gerar Cena VR (Celular)** ou **Gerar Cena PC**
4. Dar play

No editor dá pra testar com o mouse, e a tecla V mostra a tela dividida do óculos.

## Gerar o apk

File > Build Profiles > Android > Switch Platform. Deixar só a cena `Floresta_VR` marcada e clicar em Build.

Se a imagem ficar torta no óculos, é só mudar o Roll Correction no objeto JogadorVR.

## Controles

**VR:** olhar pra âncora pra se mover, olhar pra semente pra pegar, tocar na tela ativa na hora, dois dedos na tela recentraliza a visão.

**PC:** WASD anda, mouse olha, espaço pula, shift corre, R volta pro checkpoint.

## Áreas

Entrada, Clareira dos Vagalumes, Lago Cristalino, Bosque dos Cogumelos, Árvore Anciã, Pântano Sombrio, Cachoeira Escondida e a Cabana Abandonada (essa é escondida).
