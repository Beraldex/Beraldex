# Gera TEXTOS.md e confere os limites de caracteres das lojas.
L = {
 "Inglês (en-US)": dict(
  name="Honk of the Dead: Zombie Jam", subtitle="Color car puzzle vs. horde",
  short="Free the right cars, save the survivors and escape before the zombies arrive!",
  promo="The parking lot is jammed and the horde is coming. Pick the right car and get everyone out!",
  keywords="parking,puzzle,color,sort,traffic,survival,escape,bus,brain,logic,offline",
  desc="""The parking lot is jammed. The survivors are waiting. And the horde is getting closer.

Tap a car with a clear way out and send it to a boarding spot. Survivors only get into cars of their own color. With just a few spots, the order you choose makes all the difference.

HOW TO PLAY
• Tap a car whose way out is clear
• Watch the colors in the queue
• Fill the cars so they can leave
• Keep quiet: honks and idling engines attract zombies

FEATURES
• 1000 levels, no timer: think at your own pace
• Rebuild the refuge with the survivors you rescue
• Coins, win streaks and a daily gift
• 15 places, from the supermarket to the snowy mountain
• Locked cars, clinging zombies, alarms, gates and storms
• Flares, barricades and extinguishers against the horde
• Undo, extra spot and fill the parked cars when you get stuck
• Optional color symbols, to help color-blind players
• Ads only when you choose to watch one
• English, Portuguese and Spanish

Can you get everyone out?"""),
 "Português (pt-BR)": dict(
  name="Honk of the Dead: Zumbis", subtitle="Puzzle de carros coloridos",
  short="Libere os carros certos, salve os sobreviventes e fuja antes dos zumbis!",
  promo="O estacionamento travou e a horda está chegando. Escolha o carro certo e tire todos dali!",
  keywords="estacionamento,quebra-cabeça,cores,trânsito,sobrevivência,fuga,ônibus,lógica,offline",
  desc="""O estacionamento está lotado. Os sobreviventes estão esperando. E a horda está cada vez mais perto.

Toque num carro com a saída livre e leve-o até uma vaga de embarque. Cada sobrevivente só entra em carro da sua cor. Com poucas vagas, a ordem das suas escolhas faz toda a diferença.

COMO JOGAR
• Toque num carro com o caminho livre
• Fique de olho nas cores da fila
• Lote os carros para eles partirem
• Faça silêncio: buzina e motor parado atraem zumbis

DESTAQUES
• 1000 fases sem cronômetro: pense no seu ritmo
• Reconstrua o refúgio com os sobreviventes resgatados
• Moedas, vitórias seguidas e prêmio diário
• 15 lugares, do supermercado à montanha nevada
• Carros trancados, zumbis agarrados, alarmes, portões e tempestades
• Sinalizador, barricada e extintor contra a horda
• Desfazer, vaga extra e lotar os carros parados quando travar
• Símbolos nas cores (opcional), para daltônicos
• Anúncios só quando você escolher assistir
• Português, inglês e espanhol

Você consegue tirar todo mundo dali?"""),
 "Espanhol (es-419)": dict(
  name="Honk of the Dead: Zombis", subtitle="Puzzle de autos de colores",
  short="¡Libera los autos correctos, salva a los supervivientes y escapa de los zombis!",
  promo="El estacionamiento está atascado y la horda se acerca. ¡Elige bien el auto y saca a todos!",
  keywords="estacionamiento,rompecabezas,colores,tráfico,supervivencia,fuga,autobús,lógica,offline",
  desc="""El estacionamiento está repleto. Los supervivientes esperan. Y la horda está cada vez más cerca.

Toca un auto con la salida libre y llévalo a un lugar de embarque. Cada superviviente solo sube a un auto de su color. Con pocos lugares, el orden en que eliges marca la diferencia.

CÓMO JUGAR
• Toca un auto con el camino libre
• Vigila los colores de la fila
• Llena los autos para que puedan salir
• Silencio: las bocinas y los motores encendidos atraen zombis

CARACTERÍSTICAS
• 1000 niveles sin cronómetro: piensa a tu ritmo
• Reconstruye el refugio con los supervivientes rescatados
• Monedas, rachas de victorias y premio diario
• 15 lugares, del supermercado a la montaña nevada
• Autos cerrados, zombis aferrados, alarmas, portones y tormentas
• Bengalas, barricadas y extintores contra la horda
• Deshacer, lugar extra y llenar los autos estacionados cuando te atasques
• Símbolos en los colores (opcional), para daltónicos
• Anuncios solo cuando tú decidas verlos
• Español, inglés y portugués

¿Puedes sacar a todos de ahí?"""),
}
FIELDS = [("name","Nome (Google Play e Apple)",30), ("short","Descrição curta (Google Play)",80),
          ("subtitle","Subtítulo (Apple)",30), ("promo","Texto promocional (Apple)",170),
          ("keywords","Palavras-chave (Apple)",100), ("desc","Descrição completa (as duas)",4000)]
out = ["# Textos das lojas", "", "Gerado por `gerar_textos.py`. Os limites de caracteres são conferidos pelo script.", "",
 "**Antes de publicar:** conferir se os nomes estão livres nas lojas e como marca, revisar o espanhol com um",
 "falante nativo e confirmar que o jogo final tem tudo o que a descrição promete.", ""]
for lang, t in L.items():
    out += [f"## {lang}", ""]
    for key, label, limit in FIELDS:
        n = len(t[key])
        assert n <= limit, (lang, key, n, limit)
        out += [f"**{label}** ({n}/{limit})", "", "```", t[key], "```", ""]
open("TEXTOS.md", "w", encoding="utf-8").write("\n".join(out))
print({l: {k: len(v) for k, v in t.items()} for l, t in L.items()})
