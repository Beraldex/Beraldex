# Última Barricada — documento de design

> Nome provisório. Tower defense de apocalipse zumbi para PC, feito em Unity.

## 1. Visão geral

Os sobreviventes se abrigaram num posto de gasolina. Hordas chegam pela estrada, e o jogador monta defesas com sucata para impedir que alcancem o abrigo.

| Item | Decisão |
|---|---|
| Plataforma | PC (Windows), mouse e teclado |
| Engine | Unity 6 LTS, C# |
| Visual | 2D visto de cima (proposta) |
| Partida | 10 ondas, cerca de 10 a 15 minutos |
| Público | Jogadores casuais de estratégia |

**Pilares**
1. **Leitura clara:** o jogador entende de relance o que cada torre e cada zumbi faz.
2. **Escolhas com custo:** nunca há sucata para tudo.
3. **O barulho atrai:** armas fortes chamam mais mortos (diferencial, ver seção 6).

## 2. Ciclo de jogo

1. **Preparação:** construir, melhorar ou vender torres. Sem limite de tempo.
2. **Onda:** zumbis seguem o caminho e as torres atacam sozinhas.
3. **Recompensa:** cada zumbi abatido dá sucata; a onda vencida dá um bônus.
4. Repetir até vencer a 10ª onda ou o abrigo chegar a 0 de vida.

## 3. Regras e economia

- Vida do abrigo: **20**.
- Sucata inicial: **150**.
- Bônus por onda: **20 + 5 × número da onda**.
- Vender torre devolve **70%** do investido.
- Torres só em lotes marcados ao lado do caminho.

## 4. Torres (primeira versão)

Alcance em tiles (quadrados do mapa).

| Torre | Custo | Dano | Ataques/s | Alcance | Barulho | Papel |
|---|---|---|---|---|---|---|
| Atirador | 50 | 10 | 2,0 | 3,0 | 2 | Alvo único, barata |
| Arame farpado | 40 | — | — | no próprio trecho | 0 | Reduz a velocidade em 40% |
| Molotov | 90 | 15 em área (raio 1) | 0,7 | 2,5 | 1 | Contra grupos |

Cada torre tem 3 níveis. Proposta: melhorar custa 75% do preço base e aumenta o dano em 50% (no arame, +10 pontos de lentidão).

**Prioridade de alvo:** o zumbi mais próximo do abrigo.

## 5. Zumbis (primeira versão)

| Zumbi | Vida | Velocidade (tiles/s) | Sucata | Dano ao abrigo | Ideia |
|---|---|---|---|---|---|
| Andarilho | 50 | 1,0 | 5 | 1 | Base da horda |
| Corredor | 30 | 2,2 | 7 | 1 | Passa por defesa lenta |
| Brutamontes | 300 | 0,6 | 25 | 5 | Exige foco e melhorias |

### Ondas

| Onda | Andarilhos | Corredores | Brutamontes |
|---|---|---|---|
| 1 | 8 | 0 | 0 |
| 2 | 12 | 0 | 0 |
| 3 | 10 | 5 | 0 |
| 4 | 15 | 8 | 0 |
| 5 | 12 | 5 | 1 |
| 6 | 20 | 10 | 1 |
| 7 | 15 | 20 | 2 |
| 8 | 30 | 15 | 2 |
| 9 | 25 | 25 | 4 |
| 10 | 40 | 30 | 6 |

Todos os números são um ponto de partida e precisam de teste.

## 6. Diferencial: barulho (entra depois do protótipo)

Cada torre barulhenta soma pontos a um medidor. Ao encher, uma horda extra ataca na onda seguinte. O jogador escolhe entre poder de fogo e discrição (besta silenciosa, armadilhas).

## 7. Interface

- Topo: sucata, vida do abrigo, onda atual e medidor de barulho (futuro).
- Rodapé: botões das torres (atalhos 1, 2, 3).
- Clique na torre: alcance, melhorar, vender.
- **Espaço** inicia a onda, **F** acelera 2×, **Esc** pausa.

## 8. Arte e som

- Protótipo com formas simples e cores distintas.
- Depois, pacotes gratuitos com licença verificada (por exemplo, Kenney.nl, CC0).
- Sons essenciais: tiro, fogo, gemido, alarme de onda, dano no abrigo.

## 9. Fora do escopo inicial

Vários mapas, campanha, herói controlável, multiplayer, salvamento de progresso e versão mobile.

## 10. Decisões em aberto

1. 2D de cima (proposta) ou 3D?
2. Tom sério ou cartunesco?
3. Caminho fixo (proposta) ou o jogador desenha o labirinto com barricadas?
4. O nome "Última Barricada" fica?
