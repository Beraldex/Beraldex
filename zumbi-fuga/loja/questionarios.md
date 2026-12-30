# Respostas para os questionários das lojas

**Rascunho.** Os formulários mudam, e a lista de dados do AdMob abaixo não foi conferida na documentação do
Google (bloqueada neste ambiente). Confira a página de divulgação de dados do SDK antes de enviar.
Valem para a versão 1.0: anúncio com recompensa, sem compras, sem conta e sem chat.

## Classificação etária (Google Play e Apple)
| Pergunta | Resposta |
|---|---|
| Categoria | Jogo, quebra-cabeça |
| Violência | Realista, sem sangue: se a horda alcança a fila, zumbis atacam pessoas e elas caem |
| Sangue | Não |
| Medo ou terror | Moderado: zumbis, gritos e gemidos |
| Sexo, nudez, palavrões, drogas | Não |
| Jogos de azar, itens aleatórios pagos | Não |
| Usuários conversam ou trocam conteúdo | Não |
| Compartilha a localização com outros | Não |
| Compras digitais | Não (na 1.0) |
| Contém anúncios | **Sim** |

## Público-alvo
13 anos ou mais. Não marcar faixas abaixo de 13.

## Google Play: segurança dos dados (por causa do AdMob)
| Tipo de dado | Coletado e compartilhado | Para quê |
|---|---|---|
| Localização aproximada (pelo IP) | Sim | Publicidade, análise, prevenção a fraude |
| Interações no app | Sim | Publicidade, análise |
| Diagnósticos e desempenho | Sim | Análise |
| ID do dispositivo ou de publicidade | Sim | Publicidade, análise, prevenção a fraude |

- Criptografado em trânsito: sim.
- Conta de usuário: não há.
- Declaração de ID de publicidade: **sim**, usado para publicidade.

## Apple: privacidade do app
Identificadores (ID do dispositivo), localização aproximada, dados de uso (interações e publicidade) e
diagnósticos, para publicidade de terceiros. Marcar **usado para rastreamento** e configurar o pedido de
permissão de rastreamento (mensagem do AdMob).

## Outros campos
- **Criptografia (Apple):** o jogo só usa a criptografia padrão (HTTPS, via SDK), o que costuma ser isento.
- **Política de privacidade:** endereço onde `../privacidade.html` for publicado.
- **Acesso ao app:** tudo disponível sem login.
