# Fuga Lotada — documento de design

> Nome provisório. Quebra-cabeça de estacionamento com zumbis, para Android e iPhone, feito em Unity.
> Substitui o foco em tower defense (`../zumbi-td`, mantido como referência).

## 1. Ideia
Sobreviventes fazem fila num estacionamento lotado enquanto a horda se aproxima. O jogador tira os carros na
ordem certa para que cada grupo embarque e fuja.

## 2. Regras
- O estacionamento é uma grade; cada carro aponta para uma direção.
- Tocar num carro com a saída livre o leva a uma vaga de embarque. Com a saída bloqueada, ele só buzina.
- Há **4 vagas de embarque**.
- Os sobreviventes formam uma fila colorida. O primeiro entra num carro da sua cor que esteja na vaga.
- Carro cheio vai embora e libera a vaga. Capacidades: 4, 6 ou 10 lugares.
- **Vitória:** todos embarcam.
- **Derrota:** vagas cheias sem ninguém poder embarcar, ou a horda chega.

## 3. Zumbis
A horda avança **com o barulho**, não pelo relógio:
- tocar num carro bloqueado (buzina);
- levar à vaga um carro em que ninguém entra de imediato (motor esperando).

O jogador pensa com calma, mas cada erro custa. As três primeiras fases não têm horda.

Obstáculos, um de cada vez: zumbi parado bloqueando um carro, carro trancado com chave em outro carro,
sobrevivente com cor escondida, barricada.

## 4. Ajudas
Desfazer, vaga extra e chamar a fila (traz quem falta para lotar os carros nas vagas; substitui
o embaralhar, que poderia deixar uma fase sem solução). Toda fase precisa ser vencível sem elas.

## 5. Dinheiro (decidido)
Jogo grátis, com anúncio **somente por escolha** (em troca de uma ajuda). A compra única de um pacote de ajudas
fica para a versão 1.1, para lançar mais cedo.
Sem anúncio obrigatório, energia ou espera. A pesquisa de tower defense mostrou que anúncio forçado é uma
queixa forte no celular; falta confirmar isso no gênero Car Jam.

## 6. Tela e controles
Retrato, um toque, jogável com uma mão. Topo: fase e horda. Meio: fila e vagas. Baixo: estacionamento e ajudas.
Cada cor tem também um símbolo, para daltônicos.

## 7. Arte e som
Cartunesco, sem sangue, para manter a classificação etária baixa. Buzina, motor, gemidos e comemoração.

## 8. Idiomas (decidido)
Inglês, português do Brasil e espanhol (latino-americano, proposta), desde o primeiro lançamento.
- Nenhum texto fixo nas telas ou nas imagens. O protótipo usa uma tabela própria (`Texts.cs`); depois, Unity Localization.
- Idioma segue o do aparelho, com troca na tela; inglês como padrão.
- Nome, descrição e capturas da loja nos três idiomas.

## 9. Técnica
- Unity 6 LTS, 2D (proposta).
- Fases como dados (ScriptableObject ou JSON): grade, carros, fila e horda.
- **Verificador de fases** que confirma que cada uma tem solução.
- Regras separadas da interface, com testes automáticos.
- Progresso salvo no aparelho após cada fase.

## 10. Roteiro
| Marco | Entrega |
|---|---|
| 1 | Grade, carros e saída livre ou bloqueada |
| 2 | Vagas, fila, vitória e derrota |
| 3 | 20 fases e verificador |
| 4 | Horda e um obstáculo |
| 5 | Arte, som e tutorial |
| 6 | Teste fechado no Android e TestFlight no iPhone |
| 7 | Anúncios opcionais, compra e publicação |

## 11. Publicação (consultado em 29/12/2026, confirmar nas páginas oficiais)
| Item | Custo |
|---|---|
| Google Play | US$ 25, uma única vez |
| Apple Developer Program | US$ 99 por ano |
| Unity Personal | grátis até US$ 200 mil de receita e investimento em 12 meses |

- Comissão sobre vendas: em geral 15% para pequenos desenvolvedores. O Google está mudando as tarifas por região.
- Conta pessoal nova no Google Play: teste fechado com 12 pessoas por 14 dias seguidos antes de publicar.
- A versão de iPhone exige Xcode, num Mac próprio ou num serviço de compilação na nuvem.
