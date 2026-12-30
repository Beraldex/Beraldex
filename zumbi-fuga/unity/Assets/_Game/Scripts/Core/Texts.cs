using System.Collections.Generic;

namespace FugaLotada.Core
{
    public enum Language { En, PtBr, Es }

    /// <summary>Tabela de textos do jogo (ordem: inglês, português, espanhol).</summary>
    public static class Texts
    {
        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "level",     new[] { "Level {0}", "Fase {0}", "Nivel {0}" } },
            { "horde", new[] { "THE HORDE", "A HORDA", "LA HORDA" } },
            { "queue", new[] { "In line: {0}", "Na fila: {0}", "En la fila: {0}" } },
            { "tap_hint",  new[] { "Tap a car with a clear way out", "Toque num carro com saída livre", "Toca un auto con la salida libre" } },
            { "blocked", new[] { "Honk! The noise pulled the horde closer", "Bi-bi! O barulho trouxe a horda para mais perto", "¡Piii! El ruido acercó a la horda" } },
            { "no_slot",   new[] { "No free spot", "Não há vaga livre", "No hay lugar libre" } },
            { "undo",      new[] { "Undo", "Desfazer", "Deshacer" } },
            { "extra",     new[] { "Extra spot", "Vaga extra", "Lugar extra" } },
            { "restart",   new[] { "Restart", "Reiniciar", "Reiniciar" } },
            { "next",      new[] { "Next level", "Próxima fase", "Siguiente nivel" } },
            { "won", new[] { "Everyone escaped!", "Todos escaparam!", "¡Todos escaparon!" } },
            { "lost_jam", new[] { "No spots left!", "Acabaram as vagas!", "¡No quedan lugares!" } },
            { "lost_horde", new[] { "The horde got them!", "A horda atacou!", "¡La horda atacó!" } },
            { "locked", new[] { "Locked! First move the car that carries the key", "Trancado! Tire antes o carro que leva a chave", "¡Cerrado! Saca antes el auto que lleva la llave" } },
            { "zombie",    new[] { "A zombie holds it. Move {0} more car(s)", "Um zumbi segura. Tire mais {0} carro(s)", "Un zombi lo sujeta. Saca {0} auto(s) más" } },
            { "call",      new[] { "Shout", "Chamar", "Llamar" } },
            { "play",      new[] { "Play", "Jogar", "Jugar" } },
            { "levels",    new[] { "Levels", "Fases", "Niveles" } },
            { "menu",      new[] { "Menu", "Menu", "Menú" } },
            { "back",      new[] { "Back", "Voltar", "Volver" } },
            { "sound_on",  new[] { "Sound: on", "Som: ligado", "Sonido: sí" } },
            { "sound_off", new[] { "Sound: off", "Som: desligado", "Sonido: no" } },
            { "title",     new[] { "Packed Escape", "Fuga Lotada", "Escape Repleto" } },
            { "ad",        new[] { "Ad (simulated)", "Anúncio (simulado)", "Anuncio (simulado)" } },
            { "ad_close",  new[] { "Cancel", "Cancelar", "Cancelar" } },
            { "tut_1", new[] { "Tap a car whose arrow points to a clear way out. It drives to a spot and picks up survivors of its color. It leaves when every seat is taken.", "Toque num carro com a saída livre, no sentido da seta. Ele vai até a vaga e pega as pessoas da cor dele. Quando todos os lugares enchem, ele parte.", "Toca un auto con la salida libre, en el sentido de la flecha. Va hasta un lugar y recoge a las personas de su color. Cuando se llenan los asientos, se va." } },
            { "tut_2",     new[] { "There are only 4 spots. Watch the colors in the queue before choosing.", "São só 4 vagas. Olhe as cores da fila antes de escolher.", "Solo hay 4 lugares. Mira los colores de la fila antes de elegir." } },
            { "tut_horde", new[] { "The horde is here! Noise makes it advance: a blocked car honks, and a car that waits empty keeps its engine running. If it reaches the line, it attacks.", "A horda apareceu! Ela avança com o barulho: carro bloqueado buzina e carro que espera vazio fica com o motor ligado. Se ela alcançar a fila, ataca.", "¡Llegó la horda! Avanza con el ruido: un auto bloqueado toca la bocina y uno que espera vacío deja el motor encendido. Si alcanza la fila, ataca." } },
            { "tut_hidden",new[] { "It is dark: you only see the colors of the first survivors.", "Está escuro: você só vê a cor dos primeiros da fila.", "Está oscuro: solo ves el color de los primeros de la fila." } },
            { "tut_lock", new[] { "This car is locked. Its key is inside another car: follow the dashed line. Move the key car out and the padlock opens.", "Este carro está trancado. A chave dele está dentro de outro carro: siga a linha tracejada. Tire o carro da chave e o cadeado abre.", "Este auto está cerrado. Su llave está dentro de otro auto: sigue la línea punteada. Saca el auto de la llave y el candado se abre." } },
            { "tut_zombie", new[] { "A zombie climbed on a car and won't let it leave. The number shows how many other cars must go before it falls off.", "Um zumbi subiu num carro e não deixa ele sair. O número mostra quantos outros carros precisam sair até ele cair.", "Un zombi subió a un auto y no lo deja salir. El número muestra cuántos otros autos deben salir hasta que se caiga." } },
            { "no_ad",     new[] { "No ad available right now", "Anúncio indisponível agora", "No hay anuncios ahora" } },
            { "privacy",   new[] { "Ad privacy", "Privacidade dos anúncios", "Privacidad de anuncios" } },
            { "hard", new[] { "HARD", "DIFÍCIL", "DIFÍCIL" } },
            { "refuge", new[] { "Refuge", "Refúgio", "Refugio" } },
            { "rescued", new[] { "Survivors rescued: {0}", "Sobreviventes resgatados: {0}", "Supervivientes rescatados: {0}" } },
            { "refuge_done", new[] { "The refuge is complete!", "O refúgio está completo!", "¡El refugio está completo!" } },
            { "built", new[] { "The rescued people built: {0}", "As pessoas salvas construíram: {0}", "Las personas salvadas construyeron: {0}" } },
            { "daily", new[] { "Daily gift: +{0}", "Prêmio diário: +{0}", "Premio diario: +{0}" } },
            { "streak", new[] { "Win streak: {0}", "Vitórias seguidas: {0}", "Victorias seguidas: {0}" } },
            { "streak_bonus", new[] { "Streak bonus: +{0}", "Bônus de sequência: +{0}", "Bono de racha: +{0}" } },
            { "saved", new[] { "{0} survivors saved", "{0} sobreviventes salvos", "{0} supervivientes a salvo" } },
            { "replay", new[] { "Play again", "Jogar de novo", "Jugar otra vez" } },
            { "b0", new[] { "Barricade", "Barricada", "Barricada" } },
            { "b1", new[] { "Tent", "Barraca", "Carpa" } },
            { "b2", new[] { "Campfire", "Fogueira", "Fogata" } },
            { "b3", new[] { "Water well", "Poço", "Pozo" } },
            { "b4", new[] { "Vegetable garden", "Horta", "Huerta" } },
            { "b5", new[] { "Watchtower", "Torre de vigia", "Torre de vigilancia" } },
            { "b6", new[] { "House", "Casa", "Casa" } },
            { "b7", new[] { "Generator", "Gerador", "Generador" } },
            { "b8", new[] { "Clinic", "Enfermaria", "Enfermería" } },
            { "b9", new[] { "School", "Escola", "Escuela" } },
            { "b10", new[] { "Radio antenna", "Antena de rádio", "Antena de radio" } },
            { "b11", new[] { "Fountain", "Fonte", "Fuente" } },
            { "tut_mystery", new[] { "Cars marked ? only show their color when their way out is clear.", "Carros com ? só mostram a cor quando a saída fica livre.", "Los autos con ? solo muestran su color cuando la salida queda libre." } },
            { "tut_narrow", new[] { "Tight lot: this level has only 3 spots.", "Aperto: esta fase tem só 3 vagas.", "Poco espacio: este nivel solo tiene 3 lugares." } },
            { "tut_big", new[] { "The parking lot got bigger.", "O estacionamento ficou maior.", "El estacionamiento es más grande." } },
            { "tut_night", new[] { "Deep night: you only see the first 3 colors in the queue.", "Noite fechada: você só vê as 3 primeiras cores da fila.", "Noche cerrada: solo ves los 3 primeros colores de la fila." } },
            { "ok",        new[] { "OK", "Entendi", "Entendido" } },
            { "blocked_safe", new[] { "The way out is blocked. Move the car in front first", "A saída está bloqueada. Tire antes o carro da frente", "La salida está bloqueada. Saca antes el auto de adelante" } },
            { "waited", new[] { "Nobody boarded: the idling engine pulled the horde closer", "Ninguém embarcou: o motor ligado trouxe a horda para mais perto", "Nadie subió: el motor encendido acercó a la horda" } },
            { "unlocked", new[] { "Unlocked!", "Destrancado!", "¡Abierto!" } },
            { "zombie_left", new[] { "{0} to go", "faltam {0}", "faltan {0}" } },
            { "over_jam", new[] { "Every spot is taken and nobody in front of the line can board. Take a move back, open a spot or call the right people.", "Todas as vagas estão ocupadas e quem está na frente da fila não tem carro. Desfaça a jogada, abra uma vaga ou chame as pessoas certas.", "Todos los lugares están ocupados y los primeros de la fila no tienen auto. Deshaz la jugada, abre un lugar o llama a las personas correctas." } },
            { "over_horde", new[] { "Too much noise. The zombies reached the survivors before the escape.", "Barulho demais. Os zumbis alcançaram os sobreviventes antes da fuga.", "Demasiado ruido. Los zombis alcanzaron a los supervivientes antes del escape." } },
            { "retry", new[] { "Try again", "Tentar de novo", "Intentar de nuevo" } },
            { "watch", new[] { "ad", "anúncio", "anuncio" } },
            { "tut_van", new[] { "Vans carry 6 and buses carry 10. The seats on the roof show who is already on board.", "Vans levam 6 pessoas e ônibus levam 10. Os lugares no teto mostram quem já embarcou.", "Las camionetas llevan 6 y los autobuses 10. Los asientos del techo muestran quién ya subió." } },
            { "coins", new[] { "Coins", "Moedas", "Monedas" } },
            { "coins_info", new[] { "Coins pay for help during a level: undo a move ({0}), open an extra spot ({1}) or call the right people ({2}). You earn them by winning levels, in the daily gift and with each building in the refuge.", "As moedas pagam ajudas durante a fase: desfazer uma jogada ({0}), abrir uma vaga extra ({1}) ou chamar as pessoas certas ({2}). Você ganha moedas ao vencer fases, no prêmio diário e a cada construção do refúgio.", "Las monedas pagan ayudas durante el nivel: deshacer una jugada ({0}), abrir un lugar extra ({1}) o llamar a las personas correctas ({2}). Las ganas al vencer niveles, en el premio diario y con cada construcción del refugio." } },
            { "refuge_info", new[] { "This is where the people you rescue live. The more people you save, the more they build. Each building gives you {0} coins.", "É aqui que moram as pessoas que você salva. Quanto mais gente salva, mais elas constroem. Cada construção dá {0} moedas.", "Aquí viven las personas que salvas. Cuanta más gente salvas, más construyen. Cada construcción da {0} monedas." } },
            { "build_left", new[] { "{0} more people to build: {1}", "Faltam {0} pessoas para construir: {1}", "Faltan {0} personas para construir: {1}" } },
        };

        public static IEnumerable<string> Keys => Table.Keys;

        public static string Get(Language language, string key, params object[] args)
        {
            var text = Table[key][(int)language];
            return args.Length == 0 ? text : string.Format(text, args);
        }
    }
}
