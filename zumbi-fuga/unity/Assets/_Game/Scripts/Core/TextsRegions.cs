using System;
using System.Collections.Generic;

namespace FugaLotada.Core
{
    /// <summary>
    /// Textos das regiões. Uma linha por texto: chave | inglês | português | espanhol.
    /// rg/rt: região e tema. mk/mb/mc: nome, o que entrega e a cena de cada marco ("~" separa as falas). pj: trabalhos. pk: escolhas. ms/mi/mo/mw: missões.
    /// </summary>
    public static partial class Texts
    {
        static Dictionary<string, string[]> Load(params string[] tables)
        {
            var all = new Dictionary<string, string[]>();
            foreach (string table in tables)
                foreach (string line in table.Split('\n'))
                {
                    var p = line.Trim().Split('|');
                    if (p.Length == 4) all.Add(p[0], new[] { p[1], p[2], p[3] });
                    else if (p[0].Length > 0) throw new FormatException("Texto incompleto: " + line);
                }
            return all;
        }

        static readonly Dictionary<string, string[]> Districts = Load(@"
map|City map|Mapa da cidade|Mapa de la ciudad
city|City|Cidade|Ciudad
win_step|{0}: {1}|{0}: {1}|{0}: {1}
demo0|Honk|Buzina|Bocina
demo1|Engine waiting|Motor esperando|Motor en espera
demo2|Alarm|Alarme|Alarma
demo_steps|{0} step(s)|{0} passo(s)|{0} paso(s)
credits_text|Outbreak Lot~~People, zombies and animations: Microsoft Rocketbox (MIT)~Vehicles, buildings and props: mint.gg (CC0)~Floors and street objects: Poly Haven (CC0)~Sounds and music: OpenGameArt (CC0)~End music: Cleyton Kauffman~Crowd sound: StarNinjas~Fonts: Bebas Neue and Barlow Condensed (OFL)~~Thank you for bringing everyone home.|Outbreak Lot~~Pessoas, zumbis e animações: Microsoft Rocketbox (MIT)~Veículos, construções e objetos: mint.gg (CC0)~Pisos e objetos de rua: Poly Haven (CC0)~Sons e músicas: OpenGameArt (CC0)~Música de fim: Cleyton Kauffman~Som de multidão: StarNinjas~Letras: Bebas Neue e Barlow Condensed (OFL)~~Obrigado por levar todo mundo para casa.|Outbreak Lot~~Personas, zombis y animaciones: Microsoft Rocketbox (MIT)~Vehículos, edificios y objetos: mint.gg (CC0)~Pisos y objetos de la calle: Poly Haven (CC0)~Sonidos y música: OpenGameArt (CC0)~Música final: Cleyton Kauffman~Sonido de multitud: StarNinjas~Letras: Bebas Neue y Barlow Condensed (OFL)~~Gracias por llevar a todos a casa.
map_open|Map|Mapa|Mapa
map_level|Opens when you win level {0}|Abre quando você vencer a fase {0}|Se abre al ganar el nivel {0}
map_done|Complete|Concluída|Completa
map_next|Next: {0} at level {1}|Próximo: {0} na fase {1}|Próximo: {0} en el nivel {1}
map_all|Every district is ready|Todas as regiões estão prontas|Todas las regiones están listas
map_here|You are here|Você está aqui|Estás aquí
map_hole|Win level {0}, left behind, to open new districts|Vença a fase {0}, que ficou para trás, para abrir novas regiões|Gana el nivel {0}, que quedó atrás, para abrir nuevas regiones
map_old|First settlement|Primeiro assentamento|Primer asentamiento
map_now|Current district|Região atual|Región actual
city_first|First settlement complete!|Primeiro assentamento concluído!|¡Primer asentamiento completo!
city_across|Lights are on across the road: win level {0}|Há luzes do outro lado da estrada: vença a fase {0}|Hay luces al otro lado de la ruta: gana el nivel {0}
city_supply2|{0} more people for the next {1} coins|Faltam {0} pessoas para mais {1} moedas|Faltan {0} personas para otras {1} monedas
city_why|{0} more people: {1}. {2}|Mais {0} pessoa(s): {1}. {2}|{0} persona(s) más: {1}. {2}
win_goal|{0} more level(s): {1}|Faltam {0} fase(s): {1}|Faltan {0} nivel(es): {1}
win_mark|New in the city: {0}|Novo na cidade: {0}|Nuevo en la ciudad: {0}
win_work|{0}: {1}|{0}: {1}|{0}: {1}
win_region|New district: {0}|Nova região: {0}|Nueva región: {0}
see_city|See the city|Ver a cidade|Ver la ciudad
see_square|See the square|Ver a praça|Ver la plaza
work0|Not started|Ainda não começou|Sin empezar
work1|Ground cleared|Terreno limpo|Terreno limpio
work2|Materials delivered|Materiais entregues|Materiales entregados
work3|Structure is up|Estrutura de pé|Estructura en pie
work4|Roof in place|Telhado no lugar|Techo colocado
work5|Lights on, almost there|Luzes acesas, falta pouco|Luces encendidas, falta poco
work6|Open|Aberta|Abierta
d_level|Ready at level {0}|Fica pronta na fase {0}|Lista en el nivel {0}
d_scene|Watch the scene|Ver a cena|Ver la escena
d_again|Watch the scene again|Rever a cena|Ver la escena otra vez
d_pick|Choose the look|Escolher a aparência|Elegir la apariencia
d_free|Free. Change it whenever you like.|De graça. Troque quando quiser.|Gratis. Cámbialo cuando quieras.
d_project|Choose the work|Escolher o trabalho|Elegir el trabajo
d_projects|Each new level won moves the chosen work forward. Switching keeps what was done.|Cada fase nova vencida faz andar o trabalho escolhido. Trocar guarda o que já foi feito.|Cada nivel nuevo ganado hace avanzar el trabajo elegido. Cambiar conserva lo hecho.
d_trips3|Garage expeditions help too.|Expedições à Oficina também ajudam.|Las expediciones al Taller también ayudan.
d_trips|Expeditions help too.|Expedições também ajudam.|Las expediciones también ayudan.
d_points|{0} of {1}|{0} de {1}|{0} de {1}
d_working|In progress|Em andamento|En marcha
d_ready|Done|Pronto|Listo
d_start|Work on this|Trabalhar neste|Trabajar en este
d_stored|{0} win(s) stored for the next work|{0} vitória(s) guardada(s) para o próximo trabalho|{0} victoria(s) guardada(s) para el próximo trabajo
d_missions|Missions|Missões|Misiones
d_mural|Open the mural|Abrir o mural|Abrir el mural
d_photo|See before and after|Ver antes e depois|Ver antes y después
d_cars|See the vehicles|Ver os veículos|Ver los vehículos
d_trophies|See the trophies|Ver os troféus|Ver los trofeos
d_demo|Hear the sensors|Ouvir os sensores|Escuchar los sensores
d_trip|Go to the Watchtower|Ir para a Torre de vigia|Ir a la Torre
d_joint|Rescue with a friend|Resgate com um amigo|Rescate con un amigo
d_ending|Watch the ending again|Rever o encerramento|Ver el final otra vez
d_credits|Credits|Créditos|Créditos
before|Before|Antes|Antes
after|Now|Agora|Ahora
mural|Mural of stories|Mural de histórias|Mural de historias
mural_sub|{0} of {1} stories told|{0} de {1} histórias contadas|{0} de {1} historias contadas
mural_wait|A new story at level {0}|Uma história nova na fase {0}|Una historia nueva en el nivel {0}
mural_scene|Scenes|Cenas|Escenas
news_object|Found: {0}|Encontrado: {0}|Encontrado: {0}
news_photo|New photo in the album: {0}|Foto nova no álbum: {0}|Foto nueva en el álbum: {0}
welcome|The city grew while you played|A cidade cresceu enquanto você jogava|La ciudad creció mientras jugabas
welcome1|You already won {0} levels, so {1} district(s) and {2} work(s) are open. Nothing was lost, and the stories wait for you at each place.|Você já venceu {0} fases, então {1} região(ões) e {2} obra(s) já estão abertas. Nada se perdeu, e as histórias esperam por você em cada lugar.|Ya ganaste {0} niveles, así que {1} región(es) y {2} obra(s) ya están abiertas. Nada se perdió, y las historias te esperan en cada lugar.
plaque100|100 levels complete|100 fases concluídas|100 niveles completados
call1000|The last call on the map|O último pedido do mapa|La última llamada del mapa
call1000_1|Keys, a gate and thunder: everything is in plain sight, and you have learned it all. Three people are marked with a heart, a star and a diamond. Bring everyone home.|Chave, portão e trovão: está tudo à vista, e você já aprendeu tudo. Três pessoas estão marcadas com coração, estrela e losango. Traga todo mundo para casa.|Llave, portón y trueno: todo está a la vista y ya lo aprendiste todo. Tres personas están marcadas con corazón, estrella y rombo. Trae a todos a casa.
after_title|City Rebuilder|Reconstrutor da Cidade|Reconstructor de la Ciudad
after_text|You finished the campaign. Everything stays yours: choose what to do.|Você concluiu a campanha. Tudo continua seu: escolha o que fazer.|Terminaste la campaña. Todo sigue siendo tuyo: elige qué hacer.
after_levels|Revisit levels|Revisitar fases|Volver a los niveles
after_stars|Complete stars: {0} left|Completar estrelas: faltam {0}|Completar estrellas: faltan {0}
after_all|All 3,000 stars!|Todas as 3.000 estrelas!|¡Las 3.000 estrellas!
after_city|Explore the city|Explorar a cidade|Explorar la ciudad
after_missions|Play missions|Jogar missões|Jugar misiones
after_next|What now?|E agora?|¿Y ahora?
enc|Challenge of the day|Desafio do dia|Desafío del día
enc0|Level {0}: win with three stars|Fase {0}: vença com três estrelas|Nivel {0}: gana con tres estrellas
enc1|Level {0}: reach a x{1} combo and win|Fase {0}: faça um combo x{1} e vença|Nivel {0}: haz un combo x{1} y gana
enc2|Level {0}: win without honking|Fase {0}: vença sem nenhuma buzina|Nivel {0}: gana sin ninguna bocina
enc_done|Done for today. Another one comes tomorrow.|Feito por hoje. Amanhã tem outro.|Listo por hoy. Mañana hay otro.
enc_won|Challenge of the day: +{0}|Desafio do dia: +{0}|Desafío del día: +{0}
m_free|Free practice: repeat it as often as you like|Treino livre: repita quanto quiser|Práctica libre: repítela cuanto quieras
plaque1000|1,000 levels complete|1.000 fases concluídas|1.000 niveles completados
total_people|{0} people rescued|{0} pessoas resgatadas|{0} personas rescatadas
total_cars|{0} vehicles got out|{0} veículos saíram|{0} vehículos salieron
total_stars|{0} of {1} stars|{0} de {1} estrelas|{0} de {1} estrellas
badge|Badge: {0}|Insígnia: {0}|Insignia: {0}
bd100|Reunion|Reencontro|Reencuentro
bd250|Assembly line|Linha de montagem|Línea de montaje
bd400|Rescue base|Base de resgate|Base de rescate
bd500|Half the road|Meia campanha|Media campaña
bd600|Discovery|Descoberta|Descubrimiento
bd800|Safe ring|Anel de proteção|Anillo de protección
bd1000|City Rebuilder|Reconstrutor da Cidade|Reconstructor de la Ciudad
call100|Help them come home|Ajude-os a voltar para casa|Ayúdalos a volver a casa
call100_1|Inês has been waiting since level 81. Mila, Bento and Téo are in this line, marked with a heart, a star and a diamond. Get everyone out.|A Inês espera desde a fase 81. Mila, Bento e Téo estão nesta fila, marcados com coração, estrela e losango. Tire todo mundo daí.|Inés espera desde el nivel 81. Mila, Bento y Teo están en esta fila, marcados con corazón, estrella y rombo. Saca a todos.
", @"
rg1|First settlement|Primeiro assentamento|Primer asentamiento
rg2|Residential quarter|Bairro residencial|Barrio residencial
rg3|Industrial district|Distrito industrial|Distrito industrial
rg4|Military base|Base militar|Base militar
rg5|Research center|Centro de pesquisa|Centro de investigación
rg6|Fortified city|Cidade fortificada|Ciudad fortificada
rg7|Heart of the city|Coração da cidade|Corazón de la ciudad
rt1|Where it all began|Onde tudo começou|Donde todo empezó
rt2|Living in a home again|Voltar a morar em casa|Volver a vivir en casa
rt3|Machines running again|Máquinas funcionando de novo|Máquinas en marcha otra vez
rt4|Escorts and safe routes|Escoltas e rotas seguras|Escoltas y rutas seguras
rt5|Understanding the horde|Entender a horda|Entender a la horda
rt6|Connecting and protecting|Ligar e proteger os bairros|Conectar y proteger
rt7|Culture, memory and future|Cultura, memória e futuro|Cultura, memoria y futuro
mk0|Home Street|Rua de Casa|Calle del Hogar
mb0|The residential gate is open and the first neighbors are moving in.|O portão do bairro abriu e os primeiros vizinhos estão chegando.|Se abrió el portón del barrio y llegan los primeros vecinos.
mc0|I'm Inês. I lost sight of my daughter Mila, my father Bento and my nephew Téo in the evacuation.~I'll sweep this street every day. When they come, it has to look like home.|Eu sou a Inês. Na evacuação, me perdi da minha filha Mila, do meu pai Bento e do meu sobrinho Téo.~Vou varrer esta rua todo dia. Quando eles chegarem, ela tem que parecer uma casa.|Soy Inés. En la evacuación perdí de vista a mi hija Mila, a mi padre Bento y a mi sobrino Teo.~Voy a barrer esta calle todos los días. Cuando lleguen, tiene que parecer un hogar.
mk1|First House|Primeira Casa|Primera Casa
mb1|The first restored house. You choose its front, for free.|A primeira casa recuperada. Você escolhe a fachada, de graça.|La primera casa recuperada. Tú eliges la fachada, gratis.
mc1|Three beds and a table. I left the porch light on.~On the radio they said a bus was seen near the last rescue zone. I want to believe it is them.|Três camas e uma mesa. Deixei a luz da varanda acesa.~No rádio, falaram de um ônibus perto da última zona de resgate. Quero acreditar que são eles.|Tres camas y una mesa. Dejé encendida la luz del porche.~En la radio hablaron de un autobús cerca de la última zona de rescate. Quiero creer que son ellos.
mk2|Reunion Square|Praça do Reencontro|Plaza del Reencuentro
mb2|The square where Inês found her family, with a permanent memorial you can decorate.|A praça onde a Inês reencontrou a família, com um memorial permanente que você decora.|La plaza donde Inés reencontró a su familia, con un memorial permanente que tú decoras.
mc2|Mila! Dad! Téo!~We counted a hundred roads, mom. Somebody opened every one of them.~This square is for everyone who is still waiting for someone.|Mila! Pai! Téo!~A gente contou cem caminhos, mãe. Alguém abriu cada um deles.~Esta praça é de todo mundo que ainda espera por alguém.|¡Mila! ¡Papá! ¡Teo!~Contamos cien caminos, mamá. Alguien abrió cada uno.~Esta plaza es de todos los que todavía esperan a alguien.
mk3|Community Garden|Jardim Comunitário|Jardín Comunitario
mb3|A garden with three looks. The pantry now holds {0} more food.|Um jardim com três aparências. A despensa agora guarda mais {0} alimentos.|Un jardín con tres apariencias. La despensa ahora guarda {0} alimentos más.
mc3|Bento asked for a corner of soil. I gave him a whole block.~We store what is left over. Nobody here counts crumbs anymore.|O Bento pediu um canto de terra. Dei um quarteirão inteiro.~O que sobra, a gente guarda. Aqui ninguém mais conta migalha.|Bento pidió un rincón de tierra. Le di una manzana entera.~Lo que sobra, lo guardamos. Aquí ya nadie cuenta migajas.
mk4|Community Center|Centro Comunitário|Centro Comunitario
mb4|Home of the mural: every rescued person who told a story is on it.|A casa do mural: cada pessoa resgatada que contou uma história está nele.|La casa del mural: cada persona rescatada que contó una historia está en él.
mc4|Mila started drawing the people who arrive.~The wall filled up in a week, so we built a bigger wall.|A Mila começou a desenhar quem chega.~A parede encheu em uma semana, então fizemos uma parede maior.|Mila empezó a dibujar a quienes llegan.~La pared se llenó en una semana, así que hicimos una más grande.
mk5|Bus Station|Estação de Ônibus|Estación de Autobuses
mb5|Buses stop here again. Opens the family escort mission.|Os ônibus voltaram a parar aqui. Abre a missão de escolta de famílias.|Los autobuses vuelven a parar aquí. Abre la misión de escolta de familias.
mc5|There are families waiting at four stops, and only one clear road.~Come with us. They follow whoever keeps calm.|Tem famílias esperando em quatro pontos, e só uma rua livre.~Venha com a gente. Elas seguem quem mantém a calma.|Hay familias esperando en cuatro paradas y una sola calle libre.~Ven con nosotros. Siguen a quien mantiene la calma.
mk6|Neighborhood Party|Festa do Bairro|Fiesta del Barrio
mb6|The quarter is complete, with its own flag and a before-and-after photo.|O bairro está completo, com bandeira própria e a foto do antes e depois.|El barrio está completo, con bandera propia y la foto del antes y después.
mc6|Everybody in the photo! Téo, stop making faces.~Look over there, past the trees. Is that smoke from the old factories?|Todo mundo na foto! Téo, para de fazer careta.~Olhem lá, depois das árvores. Aquilo é fumaça das fábricas antigas?|¡Todos en la foto! Teo, deja de hacer muecas.~Miren allá, tras los árboles. ¿Eso es humo de las viejas fábricas?
mk7|Scrapyard|Pátio de Sucata|Patio de Chatarra
mb7|Four vehicles to restore. New levels and Garage expeditions bring the parts.|Quatro veículos para restaurar. Fases novas e expedições à Oficina trazem as peças.|Cuatro vehículos para restaurar. Los niveles nuevos y las expediciones al Taller traen las piezas.
mc7|Everyone sees scrap. I see four good vehicles taking a nap.~Jade and Cadu are learning with me. You pick which one we wake up first.|Todo mundo vê sucata. Eu vejo quatro veículos bons tirando um cochilo.~A Jade e o Cadu estão aprendendo comigo. Você escolhe qual a gente acorda primeiro.|Todos ven chatarra. Yo veo cuatro buenos vehículos durmiendo la siesta.~Jade y Cadu aprenden conmigo. Tú eliges cuál despertamos primero.
mk8|Paint Shop|Oficina de Pintura|Taller de Pintura
mb8|Patterns for the restored vehicles. The puzzle cars keep their colors.|Padrões para os veículos restaurados. Os carros das fases continuam com as cores de sempre.|Diseños para los vehículos restaurados. Los autos de los niveles conservan sus colores.
mc8|I tested three patterns on Cadu's helmet.~He only noticed at lunch.|Testei três padrões no capacete do Cadu.~Ele só percebeu no almoço.|Probé tres diseños en el casco de Cadu.~Se dio cuenta recién en el almuerzo.
mk9|Parts Recycling|Reciclagem de Peças|Reciclaje de Piezas
mb9|Each Garage expedition now moves the restoration {0} steps instead of {1}.|Cada expedição à Oficina agora vale {0} passos na restauração, em vez de {1}.|Cada expedición al Taller ahora vale {0} pasos en la restauración, en vez de {1}.
mc9|Nothing leaves here as trash. The belt separates, we put it back together.~That noise? It is music. Nando says so.|Nada sai daqui como lixo. A esteira separa, a gente junta de novo.~Esse barulho? É música. O Nando que disse.|Nada sale de aquí como basura. La cinta separa y nosotros volvemos a unir.~¿Ese ruido? Es música. Lo dice Nando.
mk10|Workshop Truck|Caminhão-oficina|Camión Taller
mb10|Opens “The last convoy”. Win it to bring the workshop truck home.|Abre “O último comboio”. Vença para trazer o caminhão-oficina.|Abre “El último convoy”. Gana para traer el camión taller.
mc10|The workshop truck got stuck behind a whole line of buses.~If the big ones come out in the right order, it follows.|O caminhão-oficina ficou preso atrás de uma fila de ônibus.~Se os grandes saírem na ordem certa, ele vem junto.|El camión taller quedó atrapado detrás de una fila de autobuses.~Si los grandes salen en el orden correcto, él los sigue.
mk11|Power Plant|Central Elétrica|Central Eléctrica
mb11|Choose the lighting of the residential quarter and the district.|Escolha a iluminação do bairro residencial e do distrito.|Elige la iluminación del barrio residencial y del distrito.
mc11|Three, two, one... done. Look at the homes lighting up.~Inês called on the radio. She was crying, but it was the good kind.|Três, dois, um... pronto. Olhe as casas acendendo.~A Inês chamou no rádio. Estava chorando, mas era do tipo bom.|Tres, dos, uno... listo. Mira cómo se encienden las casas.~Inés llamó por radio. Lloraba, pero de las buenas.
mk12|Exhibition Garage|Garagem de Exposição|Garaje de Exposición
mb12|The vehicles you restored, each with its story.|Os veículos que você restaurou, cada um com sua história.|Los vehículos que restauraste, cada uno con su historia.
mc12|We waxed everything twice.~Look, but don't honk. Please.|Enceramos tudo duas vezes.~Pode olhar, só não buzine. Por favor.|Enceramos todo dos veces.~Se mira, pero sin bocina. Por favor.
mk13|Assembly Line|Linha de Montagem|Línea de Montaje
mb13|The line is running, and its first vehicle stays on display at the district entrance.|A linha está funcionando, e o primeiro veículo dela fica exposto na entrada do distrito.|La línea está en marcha, y su primer vehículo queda expuesto en la entrada del distrito.
mc13|The first vehicle built after the horde. Not repaired. Built.~Jade wrote the city's name on the door. And look: someone is signaling from the old base.|O primeiro veículo feito depois da horda. Não consertado. Feito.~A Jade escreveu o nome da cidade na porta. E veja: alguém está fazendo sinal da antiga base.|El primer vehículo hecho después de la horda. No reparado. Hecho.~Jade escribió el nombre de la ciudad en la puerta. Y mira: alguien hace señales desde la vieja base.
mk14|Command Post|Posto de Comando|Puesto de Mando
mb14|Two escort routes, each with its own board and its own reward. Do one now and the other later.|Duas rotas de escolta, cada uma com seu tabuleiro e seu prêmio. Faça uma agora e a outra depois.|Dos rutas de escolta, cada una con su tablero y su premio. Haz una ahora y la otra después.
mc14|We have a map, two radios and people who know how to wait.~The hill is fast and noisy. The river is long and quiet. You choose.|Temos um mapa, dois rádios e gente que sabe esperar.~O morro é rápido e barulhento. O rio é longo e calmo. Você escolhe.|Tenemos un mapa, dos radios y gente que sabe esperar.~El cerro es rápido y ruidoso. El río es largo y tranquilo. Tú eliges.
mk15|Escort Garage|Garagem de Escolta|Garaje de Escolta
mb15|Choose the rescue paint of the escort vehicles.|Escolha a pintura de resgate dos veículos de escolta.|Elige la pintura de rescate de los vehículos de escolta.
mc15|I'm Íris. I talk on the radio so that Marcos doesn't have to.~People must recognize us from far away. Pick a color that says: you can come.|Eu sou a Íris. Falo no rádio para o Marcos não precisar falar.~As pessoas têm que reconhecer a gente de longe. Escolha uma cor que diga: pode vir.|Soy Iris. Hablo por radio para que Marcos no tenga que hacerlo.~La gente debe reconocernos de lejos. Elige un color que diga: pueden venir.
mk16|Exit Corridor|Corredor de Saída|Corredor de Salida
mb16|Opens the “Exit corridor” mission: a closed gate and marked priority vehicles.|Abre a missão “Corredor de saída”: um portão fechado e veículos prioritários marcados.|Abre la misión “Corredor de salida”: un portón cerrado y vehículos prioritarios marcados.
mc16|The gate only opens after the others clear the way.~The marked ones carry the medical team. They are the reason we go.|O portão só abre depois que os outros liberam o caminho.~Os marcados levam a equipe médica. É por eles que a gente vai.|El portón solo se abre cuando los demás despejan el camino.~Los marcados llevan al equipo médico. Por ellos vamos.
mk17|Training Yard|Pátio de Treinamento|Patio de Entrenamiento
mb17|Short, free practice on keys, spots and alarms. Repeat as often as you like.|Treinos curtos e gratuitos sobre chaves, vagas e alarmes. Repita quanto quiser.|Prácticas cortas y gratuitas sobre llaves, lugares y alarmas. Repite cuanto quieras.
mc17|Nobody is born knowing which car goes first.~Here you can miss. Out there we help each other.|Ninguém nasce sabendo qual carro sai primeiro.~Aqui pode errar. Lá fora a gente se ajuda.|Nadie nace sabiendo qué auto sale primero.~Aquí se puede fallar. Afuera nos ayudamos.
mk18|Helipad|Heliponto|Helipuerto
mb18|The evacuation helicopter lands at the base.|O helicóptero de evacuação pousa na base.|El helicóptero de evacuación aterriza en la base.
mc18|Hold on to your hats!~It brought nine people from a rooftop. They waved a bedsheet for three days, and someone finally looked up.|Segurem os chapéus!~Ele trouxe nove pessoas de um telhado. Elas balançaram um lençol por três dias, até alguém olhar para cima.|¡Sujeten los sombreros!~Trajo a nueve personas de una azotea. Agitaron una sábana tres días, hasta que alguien miró hacia arriba.
mk19|Forward Outpost|Posto Avançado|Puesto Avanzado
mb19|A new expedition destination, available at the Watchtower.|Um novo destino de expedição, na Torre de vigia.|Un nuevo destino de expedición, en la Torre de vigía.
mc19|From here we can see two days of road.~Send the team when you can. Nobody gets lost with someone watching.|Daqui a gente enxerga dois dias de estrada.~Mande a equipe quando puder. Ninguém se perde com alguém olhando.|Desde aquí vemos dos días de camino.~Envía al equipo cuando puedas. Nadie se pierde si alguien mira.
mk20|Rescue Parade|Desfile do Resgate|Desfile del Rescate
mb20|The team parade and the base badge. Opens “The last passage”.|O desfile da equipe e a insígnia da base. Abre “A última passagem”.|El desfile del equipo y la insignia de la base. Abre “El último paso”.
mc20|I never liked parades. This one I like.~Four hundred roads open. There is one passage left, and a laboratory on the other side.|Nunca gostei de desfile. Deste eu gosto.~Quatrocentos caminhos abertos. Falta uma passagem, e do outro lado tem um laboratório.|Nunca me gustaron los desfiles. Este sí.~Cuatrocientos caminos abiertos. Falta un paso, y del otro lado hay un laboratorio.
", @"
mk21|Laboratory|Laboratório|Laboratorio
mb21|Three studies, each with three short puzzles that teach one rule.|Três pesquisas, cada uma com três desafios curtos que ensinam uma regra.|Tres investigaciones, cada una con tres retos cortos que enseñan una regla.
mc21|The horde doesn't see us. It hears us. I want to know how much.~Helena keeps the diary. I break things and she writes down why.|A horda não vê a gente. Ela ouve. Quero saber quanto.~A Helena cuida do diário. Eu quebro as coisas e ela anota por quê.|La horda no nos ve. Nos oye. Quiero saber cuánto.~Helena lleva el diario. Yo rompo cosas y ella anota por qué.
mk22|Noise Sensors|Sensores de Ruído|Sensores de Ruido
mb22|Touch to hear a honk, an engine and an alarm, and see how far the horde walks.|Toque para ouvir uma buzina, um motor e um alarme, e veja quanto a horda anda.|Toca para oír una bocina, un motor y una alarma, y mira cuánto avanza la horda.
mc22|Each light is one step of the horde.~A honk is one step. An engine waiting alone, one more. An alarm is a party invitation.|Cada luz é um passo da horda.~Uma buzina é um passo. Um motor esperando sozinho, mais um. Um alarme é convite para festa.|Cada luz es un paso de la horda.~Una bocina es un paso. Un motor esperando solo, otro más. Una alarma es una invitación a la fiesta.
mk23|Greenhouse|Estufa|Invernadero
mb23|A new look for the settlement Garden, and the supply store holds {0} more delivery.|Uma aparência nova para a Horta do assentamento, e a reserva guarda mais {0} entrega.|Una apariencia nueva para la Huerta del asentamiento, y la reserva guarda {0} entrega más.
mc23|Medicine starts as a seed.~João taught me to talk to the plants. Don't tell Sofia it works.|Remédio começa como semente.~O João me ensinou a conversar com as plantas. Não conte para a Sofia que funciona.|La medicina empieza como semilla.~João me enseñó a hablarles a las plantas. No le digas a Sofía que funciona.
mk24|Weather Station|Estação Meteorológica|Estación Meteorológica
mb24|Opens a practice about thunder: the noise it covers is free.|Abre um treino sobre trovões: o barulho que eles cobrem sai de graça.|Abre una práctica sobre truenos: el ruido que cubren sale gratis.
mc24|Thunder is a gift. For one instant nobody hears us.~Learn to wait for it, and the noisiest car leaves in silence.|Trovão é um presente. Por um instante, ninguém nos ouve.~Aprenda a esperar por ele, e o carro mais barulhento sai em silêncio.|El trueno es un regalo. Por un instante nadie nos oye.~Aprende a esperarlo, y el auto más ruidoso sale en silencio.
mk25|Silent Dome|Cúpula do Silêncio|Cúpula del Silencio
mb25|Opens “Total silence”. Winning it gives the half-campaign prize.|Abre “Silêncio total”. Vencer rende o prêmio de meia campanha.|Abre “Silencio total”. Ganarla da el premio de media campaña.
mc25|Halfway. Five hundred roads and we are still whispering.~Inside the dome you can hear your own heart. Let's see if we can leave without anyone else hearing it.|Metade do caminho. Quinhentas estradas, e a gente ainda cochicha.~Dentro da cúpula dá para ouvir o próprio coração. Vamos ver se saímos sem mais ninguém ouvir.|La mitad del camino. Quinientas rutas y seguimos susurrando.~Dentro de la cúpula se oye el propio corazón. Veamos si salimos sin que nadie más lo oiga.
mk26|Simulation Room|Sala de Simulação|Sala de Simulación
mb26|Three short practices, free and always open.|Três treinos curtos, gratuitos e sempre abertos.|Tres prácticas cortas, gratuitas y siempre abiertas.
mc26|The zombies here are cardboard. Mostly.~Try the ideas you would never try out there.|Os zumbis daqui são de papelão. Quase todos.~Teste as ideias que você nunca testaria lá fora.|Los zombis de aquí son de cartón. Casi todos.~Prueba las ideas que nunca probarías afuera.
mk27|Prototype Workshop|Oficina de Protótipos|Taller de Prototipos
mb27|Choose the look of the settlement equipment: tower, generator and antenna.|Escolha a aparência dos equipamentos do assentamento: torre, gerador e antena.|Elige la apariencia de los equipos del asentamiento: torre, generador y antena.
mc27|It doesn't explode anymore. That was version two.~Choose the finish. The old settlement deserves something new too.|Não explode mais. Isso era a versão dois.~Escolha o acabamento. O assentamento antigo também merece novidade.|Ya no explota. Eso era la versión dos.~Elige el acabado. El viejo asentamiento también merece algo nuevo.
mk28|Discovery Archive|Arquivo das Descobertas|Archivo de Descubrimientos
mb28|The stories and scenes of the whole team, kept in one place.|As histórias e cenas de toda a equipe, guardadas em um lugar só.|Las historias y escenas de todo el equipo, guardadas en un solo lugar.
mc28|We recovered the files from before the horde.~The first page says: “If anyone reads this, we made it.” We did.|Recuperamos os arquivos de antes da horda.~A primeira página diz: “Se alguém está lendo isto, nós conseguimos.” Conseguimos.|Recuperamos los archivos de antes de la horda.~La primera página dice: “Si alguien lee esto, lo logramos.” Lo logramos.
mk29|Observatory|Observatório|Observatorio
mb29|The top of the research center. From here you can see the city's outer line.|O ponto alto do centro de pesquisa. Daqui dá para ver o contorno da cidade.|Lo más alto del centro de investigación. Desde aquí se ve el contorno de la ciudad.
mc29|We looked for an answer in the horde. It was in the people: keep quiet, share the seat, wait your turn.~Helena closed the diary. I opened the dome.~There is a whole city out there, without a wall. Yet.|Procuramos a resposta na horda. Estava nas pessoas: fazer silêncio, dividir o banco, esperar a vez.~A Helena fechou o diário. Eu abri a cúpula.~Tem uma cidade inteira lá fora, sem muralha. Ainda.|Buscamos la respuesta en la horda. Estaba en la gente: hacer silencio, compartir el asiento, esperar el turno.~Helena cerró el diario. Yo abrí la cúpula.~Hay una ciudad entera allá afuera, sin muralla. Todavía.
mk30|Central Avenue|Avenida Central|Avenida Central
mb30|The first stretch of the wall and the avenue that links every district.|O primeiro trecho da muralha e a avenida que liga todas as regiões.|El primer tramo de la muralla y la avenida que une todas las regiones.
mc30|I'm Dalva, twenty years driving line 12. It stopped in the middle of the road the day it all began.~I left the key in the bus. I knew I would be back.|Sou a Dalva, vinte anos dirigindo a linha 12. Ela parou no meio da rua no dia em que tudo começou.~Deixei a chave no ônibus. Sabia que ia voltar.|Soy Dalva, veinte años manejando la línea 12. Se detuvo en plena calle el día que empezó todo.~Dejé la llave en el autobús. Sabía que volvería.
mk31|City Gates|Portões da Cidade|Portones de la Ciudad
mb31|Choose the style of the gates, including the one at the first settlement.|Escolha o estilo dos portões, inclusive o do primeiro assentamento.|Elige el estilo de los portones, incluso el del primer asentamiento.
mc31|A gate is not for closing. It is for choosing who we open to.~And we open to everyone. Except them.|Portão não é para fechar. É para escolher para quem a gente abre.~E a gente abre para todo mundo. Menos para eles.|Un portón no es para cerrar. Es para elegir a quién le abrimos.~Y les abrimos a todos. Menos a ellos.
mk32|Bridge|Ponte|Puente
mb32|Buses now run between the districts. Look at the map.|Os ônibus agora circulam entre as regiões. Veja no mapa.|Los autobuses ahora circulan entre las regiones. Míralo en el mapa.
mc32|First trip across the bridge. I went slowly, to enjoy it.~A boy asked where the line ended. I said: now it doesn't.|Primeira viagem pela ponte. Fui devagar, para aproveitar.~Um menino perguntou onde a linha terminava. Eu disse: agora não termina.|Primer viaje por el puente. Fui despacio, para disfrutarlo.~Un niño preguntó dónde terminaba la línea. Le dije: ahora no termina.
mk33|Transport Hub|Central de Transporte|Central de Transporte
mb33|Three lines to restore. The Barricade now prepares an item every {0} levels.|Três linhas para restaurar. A Barricada agora prepara um item a cada {0} fases.|Tres líneas para restaurar. La Barricada ahora prepara un objeto cada {0} niveles.
mc33|Three lines are asleep. Choose one and we wake it up.~A city is this: being able to visit someone and come back.|Três linhas estão dormindo. Escolha uma e a gente acorda.~Cidade é isto: poder visitar alguém e voltar.|Tres líneas duermen. Elige una y la despertamos.~Una ciudad es esto: poder visitar a alguien y volver.
mk34|City Lights|Luzes da Cidade|Luces de la Ciudad
mb34|Opens “Night evacuation”. Winning it lights up the whole map.|Abre “Evacuação noturna”. Vencer acende o mapa inteiro.|Abre “Evacuación nocturna”. Ganarla enciende todo el mapa.
mc34|One block is still in the dark, with people inside.~Every line color also gets a symbol tonight. Nobody is left behind for not seeing well.|Um quarteirão ainda está no escuro, com gente dentro.~Hoje cada cor da fila também ganha um símbolo. Ninguém fica para trás por não enxergar bem.|Una manzana sigue a oscuras, con gente adentro.~Esta noche cada color de la fila también lleva un símbolo. Nadie se queda atrás por no ver bien.
mk35|Trophy Square|Praça dos Troféus|Plaza de Trofeos
mb35|Your campaign achievements on display, even without internet.|Suas conquistas da campanha em exposição, mesmo sem internet.|Tus logros de la campaña en exposición, incluso sin internet.
mc35|I told them to leave room. You have a habit of winning.~The empty ones are not missing. They are waiting.|Eu disse para deixarem espaço. Você tem mania de vencer.~Os vazios não estão faltando. Estão esperando.|Les dije que dejaran espacio. Tienes la costumbre de ganar.~Los vacíos no faltan. Esperan.
mk36|Power Grid|Rede Elétrica|Red Eléctrica
mb36|All districts connected. Choose day, night or your clock.|Todos os bairros ligados. Escolha dia, noite ou o seu relógio.|Todos los barrios conectados. Elige día, noche o tu reloj.
mc36|One switch for the whole city. Sofia designed it and I hammered it.~It is strange, right? Night used to scare us.|Uma chave só para a cidade inteira. A Sofia desenhou e eu martelei.~Estranho, né? A noite dava medo.|Un solo interruptor para toda la ciudad. Sofía lo diseñó y yo lo martillé.~Extraño, ¿no? La noche daba miedo.
mk37|Joint Rescue Post|Posto de Resgate Integrado|Puesto de Rescate Integrado
mb37|Opens a joint rescue mission. With a connection, you can also play it with a friend.|Abre uma missão de resgate integrado. Com conexão, também dá para jogar com um amigo.|Abre una misión de rescate conjunto. Con conexión, también puedes jugarla con un amigo.
mc37|Doctors, mechanics, drivers and scouts on the same radio.~The first time nobody talked at once, I almost cried.|Médicos, mecânicos, motoristas e batedores no mesmo rádio.~Na primeira vez em que ninguém falou junto, eu quase chorei.|Médicos, mecánicos, conductores y exploradores en la misma radio.~La primera vez que nadie habló a la vez, casi lloré.
mk38|Safe Ring|Anel de Proteção|Anillo de Protección
mb38|The wall is complete and the city glows from end to end.|A muralha está completa e a cidade brilha de ponta a ponta.|La muralla está completa y la ciudad brilla de punta a punta.
mc38|I drove the whole ring. Forty minutes with the window open.~Now we are safe. And being safe, what do we do?~There is an old quarter in the middle, with a library. Let's start there.|Dei a volta no anel inteiro. Quarenta minutos com a janela aberta.~Agora estamos seguros. E, seguros, o que a gente faz?~Tem um bairro antigo no meio, com uma biblioteca. Vamos começar por lá.|Recorrí todo el anillo. Cuarenta minutos con la ventana abierta.~Ahora estamos a salvo. Y a salvo, ¿qué hacemos?~Hay un barrio antiguo en el medio, con una biblioteca. Empecemos por ahí.
", @"
mk39|Historic Center|Centro Histórico|Centro Histórico
mb39|Three community projects. Choose which one the city does first.|Três projetos comunitários. Escolha qual a cidade faz primeiro.|Tres proyectos comunitarios. Elige cuál hace primero la ciudad.
mc39|I'm Otto. I kept the keys of the old center in a cookie tin.~A theater, a market, a school. What does a city need first? I ask you.|Eu sou o Otto. Guardei as chaves do centro antigo numa lata de biscoito.~Um teatro, um mercado, uma escola. Do que uma cidade precisa primeiro? Pergunto a você.|Soy Otto. Guardé las llaves del viejo centro en una lata de galletas.~Un teatro, un mercado, una escuela. ¿Qué necesita primero una ciudad? Te pregunto.
mk40|Library|Biblioteca|Biblioteca
mb40|The album with every story so far. Answered radio calls now bring {0} food.|O álbum com todas as histórias até aqui. Cada pedido do rádio atendido agora rende {0} alimentos.|El álbum con todas las historias hasta aquí. Cada pedido de radio atendido ahora da {0} alimentos.
mc40|We have a new shelf: “What happened to us”.~It is the only one where nobody asks for silence.|Temos uma estante nova: “O que aconteceu com a gente”.~É a única onde ninguém pede silêncio.|Tenemos un estante nuevo: “Lo que nos pasó”.~Es el único donde nadie pide silencio.
mk41|Max Park|Parque do Max|Parque de Max
mb41|Grass, trees and room to run. Max likes to spend the afternoon here.|Grama, árvores e espaço para correr. O Max gosta de passar a tarde aqui.|Césped, árboles y espacio para correr. A Max le gusta pasar la tarde aquí.
mc41|Woof!~(He dug a hole, buried a bone and sat on top, very proud.)|Au!~(Ele cavou um buraco, enterrou um osso e sentou em cima, todo orgulhoso.)|¡Guau!~(Cavó un hoyo, enterró un hueso y se sentó encima, muy orgulloso.)
mk42|Railway Station|Estação Ferroviária|Estación de Tren
mb42|The tracks are clear. The platform waits for the first train.|Os trilhos estão livres. A plataforma espera o primeiro trem.|Las vías están libres. El andén espera el primer tren.
mc42|Line 12 now ends at a train station. Chic, isn't it?~Someone down the line answered our whistle.|A linha 12 agora termina numa estação de trem. Chique, né?~Alguém lá na outra ponta respondeu ao nosso apito.|La línea 12 ahora termina en una estación de tren. Elegante, ¿no?~Alguien al otro lado de la vía respondió a nuestro silbato.
mk43|Survivors' Train|Trem dos Sobreviventes|Tren de los Sobrevivientes
mb43|Opens “The survivors' train”. Win it and the train pulls into the station.|Abre “O trem dos sobreviventes”. Vença, e o trem entra na estação.|Abre “El tren de los sobrevivientes”. Gana y el tren entra en la estación.
mc43|Six cars full of people from other cities. Other cities!~We thought we were the last ones. We were only the first.|Seis vagões cheios de gente de outras cidades. Outras cidades!~A gente achava que era o último grupo. Era só o primeiro.|Seis vagones llenos de gente de otras ciudades. ¡Otras ciudades!~Creíamos ser los últimos. Solo éramos los primeros.
mk44|Vehicle Museum|Museu dos Veículos|Museo de Vehículos
mb44|The restored vehicles and what you collected along the campaign.|Os veículos restaurados e o que você juntou durante a campanha.|Los vehículos restaurados y lo que reuniste durante la campaña.
mc44|This one here carried the first twenty-five people.~I didn't fix the dent. The dent is the history.|Este aqui levou as primeiras vinte e cinco pessoas.~O amassado eu não consertei. O amassado é a história.|Este llevó a las primeras veinticinco personas.~La abolladura no la arreglé. La abolladura es la historia.
mk45|City Hall|Sede da Cidade|Sede de la Ciudad
mb45|Choose the city's coat of arms.|Escolha o brasão da cidade.|Elige el escudo de la ciudad.
mc45|We voted. First election after the horde, with a cardboard box for a ballot.~The coat of arms was a tie. You break it.|Fizemos uma votação. A primeira depois da horda, com urna de papelão.~O brasão deu empate. Você desempata.|Hicimos una votación. La primera después de la horda, con urna de cartón.~El escudo quedó empatado. Tú desempatas.
mk46|Great Square|Grande Praça|Gran Plaza
mb46|The square is being prepared, and the last call for help has arrived.|A praça está sendo preparada, e o último pedido de socorro chegou.|La plaza se está preparando, y llegó el último pedido de auxilio.
mc46|Íris here. I caught a weak signal. It is the last one on the whole map.~After it, silence. The good silence.|Aqui é a Íris. Peguei um sinal fraco. É o último do mapa inteiro.~Depois dele, silêncio. O silêncio bom.|Aquí Iris. Capté una señal débil. Es la última de todo el mapa.~Después de ella, silencio. El silencio bueno.
mk47|Countdown|Contagem Regressiva|Cuenta Regresiva
mb47|Ten levels to go. Each win adds a detail to the great square.|Faltam dez fases. Cada vitória coloca um detalhe na grande praça.|Faltan diez niveles. Cada victoria agrega un detalle a la gran plaza.
mc47|Ten. I put a lantern at the entrance for each one left.~Take your time. We learned to wait.|Dez. Coloquei uma lanterna na entrada para cada uma que falta.~Vá no seu tempo. A gente aprendeu a esperar.|Diez. Puse un farol en la entrada por cada uno que falta.~Ve a tu ritmo. Aprendimos a esperar.
mk48|Monument|Monumento|Monumento
mb48|The city is rebuilt. Here are your title, your real numbers and the ending.|A cidade está reconstruída. Aqui ficam seu título, seus números reais e o encerramento.|La ciudad está reconstruida. Aquí están tu título, tus números reales y el final.
mc48|The last convoy entered through the first Barricade, the one made of sandbags.~There was no horde behind it. Only people arriving.~It started with five cars and a noisy parking lot. Look at it now.~Thank you, City Rebuilder.|O último comboio entrou pela primeira Barricada, aquela de sacos de areia.~Não tinha horda atrás. Só gente chegando.~Começou com um punhado de carros num estacionamento barulhento. Olhe agora.~Obrigada, Reconstrutor da Cidade.|El último convoy entró por la primera Barricada, la de sacos de arena.~No había horda detrás. Solo gente llegando.~Empezó con un puñado de autos en un estacionamiento ruidoso. Mira ahora.~Gracias, Reconstructor de la Ciudad.
", @"
pj0|Workshop truck|Caminhão de serviço|Camión de servicio
pj1|School bus|Ônibus escolar|Autobús escolar
pj2|Forklift|Empilhadeira|Montacargas
pj3|Patrol car|Viatura|Patrulla
pj4|Sun line|Linha do Sol|Línea del Sol
pj5|River line|Linha do Rio|Línea del Río
pj6|Ring line|Linha do Anel|Línea del Anillo
pj7|Theater|Teatro|Teatro
pj8|Market|Mercado|Mercado
pj9|School|Escola|Escuela
pd0|Carries tools to whoever breaks down on the road.|Leva ferramentas para quem quebra na estrada.|Lleva herramientas a quien se queda en la ruta.
pd1|It took children to class. It will again.|Levava crianças para a aula. Vai levar de novo.|Llevaba niños a clase. Volverá a hacerlo.
pd2|Small, stubborn and stronger than it looks.|Pequena, teimosa e mais forte do que parece.|Pequeño, terco y más fuerte de lo que parece.
pd3|The siren stays off. The seat belts work.|A sirene fica desligada. Os cintos funcionam.|La sirena queda apagada. Los cinturones funcionan.
pd4|Links the first settlement to the homes.|Liga o primeiro assentamento às casas.|Une el primer asentamiento con las casas.
pd5|Links the factories to the base and the laboratory.|Liga as fábricas à base e ao laboratório.|Une las fábricas con la base y el laboratorio.
pd6|Goes all around the wall, past every gate.|Dá a volta na muralha, passando por todos os portões.|Da la vuelta a la muralla, pasando por todos los portones.
pd7|The first play is a comedy. It was unanimous.|A primeira peça é uma comédia. Foi unânime.|La primera obra es una comedia. Fue unánime.
pd8|People trade tomatoes, recipes and news.|As pessoas trocam tomates, receitas e notícias.|La gente intercambia tomates, recetas y noticias.
pd9|The first lesson was how to cross the street without fear.|A primeira aula foi como atravessar a rua sem medo.|La primera clase fue cómo cruzar la calle sin miedo.
pk0|House front|Fachada da casa|Fachada de la casa
pk0_1|Warm yellow|Amarelo acolhedor|Amarillo cálido
pk0_2|Sea blue|Azul mar|Azul mar
pk0_3|Brick|Tijolinho|Ladrillo
pk1|Memorial|Memorial|Memorial
pk1_1|Tree of names|Árvore dos nomes|Árbol de los nombres
pk1_2|Lantern arch|Arco de lanternas|Arco de faroles
pk1_3|Bell|Sino|Campana
pk2|Garden|Jardim|Jardín
pk2_1|Flowers|Flores|Flores
pk2_2|Vegetables|Verduras|Verduras
pk2_3|Orchard|Pomar|Huerto
pk3|Vehicle pattern|Padrão dos veículos|Diseño de los vehículos
pk3_1|Racing stripe|Faixa esportiva|Franja deportiva
pk3_2|Checkered|Xadrez|Cuadros
pk3_3|Flames|Chamas|Llamas
pk4|Lighting|Iluminação|Iluminación
pk4_1|Warm|Quente|Cálida
pk4_2|Clear|Clara|Clara
pk4_3|Festive|Festiva|Festiva
pk5|Rescue paint|Pintura de resgate|Pintura de rescate
pk5_1|Orange|Laranja|Naranja
pk5_2|White and red|Branco e vermelho|Blanco y rojo
pk5_3|Blue|Azul|Azul
pk6|Garden of the settlement|Horta do assentamento|Huerta del asentamiento
pk6_1|Classic|Clássica|Clásica
pk6_2|Glass domes|Cúpulas de vidro|Cúpulas de vidrio
pk6_3|Flower beds|Canteiros floridos|Canteros con flores
pk7|Settlement equipment|Equipamentos do assentamento|Equipos del asentamiento
pk7_1|Original|Original|Original
pk7_2|Copper|Cobre|Cobre
pk7_3|Blue light|Luz azul|Luz azul
pk8|Gate style|Estilo dos portões|Estilo de los portones
pk8_1|Wood|Madeira|Madera
pk8_2|Steel|Aço|Acero
pk8_3|Gold|Dourado|Dorado
pk9|Time of day|Hora do dia|Hora del día
pk9_1|My clock|Meu relógio|Mi reloj
pk9_2|Always day|Sempre dia|Siempre de día
pk9_3|Always night|Sempre noite|Siempre de noche
pk10|Coat of arms|Brasão|Escudo
pk10_1|The bus|O ônibus|El autobús
pk10_2|The open gate|O portão aberto|El portón abierto
pk10_3|The star|A estrela|La estrella
pk11|Commemorative look|Aparência comemorativa|Apariencia conmemorativa
pk11_1|Confetti|Confetes|Confeti
pk11_2|Golden|Dourada|Dorada
pk11_3|Simple|Simples|Simple
", @"
ms14|Family escort|Escolta de famílias|Escolta de familias
mi14|Four families are in the line, marked with symbols. Take everyone home.|Quatro famílias estão na fila, marcadas com símbolos. Leve todo mundo para casa.|Cuatro familias están en la fila, marcadas con símbolos. Lleva a todos a casa.
mo14|Get everyone out before the noise reaches {0}.|Tire todo mundo antes de o barulho chegar a {0}.|Saca a todos antes de que el ruido llegue a {0}.
mw14|Four families home!|Quatro famílias em casa!|¡Cuatro familias en casa!
ms15|The last convoy|O último comboio|El último convoy
mi15|Mostly big service vehicles, marked with a gear. The workshop truck comes behind them.|Quase só veículos grandes de serviço, marcados com uma engrenagem. O caminhão-oficina vem atrás deles.|Casi todos son vehículos grandes de servicio, marcados con un engranaje. El camión taller viene detrás.
mo15|Get the whole convoy out before the noise reaches {0}.|Tire o comboio inteiro antes de o barulho chegar a {0}.|Saca todo el convoy antes de que el ruido llegue a {0}.
mw15|The workshop truck is home!|O caminhão-oficina chegou!|¡Llegó el camión taller!
ms16|Hill route|Rota do morro|Ruta del cerro
mi16|Short and noisy: there is an alarm on the way. Reward: a watch post on the hill.|Curta e barulhenta: há um alarme no caminho. Prêmio: um posto de observação no morro.|Corta y ruidosa: hay una alarma en el camino. Premio: un puesto de observación en el cerro.
mo16|Get everyone out before the noise reaches {0}.|Tire todo mundo antes de o barulho chegar a {0}.|Saca a todos antes de que el ruido llegue a {0}.
mw16|The hill route is open!|A rota do morro está aberta!|¡La ruta del cerro está abierta!
ms17|River route|Rota do rio|Ruta del río
mi17|Long and quiet: no horde, but one spot takes time to open. Reward: a boat landing.|Longa e calma: sem horda, mas uma vaga demora a abrir. Prêmio: um cais com barco.|Larga y tranquila: sin horda, pero un lugar tarda en abrirse. Premio: un muelle con bote.
mo17|No horde. Just don't run out of spots.|Sem horda. Só não fique sem vagas.|Sin horda. Solo no te quedes sin lugares.
mw17|The river route is open!|A rota do rio está aberta!|¡La ruta del río está abierta!
ms18|Exit corridor|Corredor de saída|Corredor de salida
mi18|One side is closed by a gate. The marked vehicles behind it carry the medical team.|Um lado está fechado por um portão. Os veículos marcados atrás dele levam a equipe médica.|Un lado está cerrado por un portón. Los vehículos marcados detrás llevan al equipo médico.
mo18|Open the gate and get everyone out before the noise reaches {0}.|Abra o portão e tire todo mundo antes de o barulho chegar a {0}.|Abre el portón y saca a todos antes de que el ruido llegue a {0}.
mw18|The medical team got through!|A equipe médica passou!|¡Pasó el equipo médico!
ms19|Practice: keys|Treino: chaves|Práctica: llaves
mi19|A locked car only leaves after the one carrying its key. Look for matching colors.|Um carro trancado só sai depois do que leva a chave dele. Procure as cores iguais.|Un auto cerrado solo sale después del que lleva su llave. Busca los colores iguales.
mo19|Free the keys early. Noise limit: {0}.|Solte as chaves cedo. Limite de barulho: {0}.|Libera las llaves pronto. Límite de ruido: {0}.
mw19|Key first, lock later. Got it!|Primeiro a chave, depois o cadeado. Entendido!|Primero la llave, después el candado. ¡Entendido!
ms20|Practice: spots|Treino: vagas|Práctica: lugares
mi20|Only 3 spots. Before parking, check whether the front of the line can fill the car.|Só 3 vagas. Antes de estacionar, veja se a frente da fila enche o carro.|Solo 3 lugares. Antes de estacionar, mira si el frente de la fila llena el auto.
mo20|Keep one spot free. Noise limit: {0}.|Guarde uma vaga livre. Limite de barulho: {0}.|Guarda un lugar libre. Límite de ruido: {0}.
mw20|One free spot is worth two cars!|Uma vaga livre vale por dois carros!|¡Un lugar libre vale por dos autos!
ms21|Practice: alarms|Treino: alarmes|Práctica: alarmas
mi21|The number on the car says how many exits are left before the alarm goes off.|O número no carro mostra quantas saídas faltam para o alarme disparar.|El número en el auto muestra cuántas salidas faltan para que suene la alarma.
mo21|Get the alarm car out in time. Noise limit: {0}.|Tire o carro do alarme a tempo. Limite de barulho: {0}.|Saca a tiempo el auto con alarma. Límite de ruido: {0}.
mw21|No alarm, no party for the horde!|Sem alarme, sem festa para a horda!|¡Sin alarma, no hay fiesta para la horda!
ms22|The last passage|A última passagem|El último paso
mi22|A gate, a closed spot and keys: everything the base learned, on one road.|Um portão, uma vaga fechada e chaves: tudo o que a base aprendeu, numa estrada só.|Un portón, un lugar cerrado y llaves: todo lo que la base aprendió, en una sola ruta.
mo22|Get everyone across before the noise reaches {0}.|Passe todo mundo antes de o barulho chegar a {0}.|Haz pasar a todos antes de que el ruido llegue a {0}.
mw22|The passage is open!|A passagem está aberta!|¡El paso está abierto!
ms23|Noise 1: the honk|Barulho 1: a buzina|Ruido 1: la bocina
mi23|Touching a blocked car makes it honk, and each honk is one step of the horde.|Tocar num carro bloqueado faz ele buzinar, e cada buzina é um passo da horda.|Tocar un auto bloqueado lo hace sonar, y cada bocina es un paso de la horda.
mo23|Only touch cars with a clear way out. Limit: {0}.|Toque só em carros com a saída livre. Limite: {0}.|Toca solo autos con la salida libre. Límite: {0}.
mw23|Written in the diary: look at the arrow before touching.|Anotado no diário: olhe a seta antes de tocar.|Anotado en el diario: mira la flecha antes de tocar.
ms24|Noise 2: the engine|Barulho 2: o motor|Ruido 2: el motor
mi24|A car waiting empty keeps its engine on. Call the one whose color is at the front of the line.|Um carro esperando vazio fica com o motor ligado. Chame o da cor que está na frente da fila.|Un auto que espera vacío deja el motor encendido. Llama al del color que está al frente de la fila.
mo24|Don't leave empty cars waiting. Limit: {0}.|Não deixe carros vazios esperando. Limite: {0}.|No dejes autos vacíos esperando. Límite: {0}.
mw24|Written in the diary: first who can board, then who will wait.|Anotado no diário: primeiro quem embarca, depois quem espera.|Anotado en el diario: primero quien embarca, después quien espera.
ms25|Noise 3: the alarm|Barulho 3: o alarme|Ruido 3: la alarma
mi25|One car has an alarm with a countdown. It must leave before it reaches zero.|Um carro tem alarme com contagem. Ele precisa sair antes do zero.|Un auto tiene alarma con cuenta. Debe salir antes del cero.
mo25|Clear its way early. Limit: {0}.|Abra o caminho dele cedo. Limite: {0}.|Despeja su camino pronto. Límite: {0}.
mw25|Study done: noise can be planned.|Pesquisa concluída: barulho se planeja.|Investigación completa: el ruido se planifica.
ms26|Space 1: three spots|Espaço 1: três vagas|Espacio 1: tres lugares
mi26|With 3 spots, two slow cars already close the exit. Fill one before calling the next.|Com 3 vagas, dois carros demorados já fecham a saída. Encha um antes de chamar o próximo.|Con 3 lugares, dos autos lentos ya cierran la salida. Llena uno antes de llamar al siguiente.
mo26|No horde. Just don't run out of spots.|Sem horda. Só não fique sem vagas.|Sin horda. Solo no te quedes sin lugares.
mw26|Written in the diary: one car at a time is also a strategy.|Anotado no diário: um carro por vez também é estratégia.|Anotado en el diario: un auto a la vez también es estrategia.
ms27|Space 2: closed spot|Espaço 2: vaga fechada|Espacio 2: lugar cerrado
mi27|The closed spot opens after a few cars leave. Start with the small ones.|A vaga fechada abre depois que alguns carros saem. Comece pelos pequenos.|El lugar cerrado se abre cuando salen algunos autos. Empieza por los pequeños.
mo27|No horde. Hold on until the spot opens.|Sem horda. Aguente até a vaga abrir.|Sin horda. Aguanta hasta que se abra el lugar.
mw27|Written in the diary: small cars open big doors.|Anotado no diário: carro pequeno abre porta grande.|Anotado en el diario: auto pequeño abre puerta grande.
ms28|Space 3: the key|Espaço 3: a chave|Espacio 3: la llave
mi28|The locked car depends on another one. Save a spot for the pair.|O carro trancado depende de outro. Guarde uma vaga para o par.|El auto cerrado depende de otro. Guarda un lugar para la pareja.
mo28|No horde. Free the key and then the lock.|Sem horda. Solte a chave e depois o cadeado.|Sin horda. Libera la llave y después el candado.
mw28|Study done: space is made of patience.|Pesquisa concluída: espaço se faz com paciência.|Investigación completa: el espacio se hace con paciencia.
ms29|Sight 1: in the dark|Visão 1: no escuro|Visión 1: a oscuras
mi29|You only see the first colors of the line. Decide with what is visible and keep a spot for the surprise.|Só dá para ver as primeiras cores da fila. Decida com o que aparece e guarde uma vaga para a surpresa.|Solo se ven los primeros colores de la fila. Decide con lo visible y guarda un lugar para la sorpresa.
mo29|No horde. Watch the front of the line.|Sem horda. Olhe a frente da fila.|Sin horda. Mira el frente de la fila.
mw29|Written in the diary: what you see is enough to start.|Anotado no diário: o que se vê basta para começar.|Anotado en el diario: lo que se ve alcanza para empezar.
ms30|Sight 2: mystery cars|Visão 2: carros misteriosos|Visión 2: autos misteriosos
mi30|The color only shows when the way out is clear. Clear the path before planning with them.|A cor só aparece quando a saída fica livre. Abra o caminho antes de contar com eles.|El color solo aparece cuando la salida queda libre. Abre el camino antes de contar con ellos.
mo30|No horde. Reveal the colors early.|Sem horda. Revele as cores cedo.|Sin horda. Revela los colores pronto.
mw30|Written in the diary: reveal first, decide later.|Anotado no diário: primeiro revele, depois decida.|Anotado en el diario: primero revela, después decide.
ms31|Sight 3: both|Visão 3: os dois juntos|Visión 3: ambos
mi31|Short line in sight and mystery cars. Use the two previous notes.|Pouca fila à vista e carros misteriosos. Use as duas anotações anteriores.|Poca fila a la vista y autos misteriosos. Usa las dos anotaciones anteriores.
mo31|Noise limit: {0}.|Limite de barulho: {0}.|Límite de ruido: {0}.
mw31|Study done: you don't need to see everything.|Pesquisa concluída: não é preciso ver tudo.|Investigación completa: no hace falta verlo todo.
ms32|Practice: thunder|Treino: trovões|Práctica: truenos
mi32|Every few cars, thunder covers the noise of that move. Keep the noisiest one for it.|De tantos em tantos carros, um trovão cobre o barulho da jogada. Guarde a mais barulhenta para ele.|Cada algunos autos, un trueno cubre el ruido de la jugada. Guarda la más ruidosa para él.
mo32|Use the thunder. Noise limit: {0}.|Aproveite o trovão. Limite de barulho: {0}.|Aprovecha el trueno. Límite de ruido: {0}.
mw32|Nobody heard a thing!|Ninguém ouviu nada!|¡Nadie oyó nada!
ms33|Total silence|Silêncio total|Silencio total
mi33|Winning is enough for the prize. Optional goal: leave with 3 stars, without one extra noise.|Vencer já garante o prêmio. Meta opcional: sair com 3 estrelas, sem um barulho a mais.|Ganar ya asegura el premio. Meta opcional: salir con 3 estrellas, sin un ruido de más.
mo33|Get everyone out before the noise reaches {0}.|Tire todo mundo antes de o barulho chegar a {0}.|Saca a todos antes de que el ruido llegue a {0}.
mw33|Not even the horde noticed!|Nem a horda percebeu!|¡Ni la horda se dio cuenta!
ms34|Simulation 1: small cars|Simulação 1: carros pequenos|Simulación 1: autos pequeños
mi34|Everybody in small cars and one spot closed at first.|Todo mundo em carros pequenos e uma vaga fechada no começo.|Todos en autos pequeños y un lugar cerrado al principio.
mo34|Noise limit: {0}.|Limite de barulho: {0}.|Límite de ruido: {0}.
mw34|Simulation complete!|Simulação concluída!|¡Simulación completa!
ms35|Simulation 2: big cars|Simulação 2: carros grandes|Simulación 2: autos grandes
mi35|Buses and vans: each one takes longer to fill, so order matters more.|Ônibus e vans: cada um demora mais para encher, então a ordem pesa mais.|Autobuses y furgonetas: cada uno tarda más en llenarse, así que el orden pesa más.
mo35|Noise limit: {0}.|Limite de barulho: {0}.|Límite de ruido: {0}.
mw35|Simulation complete!|Simulação concluída!|¡Simulación completa!
ms36|Simulation 3: gate|Simulação 3: portão|Simulación 3: portón
mi36|3 spots and one side closed until enough cars leave.|3 vagas e um lado fechado até sair carro suficiente.|3 lugares y un lado cerrado hasta que salgan suficientes autos.
mo36|Noise limit: {0}.|Limite de barulho: {0}.|Límite de ruido: {0}.
mw36|Simulation complete!|Simulação concluída!|¡Simulación completa!
ms37|Night evacuation|Evacuação noturna|Evacuación nocturna
mi37|Only the first 4 of the line are visible. Every color also shows a symbol.|Só os 4 primeiros da fila aparecem. Cada cor também mostra um símbolo.|Solo se ven los 4 primeros de la fila. Cada color también muestra un símbolo.
mo37|Get everyone out of the dark before the noise reaches {0}.|Tire todo mundo do escuro antes de o barulho chegar a {0}.|Saca a todos de la oscuridad antes de que el ruido llegue a {0}.
mw37|The city lights are on!|As luzes da cidade acenderam!|¡Se encendieron las luces de la ciudad!
ms38|Joint rescue|Resgate integrado|Rescate integrado
mi38|Two scouts in the line, a gate and an alarm. Every team helps.|Dois batedores na fila, um portão e um alarme. Todas as equipes ajudam.|Dos exploradores en la fila, un portón y una alarma. Todos los equipos ayudan.
mo38|Get everyone out before the noise reaches {0}.|Tire todo mundo antes de o barulho chegar a {0}.|Saca a todos antes de que el ruido llegue a {0}.
mw38|One radio, one team!|Um rádio só, uma equipe só!|¡Una sola radio, un solo equipo!
ms39|The survivors' train|O trem dos sobreviventes|El tren de los sobrevivientes
mi39|A giant lot full of buses and a huge line: they will all fit on the train.|Um estacionamento gigante cheio de ônibus e uma fila enorme: todos vão caber no trem.|Un estacionamiento gigante lleno de autobuses y una fila enorme: todos cabrán en el tren.
mo39|Get everyone to the station before the noise reaches {0}.|Leve todo mundo à estação antes de o barulho chegar a {0}.|Lleva a todos a la estación antes de que el ruido llegue a {0}.
mw39|The train is at the station!|O trem está na estação!|¡El tren está en la estación!
tn5|Forward outpost|Posto avançado|Puesto avanzado
", @"
xo2_0|a music box that still plays|uma caixinha de música que ainda toca|una caja de música que todavía suena
xl2_0|I hung clothes outside today. Outside!|Hoje estendi roupa do lado de fora. Do lado de fora!|Hoy tendí ropa afuera. ¡Afuera!
xo3_0|the factory's old whistle|o antigo apito da fábrica|el viejo silbato de la fábrica
xo3_1|a box of matching screws|uma caixa de parafusos iguais|una caja de tornillos iguales
xl3_0|I never thought I'd miss the smell of engine oil.|Nunca pensei que sentiria falta do cheiro de óleo.|Nunca pensé que extrañaría el olor a aceite.
xl3_1|Cadu fixed the coffee machine. He is our hero.|O Cadu consertou a cafeteira. É o nosso herói.|Cadu arregló la cafetera. Es nuestro héroe.
xo4_0|a compass that points home|uma bússola que aponta para casa|una brújula que apunta a casa
xo4_1|letters that were never delivered|cartas que nunca foram entregues|cartas que nunca se entregaron
xo4_2|a pair of brand new boots|um par de botas novinhas|un par de botas nuevas
xo4_3|the base football trophy|o troféu de futebol da base|el trofeo de fútbol de la base
xl4_0|Marcos smiled today. We have witnesses.|O Marcos sorriu hoje. Temos testemunhas.|Marcos sonrió hoy. Tenemos testigos.
xl4_1|We delivered a letter seven years late. She cried and laughed.|Entregamos uma carta com sete anos de atraso. Ela chorou e riu.|Entregamos una carta con siete años de retraso. Lloró y rió.
xl4_2|Night shift: two owls, one raccoon, zero zombies.|Turno da noite: duas corujas, um guaxinim, nenhum zumbi.|Turno de noche: dos búhos, un mapache, ningún zombi.
xl4_3|My daughter wants to drive the escort. She is six.|Minha filha quer dirigir a escolta. Ela tem seis anos.|Mi hija quiere manejar la escolta. Tiene seis años.
xo5_0|a microscope without a scratch|um microscópio sem um arranhão|un microscopio sin un rasguño
xo5_1|seeds labeled “for later”|sementes com a etiqueta “para depois”|semillas con la etiqueta “para después”
xo5_2|a whiteboard full of formulas|um quadro cheio de fórmulas|una pizarra llena de fórmulas
xo5_3|a telescope lens|uma lente de telescópio|una lente de telescopio
xo5_4|a music collection: 300 silent films|uma coleção de 300 filmes mudos|una colección de 300 películas mudas
xo5_5|the night guard's diary|o diário do vigia noturno|el diario del guardia nocturno
xl5_0|Sofia talks to the robot. Worse: it answers.|A Sofia conversa com o robô. Pior: ele responde.|Sofía le habla al robot. Peor: él responde.
xl5_1|I volunteered for the noise test. I can whistle with two fingers.|Fui voluntário no teste de barulho. Sei assobiar com dois dedos.|Fui voluntario en la prueba de ruido. Sé silbar con dos dedos.
xl5_2|We planted the “for later” seeds. It is later.|Plantamos as sementes “para depois”. Agora é depois.|Plantamos las semillas “para después”. Ya es después.
xl5_3|Silent film night was packed. Nobody asked for silence.|A noite do filme mudo lotou. Ninguém precisou pedir silêncio.|La noche de cine mudo se llenó. Nadie pidió silencio.
xl5_4|I saw Saturn. It has the ring and everything.|Eu vi Saturno. Tem o anel e tudo.|Vi Saturno. Tiene el anillo y todo.
xo6_0|the sign of line 12|a placa da linha 12|el cartel de la línea 12
xo6_1|a box of colored lamps|uma caixa de lâmpadas coloridas|una caja de bombillas de colores
xo6_2|the original plan of the city|a planta original da cidade|el plano original de la ciudad
xo6_3|a driver's cap|um quepe de motorista|una gorra de conductor
xo6_4|a clock stopped at 7:15|um relógio parado às 7h15|un reloj detenido a las 7:15
xo6_5|the first brick of the wall, signed|o primeiro tijolo da muralha, assinado|el primer ladrillo de la muralla, firmado
xl6_0|I took the bus just to look out of the window.|Peguei o ônibus só para olhar pela janela.|Tomé el autobús solo para mirar por la ventana.
xl6_1|We wound the clock. 7:16, finally.|Demos corda no relógio. 7h16, finalmente.|Le dimos cuerda al reloj. 7:16, por fin.
xl6_2|My cousin lives in the other district. I went for lunch and came back.|Meu primo mora na outra região. Fui almoçar lá e voltei.|Mi primo vive en la otra región. Fui a almorzar y volví.
xl6_3|Dalva gives candy to whoever says good morning.|A Dalva dá bala para quem diz bom dia.|Dalva da caramelos a quien dice buenos días.
xl6_4|From the top of the wall, the horde looks small.|De cima da muralha, a horda parece pequena.|Desde lo alto de la muralla, la horda parece pequeña.
xo7_0|the theater's red curtain|a cortina vermelha do teatro|el telón rojo del teatro
xo7_1|a class photo from before|uma foto de turma de antes|una foto de clase de antes
xo7_2|the station bell|o sino da estação|la campana de la estación
xo7_3|a cookbook with notes in the margins|um livro de receitas com anotações|un libro de recetas con notas al margen
xo7_4|the key to the city, really|a chave da cidade, de verdade|la llave de la ciudad, de verdad
xl7_0|I returned a library book. The fine was a hug.|Devolvi um livro na biblioteca. A multa foi um abraço.|Devolví un libro a la biblioteca. La multa fue un abrazo.
xl7_1|There was a wedding today. I don't know them. I cried anyway.|Teve casamento hoje. Não conheço os noivos. Chorei mesmo assim.|Hubo boda hoy. No los conozco. Lloré igual.
xl7_2|My son asked what a horde is. I didn't know how to begin.|Meu filho perguntou o que é uma horda. Não soube por onde começar.|Mi hijo preguntó qué es una horda. No supe por dónde empezar.
xl7_3|They argued about the price of tomatoes. What a beautiful normal day.|Discutiram o preço do tomate. Que dia normal mais bonito.|Discutieron el precio del tomate. Qué hermoso día normal.
xl7_4|I locked the door out of habit. Then I opened it again.|Tranquei a porta por costume. Depois abri de novo.|Cerré la puerta por costumbre. Después la abrí otra vez.
vn6|Inês|Inês|Inés
vn7|Jade|Jade|Jade
vn8|Íris|Íris|Iris
vn9|Dalva|Dalva|Dalva
vn10|Otto|Otto|Otto
");
    }
}
